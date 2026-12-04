/// <summary>
/// Where an ad shows. Sent to the ads SDK (placement, dashboard reports) and to analytics (ad events).
/// Only letters: GameAnalytics refuses some symbols.
/// </summary>
public static class AdPlacements
{
    /// <summary>"Next level" on the win popup.</summary>
    public const string LevelWin = "LevelWin";
    /// <summary>"Retry" on the lose popup.</summary>
    public const string LevelRetry = "LevelRetry";
    /// <summary>The bottom banner, during the levels.</summary>
    public const string Gameplay = "Gameplay";
}
