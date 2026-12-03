/// <summary>
/// Keys of the Remote Config settings. The same names are in the Unity Dashboard (Remote Config) and in
/// Config/RemoteConfig/GameTuning.rc, the file that deploys them (Services > Deployment).
/// A key that is missing on the server keeps the value of the local config asset (LivesConfig, BoosterDefinition...).
/// </summary>
public static class RemoteKeys
{
    // Lives (LivesConfig)
    public const string LivesMax = "lives_max";
    public const string LivesMinutesPerLife = "lives_minutes_per_life";
    public const string LivesCoinsPerLife = "lives_coins_per_life";

    // Level rewards (RewardsConfig)
    public const string RewardCoinsPerWin = "reward_coins_per_win";

    // Rate Us (RateUsConfig)
    public const string RateUsFirstLevel = "rateus_first_level";
    public const string RateUsMaxPrompts = "rateus_max_prompts";
    public const string RateUsDaysBetween = "rateus_days_between";
    public const string RateUsDelaySeconds = "rateus_delay_seconds";

    // Kill switches
    public const string AnalyticsEnabled = "analytics_enabled";

    // Ads (AdsRules). Off unless the server says otherwise
    public const string AdsEnabled = "ads_enabled";
    public const string AdsBannerEnabled = "ads_banner_enabled";
    public const string AdsInterstitialEnabled = "ads_interstitial_enabled";
    public const string AdsInterstitialFirstLevel = "ads_interstitial_first_level";
    public const string AdsInterstitialCooldownSeconds = "ads_interstitial_cooldown_seconds";
    public const string AdsInterstitialLevelsBetween = "ads_interstitial_levels_between";

    // Shop. Real-money products off unless the server says otherwise
    public const string IapEnabled = "iap_enabled";

    // Segmentation: set by the Game Overrides, reported to analytics (see PlayerSegments)
    public const string Segment = "segment";
    public const string Experiment = "experiment";
    public const string Lifecycle = "lifecycle";

    /// <summary>Coins one use costs once the free stock runs out, e.g. "booster_match_price".</summary>
    public static string BoosterPrice(BoosterType type) => $"booster_{Slug(type)}_price";

    /// <summary>Free uses a new player starts with, e.g. "booster_trayclearer_starter". Only new players get it.</summary>
    public static string BoosterStarter(BoosterType type) => $"booster_{Slug(type)}_starter";

    /// <summary>Coins a real-money pack gives, e.g. "iap_coins_200_coins".</summary>
    public static string IapCoins(string productId) => $"iap_{productId}_coins";

    /// <summary>Boosters in the coin offer, e.g. "shop_match_offer_units".</summary>
    public static string BoosterOfferUnits(BoosterType type) => $"shop_{Slug(type)}_offer_units";

    /// <summary>Coin price of the booster offer, e.g. "shop_match_offer_price".</summary>
    public static string BoosterOfferPrice(BoosterType type) => $"shop_{Slug(type)}_offer_price";

    private static string Slug(BoosterType type) => type.ToString().ToLowerInvariant();
}
