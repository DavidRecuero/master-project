using System;

/// <summary>
/// When the game may show ads. A plain value so the logic is tested without assets or SDK.
/// Remote Config fills it (GameTuning.Ads); without remote values everything is off, so a build never shows
/// ads by accident: they are turned on from the dashboard, per environment.
/// </summary>
[Serializable]
public struct AdsRules
{
    /// <summary>Master switch. Off: the ads SDK is not even started (no consent form, no data collected).</summary>
    public bool Enabled;
    public bool BannerEnabled;
    public bool InterstitialEnabled;
    /// <summary>No interstitial before this level (new players first learn the game).</summary>
    public int InterstitialFirstLevel;
    /// <summary>Minimum seconds between two interstitials. Also counted from the start of the session.</summary>
    public int InterstitialCooldownSeconds;
    /// <summary>Level ends (won or lost) between two interstitials. 1 = every level end.</summary>
    public int InterstitialLevelsBetween;

    public AdsRules(bool enabled, bool bannerEnabled, bool interstitialEnabled,
        int interstitialFirstLevel, int interstitialCooldownSeconds, int interstitialLevelsBetween)
    {
        Enabled = enabled;
        BannerEnabled = bannerEnabled;
        InterstitialEnabled = interstitialEnabled;
        InterstitialFirstLevel = Math.Max(1, interstitialFirstLevel);
        InterstitialCooldownSeconds = Math.Max(0, interstitialCooldownSeconds);
        InterstitialLevelsBetween = Math.Max(1, interstitialLevelsBetween);
    }

    /// <summary>
    /// The local values: ads off. With ads on, both formats, interstitials from level 5, every 2 level ends and
    /// at least 90 s apart. Remote Config changes each number.
    /// </summary>
    public static AdsRules Default => new AdsRules(false, true, true, 5, 90, 2);

    /// <summary>Everything off (no Boot, tests).</summary>
    public static AdsRules Disabled => new AdsRules(false, false, false, 1, 0, 1);

    public bool BannerOn => Enabled && BannerEnabled;
    public bool InterstitialOn => Enabled && InterstitialEnabled;
}
