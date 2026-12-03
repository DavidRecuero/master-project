using System;

/// <summary>
/// Ads for the whole game: the bottom banner during gameplay and an interstitial between levels, following the
/// AdsRules of this session (Remote Config). With ads off every call is safe and does nothing: no space is
/// reserved and the interstitial step goes straight on.
/// </summary>
public interface IAdsService
{
    /// <summary>The SDK started and ads may load.</summary>
    bool IsInitialized { get; }

    /// <summary>Starts the SDK if the rules allow ads. onDone always runs (also with ads off or on failure).</summary>
    void Initialize(Action onDone);

    /// <summary>
    /// The scene on screen is gameplay (banner zone) or not. The banner shows only in gameplay, and only while
    /// it is on, so the menus are never covered.
    /// </summary>
    void SetGameplayScene(bool inGameplay);

    /// <summary>True while the banner is on screen (or about to fill): the layout keeps its space free.</summary>
    bool BannerActive { get; }

    /// <summary>Screen pixels the banner takes at the bottom, 0 when it is not active.</summary>
    float BannerReservedPixels { get; }

    /// <summary>
    /// The player leaves a result screen. Shows an interstitial if InterstitialPolicy allows it and one is loaded,
    /// then runs onDone. Without an ad onDone runs at once. While an ad is on screen, more calls are ignored
    /// (a double tap doesn't reload the level twice).
    /// </summary>
    void TryShowInterstitial(int level, string placement, Action onDone);

    /// <summary>The player bought "Remove ads": no banner (and no space for it) and no interstitials, for good.</summary>
    bool AdsRemoved { get; }

    /// <summary>Turns ads off for good (purchase or restore). GameEvents.OnNoAdsOwned also calls it.</summary>
    void RemoveAds();

    /// <summary>Settings > Privacy shows its "Ad privacy options" button.</summary>
    bool PrivacyOptionsAvailable { get; }

    void ShowPrivacyOptions(Action onDone);
}
