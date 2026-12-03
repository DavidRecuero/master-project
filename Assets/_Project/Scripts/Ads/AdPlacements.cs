/// <summary>
/// Where an ad shows. Sent to the ads SDK (placement, dashboard reports) and to analytics (Ads:Interstitial:Shown:{placement}).
/// Only letters: GameAnalytics refuses some symbols in design events.
/// </summary>
public static class AdPlacements
{
    /// <summary>"Next level" on the win popup.</summary>
    public const string LevelWin = "LevelWin";
    /// <summary>"Retry" on the lose popup.</summary>
    public const string LevelRetry = "LevelRetry";
}
