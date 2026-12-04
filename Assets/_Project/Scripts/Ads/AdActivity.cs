/// <summary>The ad formats of the game (analytics: GameAnalytics ad type).</summary>
public enum AdKind
{
    Banner,
    Interstitial
}

/// <summary>What happened to an ad (analytics: GameAnalytics ad action).</summary>
public enum AdActivity
{
    /// <summary>The ad was on screen: a banner impression, or an interstitial shown and closed.</summary>
    Shown,
    /// <summary>The ad should have shown but could not: a banner without fill, or an interstitial not loaded or failing to open.</summary>
    FailedToShow,
    /// <summary>The player tapped the ad.</summary>
    Clicked
}
