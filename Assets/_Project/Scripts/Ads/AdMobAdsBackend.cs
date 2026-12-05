using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>
/// IAdsBackend on the Google Mobile Ads SDK (AdMob, Unity plugin 11.x), without mediation.
///
/// Keys: the AdMob app ID lives in Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings, the ad unit IDs in
/// AdUnitIds. Both are versioned empty and written only while building (AdMobKeysBuildStep), like the GameAnalytics
/// keys. The editor and development builds use Google's demo ad units (test ads only).
///
/// Consent: before starting the SDK, Google UMP updates the consent status and, in the EEA/UK, shows the GDPR
/// message published in AdMob (Privacy & messaging) the first time. Ads are only requested once UMP allows it.
/// Settings > Privacy reopens the form (ShowPrivacyOptions). Development builds pretend to be in the EEA on the
/// test devices, so the form can be tested from Spain or anywhere.
///
/// Never tap real ads of your own app: AdMob closes accounts for invalid traffic. The test devices (AdUnitIds)
/// always get test ads, also in release builds.
/// </summary>
public sealed class AdMobAdsBackend : IAdsBackend
{
    private const int MaxRetryExponent = 6;   // 2^6 = 64 s at most between interstitial retries

    private readonly AdUnitIds _ids;

    private Action<bool> _onInitialized;
    private BannerView _banner;
    private float _bannerHeightPixels;
    private InterstitialAd _interstitial;
    private bool _loadingInterstitial;
    private bool _bannerLoaded;
    private bool _bannerWanted;
    private int _retryAttempt;
    private Action<bool> _onInterstitialClosed;

    public event Action<AdKind, AdActivity> Activity;

    public AdMobAdsBackend(AdUnitIds ids)
    {
        _ids = ids;
    }

    public void Initialize(Action<bool> onDone)
    {
        if (_ids == null || (!_ids.HasBanner && !_ids.HasInterstitial))
        {
            Debug.LogWarning($"[Ads] No AdMob ad unit IDs (Resources/{AdUnitIds.ResourcePath}). Ads stay off.");
            onDone?.Invoke(false);
            return;
        }

        _onInitialized = onDone;

        // Every SDK and UMP callback is passed to the main thread through this executor (OnMainThread). MobileAds.Initialize
        // creates it, but the consent flow runs before that: without it the UMP answers stay queued and the flow never ends
        MobileAdsEventExecutor.Initialize();

#if UNITY_EDITOR
        // No consent form in the editor: the SDK shows placeholder ads
        StartSdk();
#else
        var request = new ConsentRequestParameters();
        if (Debug.isDebugBuild)
        {
            request.ConsentDebugSettings = new ConsentDebugSettings
            {
                DebugGeography = DebugGeography.EEA,
                TestDeviceHashedIds = new List<string>(_ids.TestDevices),
            };
        }

        ConsentInformation.Update(request, updateError => OnMainThread(() =>
        {
            if (updateError != null) Debug.LogWarning($"[Ads] Consent status not updated: {updateError.Message}");

            // Shows the GDPR message only if this player still has to answer it
            ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMainThread(() =>
            {
                if (formError != null) Debug.LogWarning($"[Ads] Consent form not shown: {formError.Message}");
                StartSdk();
            }));
        }));
#endif
    }

    private void StartSdk()
    {
#if !UNITY_EDITOR
        // Without an answer (form failed, no connection the first time) no ads are requested this session
        if (!ConsentInformation.CanRequestAds())
        {
            Debug.LogWarning("[Ads] No consent to request ads yet. No ads this session.");
            Finish(false);
            return;
        }
#endif

        if (_ids.TestDevices.Length > 0)
            MobileAds.SetRequestConfiguration(new RequestConfiguration { TestDeviceIds = new List<string>(_ids.TestDevices) });

        MobileAds.Initialize(status => OnMainThread(() =>
        {
            bool ok = status != null;
            if (ok)
            {
                // The banner is created now (hidden) so its height is known before the first level reserves the space
                if (_ids.HasBanner) CreateBanner();
                Debug.Log($"[Ads] AdMob ready{(AdUnitIds.UseDemoUnits ? " (demo ad units)" : "")}. Banner: {_bannerHeightPixels:0} px.");
            }

            Finish(ok);
        }));
    }

    private void Finish(bool ok)
    {
        Action<bool> callback = _onInitialized;
        _onInitialized = null;
        callback?.Invoke(ok);
    }

    // UMP and the SDK answer on another thread: every callback that touches Unity goes through here
    private static void OnMainThread(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

    // ---------- Privacy ----------

    public bool PrivacyOptionsAvailable
    {
        get
        {
#if UNITY_EDITOR
            return false;
#else
            return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#endif
        }
    }

    public void ShowPrivacyOptions(Action onDone)
    {
#if UNITY_EDITOR
        onDone?.Invoke();
#else
        ConsentForm.ShowPrivacyOptionsForm(error => OnMainThread(() =>
        {
            if (error != null) Debug.LogWarning($"[Ads] Ad privacy form not shown: {error.Message}");
            onDone?.Invoke();
        }));
#endif
    }

    // ---------- Banner ----------

    public float BannerHeightPixels => _bannerHeightPixels;

    // Adaptive banner for the full screen width, at the bottom: the layout leaves that space free (BottomBand)
    private void CreateBanner()
    {
#if UNITY_EDITOR
        // The editor's placeholder ads only come in the classic sizes
        AdSize size = AdSize.Banner;
#else
        AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
#endif
        _banner = new BannerView(_ids.Banner, size, AdPosition.Bottom);
        _banner.OnBannerAdLoadFailed += error => OnMainThread(() =>
        {
            Debug.Log($"[Ads] Banner not filled: {error?.GetMessage()}");
            Raise(AdKind.Banner, AdActivity.FailedToShow);
        });
        // One per banner really seen (also each automatic refresh), not per load: hidden banners don't count
        _banner.OnAdImpressionRecorded += () => OnMainThread(() => Raise(AdKind.Banner, AdActivity.Shown));
        _banner.OnAdClicked += () => OnMainThread(() => Raise(AdKind.Banner, AdActivity.Clicked));
        // A banner that arrives after Show/Hide takes the visibility the game wants now
        _banner.OnBannerAdLoaded += () => OnMainThread(ApplyBannerVisibility);
        _banner.Hide();
        _bannerHeightPixels = ToUnityPixels(_banner.GetHeightInPixels());
    }

    /// <summary>Device pixels to Unity screen pixels (Unity may render at a lower resolution than the device).</summary>
    private static float ToUnityPixels(float devicePixels)
    {
#if UNITY_EDITOR
        int nativeHeight = 0;   // The Game view is not the monitor: no scaling in the editor
#else
        int nativeHeight = Display.main != null ? Display.main.systemHeight : 0;
#endif
        float renderScale = nativeHeight > 0 && Screen.height > 0 ? (float)Screen.height / nativeHeight : 1f;
        return Mathf.Max(0f, devicePixels) * renderScale;
    }

    public void ShowBanner()
    {
        _bannerWanted = true;
        if (_banner == null) return;

        // Loaded the first time it shows; then AdMob refreshes it by itself
        if (!_bannerLoaded)
        {
            _bannerLoaded = true;
            _banner.LoadAd(new AdRequest());
        }

        ApplyBannerVisibility();
    }

    public void HideBanner()
    {
        _bannerWanted = false;
        ApplyBannerVisibility();
    }

    private void ApplyBannerVisibility()
    {
        if (_banner == null) return;
        if (_bannerWanted) _banner.Show();
        else _banner.Hide();
    }

    // ---------- Interstitial ----------

    public bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

    public void LoadInterstitial()
    {
        if (!_ids.HasInterstitial || _loadingInterstitial || IsInterstitialReady) return;

        _loadingInterstitial = true;
        InterstitialAd.Load(_ids.Interstitial, new AdRequest(), (ad, error) => OnMainThread(() =>
        {
            _loadingInterstitial = false;

            if (error != null || ad == null)
            {
                _retryAttempt++;
                double delay = Math.Pow(2, Math.Min(MaxRetryExponent, _retryAttempt));
                Debug.Log($"[Ads] Interstitial not loaded ({error?.GetMessage()}). Retrying in {delay} s.");
                RetryLoadAfter(delay);
                return;
            }

            _retryAttempt = 0;
            _interstitial?.Destroy();
            _interstitial = ad;
            ad.OnAdFullScreenContentClosed += () => OnMainThread(() => FinishInterstitial(true));
            ad.OnAdClicked += () => OnMainThread(() => Raise(AdKind.Interstitial, AdActivity.Clicked));
            ad.OnAdFullScreenContentFailed += showError => OnMainThread(() =>
            {
                Debug.LogWarning($"[Ads] Interstitial could not show: {showError?.GetMessage()}");
                FinishInterstitial(false);
            });
        }));
    }

    // Unity's synchronization context brings the continuation back to the main thread
    private async void RetryLoadAfter(double seconds)
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds));
        if (Application.isPlaying) LoadInterstitial();
    }

    public void ShowInterstitial(string placement, Action<bool> onClosed)
    {
        if (!IsInterstitialReady)
        {
            onClosed?.Invoke(false);
            return;
        }

        _onInterstitialClosed = onClosed;

        // The ad brings its own sound: the game music must not play under it
        AudioListener.pause = true;
        _interstitial.Show();
    }

    private void Raise(AdKind kind, AdActivity activity) => Activity?.Invoke(kind, activity);

    private void FinishInterstitial(bool shown)
    {
        AudioListener.pause = false;

        Action<bool> callback = _onInterstitialClosed;
        _onInterstitialClosed = null;

        // One interstitial shows once: the next one starts loading right away for the next level end
        _interstitial?.Destroy();
        _interstitial = null;
        LoadInterstitial();
        callback?.Invoke(shown);
    }
}
