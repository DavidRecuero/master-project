using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// IAdsBackend on the AppLovin MAX SDK (Unity plugin 8.x), with AdMob as one of its networks.
///
/// Keys: the SDK key and the AdMob app ID live in the Integration Manager (MaxSdk/Resources/AppLovinSettings),
/// the ad unit IDs in AdUnitIds. All of them are versioned empty and written only while building
/// (AppLovinKeysBuildStep), like the GameAnalytics keys.
///
/// Consent: "MAX Terms and Privacy Policy Flow" is on in the Integration Manager, so in the EEA/UK the SDK shows
/// the Google UMP form (the GDPR message published in AdMob) by itself the first time it starts, and the
/// mediated networks read the answer from it. Settings > Privacy reopens it (ShowPrivacyOptions).
///
/// Testing: the phones are registered as test devices in the MAX dashboard (Test Mode), so they only ever get
/// test ads. Never tap real ads of your own app: AdMob closes accounts for invalid traffic.
/// All MAX callbacks arrive on the main thread.
/// </summary>
public sealed class MaxAdsBackend : IAdsBackend
{
    // Fills the banner area until an ad arrives (same blue as the BottomBand edge), so it never looks broken
    private static readonly Color BannerBackground = new Color32(0x2C, 0x45, 0x70, 0xFF);
    private const int MaxRetryExponent = 6;   // 2^6 = 64 s at most between interstitial retries

    private readonly AdUnitIds _ids;

    private Action<bool> _onInitialized;
    private Action<bool> _onInterstitialClosed;
    private MaxSdkBase.ConsentFlowUserGeography _geography = MaxSdkBase.ConsentFlowUserGeography.Unknown;
    private bool _bannerCreated;
    private bool _interstitialDisplayed;
    private int _retryAttempt;
    private float _bannerHeightPixels;

    public MaxAdsBackend(AdUnitIds ids)
    {
        _ids = ids;
    }

    public void Initialize(Action<bool> onDone)
    {
        if (_ids == null || (!_ids.HasBanner && !_ids.HasInterstitial))
        {
            Debug.LogWarning($"[Ads] No MAX ad unit IDs (Resources/{AdUnitIds.ResourcePath} or {AdUnitIds.LocalKeysPath}). Ads stay off.");
            onDone?.Invoke(false);
            return;
        }

        _onInitialized = onDone;

        MaxSdkCallbacks.OnSdkInitializedEvent += OnSdkInitialized;

        MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnInterstitialLoaded;
        MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterstitialLoadFailed;
        MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += OnInterstitialDisplayed;
        MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterstitialDisplayFailed;
        MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += OnInterstitialHidden;

        MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += OnBannerLoadFailed;

        MaxSdk.SetVerboseLogging(Debug.isDebugBuild);

        // Lets the SDK pre-cache these units while it starts
        MaxSdk.InitializeSdk(UnitIds());
    }

    private string[] UnitIds()
    {
        if (_ids.HasBanner && _ids.HasInterstitial) return new[] { _ids.Banner, _ids.Interstitial };
        return new[] { _ids.HasBanner ? _ids.Banner : _ids.Interstitial };
    }

    private void OnSdkInitialized(MaxSdkBase.SdkConfiguration configuration)
    {
        MaxSdkCallbacks.OnSdkInitializedEvent -= OnSdkInitialized;

        bool ok = configuration != null && configuration.IsSuccessfullyInitialized;
        if (configuration != null) _geography = configuration.ConsentFlowUserGeography;

        if (ok)
        {
            _bannerHeightPixels = AdaptiveBannerPixels();
            Debug.Log($"[Ads] MAX {MaxSdk.Version} ready. Consent region: {_geography}. Banner: {_bannerHeightPixels:0} px.");
        }

        Action<bool> callback = _onInitialized;
        _onInitialized = null;
        callback?.Invoke(ok);
    }

    /// <summary>
    /// Adaptive banner height in Unity screen pixels: MAX gives points (dp) for the full width; times the density
    /// they are device pixels, and if Unity renders at a lower resolution than the device they are scaled down too.
    /// </summary>
    private static float AdaptiveBannerPixels()
    {
        float devicePixels = MaxSdkUtils.GetAdaptiveBannerHeight() * Mathf.Max(1f, MaxSdkUtils.GetScreenDensity());
#if UNITY_EDITOR
        int nativeHeight = 0;   // The Game view is not the monitor: no scaling in the editor
#else
        int nativeHeight = Display.main != null ? Display.main.systemHeight : 0;
#endif
        float renderScale = nativeHeight > 0 && Screen.height > 0 ? (float)Screen.height / nativeHeight : 1f;
        return devicePixels * renderScale;
    }

    // ---------- Privacy ----------

    public bool PrivacyOptionsAvailable =>
        _geography == MaxSdkBase.ConsentFlowUserGeography.Gdpr && MaxSdk.CmpService.HasSupportedCmp;

    public void ShowPrivacyOptions(Action onDone)
    {
        MaxSdk.CmpService.ShowCmpForExistingUser(error =>
        {
            if (error != null) Debug.LogWarning($"[Ads] Ad privacy form not shown: {error.Message}");
            onDone?.Invoke();
        });
    }

    // ---------- Banner ----------

    public float BannerHeightPixels => _bannerHeightPixels;

    public void ShowBanner()
    {
        if (!_ids.HasBanner) return;

        if (!_bannerCreated)
        {
            // Bottom of the safe area, full width, adaptive height: the layout leaves that space free (BottomBand)
            MaxSdk.CreateBanner(_ids.Banner, new MaxSdkBase.AdViewConfiguration(MaxSdkBase.AdViewPosition.BottomCenter));
            MaxSdk.SetBannerBackgroundColor(_ids.Banner, BannerBackground);
            _bannerCreated = true;
        }

        MaxSdk.ShowBanner(_ids.Banner);
    }

    public void HideBanner()
    {
        if (_bannerCreated) MaxSdk.HideBanner(_ids.Banner);
    }

    // Banners reload by themselves (auto refresh); a failure is only logged
    private void OnBannerLoadFailed(string adUnitId, MaxSdkBase.ErrorInfo error) =>
        Debug.Log($"[Ads] Banner not filled: {error?.Message}");

    // ---------- Interstitial ----------

    public bool IsInterstitialReady => _ids.HasInterstitial && MaxSdk.IsInterstitialReady(_ids.Interstitial);

    public void LoadInterstitial()
    {
        if (_ids.HasInterstitial && !MaxSdk.IsInterstitialReady(_ids.Interstitial)) MaxSdk.LoadInterstitial(_ids.Interstitial);
    }

    public void ShowInterstitial(string placement, Action<bool> onClosed)
    {
        if (!IsInterstitialReady)
        {
            onClosed?.Invoke(false);
            return;
        }

        _onInterstitialClosed = onClosed;
        _interstitialDisplayed = false;

        // The ad brings its own sound: the game music must not play under it
        AudioListener.pause = true;
        MaxSdk.ShowInterstitial(_ids.Interstitial, placement);
    }

    private void OnInterstitialLoaded(string adUnitId, MaxSdkBase.AdInfo info) => _retryAttempt = 0;

    private void OnInterstitialLoadFailed(string adUnitId, MaxSdkBase.ErrorInfo error)
    {
        _retryAttempt++;
        double delay = Math.Pow(2, Math.Min(MaxRetryExponent, _retryAttempt));
        Debug.Log($"[Ads] Interstitial not loaded ({error?.Message}). Retrying in {delay} s.");
        RetryLoadAfter(delay);
    }

    // Unity's synchronization context brings the continuation back to the main thread
    private async void RetryLoadAfter(double seconds)
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds));
        if (Application.isPlaying) LoadInterstitial();
    }

    private void OnInterstitialDisplayed(string adUnitId, MaxSdkBase.AdInfo info) => _interstitialDisplayed = true;

    private void OnInterstitialDisplayFailed(string adUnitId, MaxSdkBase.ErrorInfo error, MaxSdkBase.AdInfo info)
    {
        Debug.LogWarning($"[Ads] Interstitial could not show: {error?.Message}");
        FinishInterstitial(false);
    }

    private void OnInterstitialHidden(string adUnitId, MaxSdkBase.AdInfo info) => FinishInterstitial(_interstitialDisplayed);

    private void FinishInterstitial(bool shown)
    {
        AudioListener.pause = false;

        Action<bool> callback = _onInterstitialClosed;
        _onInterstitialClosed = null;
        _interstitialDisplayed = false;

        // The next one starts loading right away, so it is ready for the next level end
        LoadInterstitial();
        callback?.Invoke(shown);
    }
}
