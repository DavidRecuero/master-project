using System;

/// <summary>
/// The ads SDK behind the game. Only AdsService talks to it: the game never calls the SDK directly, so changing
/// SDK means writing one new backend.
/// </summary>
public interface IAdsBackend
{
    /// <summary>
    /// Starts the SDK. In the EEA/UK this is also when the consent form of a certified CMP (Google UMP) shows the
    /// first time. onDone(true) once ads can load; false if the SDK could not start (no keys, error).
    /// </summary>
    void Initialize(Action<bool> onDone);

    /// <summary>The player must be able to reopen the ads consent form (GDPR region, CMP present).</summary>
    bool PrivacyOptionsAvailable { get; }

    /// <summary>Opens the ads consent form again (Settings > Privacy). onDone when it closes.</summary>
    void ShowPrivacyOptions(Action onDone);

    /// <summary>Shows the bottom banner (created and loaded the first time). Its space is reserved even before it fills.</summary>
    void ShowBanner();

    void HideBanner();

    /// <summary>Height of the bottom banner in screen pixels (adaptive banner for the screen width).</summary>
    float BannerHeightPixels { get; }

    /// <summary>Loads the next interstitial (the backend retries on its own after a failure).</summary>
    void LoadInterstitial();

    bool IsInterstitialReady { get; }

    /// <summary>Shows the loaded interstitial. onClosed(true) when the player closes it, (false) if it could not show.</summary>
    void ShowInterstitial(string placement, Action<bool> onClosed);

    /// <summary>
    /// What the SDK sees happen on its own, for analytics: banner impressions and banners without fill, and taps on
    /// any ad. Raised on the main thread. The interstitial shown / not shown comes from ShowInterstitial instead.
    /// </summary>
    event Action<AdKind, AdActivity> Activity;
}
