using System;
using UnityEngine;

/// <summary>
/// IAdsService over an IAdsBackend. Pure C#: the rules, the SDK and the clock come from outside, so the
/// decisions are tested in EditMode with a fake backend.
///
/// The interstitial is skipped once after the review card (GameEvents.OnReviewRequested): two interruptions
/// in a row is the experience the frequency rules exist to avoid.
/// </summary>
public sealed class AdsService : IAdsService, IDisposable
{
    private readonly AdsRules _rules;
    private readonly IAdsBackend _backend;
    private readonly IClock _clock;

    private DateTime _lastInterstitialUtc;
    private int _levelEndsSinceLast;
    private bool _skipNext;
    private bool _showing;
    private bool _inGameplay;
    private bool _initializing;
    private bool _disposed;

    public AdsService(AdsRules rules, IAdsBackend backend, IClock clock)
    {
        _rules = rules;
        _backend = backend;
        _clock = clock ?? new SystemClock();

        // The cooldown also counts from the start of the session: no ad right after opening the game
        _lastInterstitialUtc = _clock.UtcNow;

        GameEvents.OnReviewRequested += OnReviewRequested;
        GameEvents.OnNoAdsOwned += RemoveAds;
    }

    public AdsRules Rules => _rules;

    public bool IsInitialized { get; private set; }

    public void Initialize(Action onDone)
    {
        if (IsInitialized || _initializing || !_rules.Enabled || _backend == null)
        {
            onDone?.Invoke();
            return;
        }

        _initializing = true;
        _backend.Initialize(ok =>
        {
            _initializing = false;
            IsInitialized = ok && !_disposed;
            Debug.Log(ok ? "[Ads] SDK ready." : "[Ads] SDK could not start. No ads this session.");

            if (IsInitialized)
            {
                if (_rules.InterstitialOn) _backend.LoadInterstitial();
                ApplyBanner();
            }

            onDone?.Invoke();
        });
    }

    public void SetGameplayScene(bool inGameplay)
    {
        _inGameplay = inGameplay;
        ApplyBanner();
    }

    public bool BannerActive => IsInitialized && _rules.BannerOn && _inGameplay && !AdsRemoved && !_disposed;

    public bool AdsRemoved { get; private set; }

    public void RemoveAds()
    {
        if (AdsRemoved) return;

        AdsRemoved = true;
        Debug.Log("[Ads] Removed for good (\"Remove ads\" owned).");
        ApplyBanner();
    }

    public float BannerReservedPixels => BannerActive ? Mathf.Max(0f, _backend.BannerHeightPixels) : 0f;

    public void TryShowInterstitial(int level, string placement, Action onDone)
    {
        if (_showing) return;

        _levelEndsSinceLast++;
        bool skip = _skipNext;
        _skipNext = false;

        double seconds = (_clock.UtcNow - _lastInterstitialUtc).TotalSeconds;
        bool allowed = IsInitialized && !AdsRemoved && InterstitialPolicy.ShouldShow(_rules, level, _levelEndsSinceLast, seconds, skip);

        if (!allowed || !_backend.IsInterstitialReady)
        {
            // Allowed but nothing loaded (no fill, offline): the player goes on; the next level end tries again
            if (allowed) _backend.LoadInterstitial();
            onDone?.Invoke();
            return;
        }

        _showing = true;
        _backend.ShowInterstitial(placement, shown =>
        {
            _showing = false;
            if (shown)
            {
                _levelEndsSinceLast = 0;
                _lastInterstitialUtc = _clock.UtcNow;
                GameEvents.TriggerInterstitialShown(placement);
            }

            onDone?.Invoke();
        });
    }

    public bool PrivacyOptionsAvailable => IsInitialized && _backend.PrivacyOptionsAvailable;

    public void ShowPrivacyOptions(Action onDone)
    {
        if (!PrivacyOptionsAvailable)
        {
            onDone?.Invoke();
            return;
        }

        _backend.ShowPrivacyOptions(onDone);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GameEvents.OnReviewRequested -= OnReviewRequested;
        GameEvents.OnNoAdsOwned -= RemoveAds;
        if (IsInitialized) _backend.HideBanner();
    }

    private void OnReviewRequested() => _skipNext = true;

    private void ApplyBanner()
    {
        if (!IsInitialized) return;

        if (BannerActive) _backend.ShowBanner();
        else _backend.HideBanner();
    }
}
