/// <summary>
/// Whether an interstitial may show when the player leaves a result screen. Pure: tested in EditMode.
/// </summary>
public static class InterstitialPolicy
{
    /// <param name="level">Level that just ended.</param>
    /// <param name="levelEndsSinceLast">Level ends since the last interstitial (or since the session started), this one included.</param>
    /// <param name="secondsSinceLast">Seconds since the last interstitial (or since the session started).</param>
    /// <param name="skipThisOne">Something else just interrupted the player (the review card): no ad on top.</param>
    public static bool ShouldShow(AdsRules rules, int level, int levelEndsSinceLast, double secondsSinceLast, bool skipThisOne) =>
        rules.InterstitialOn
        && !skipThisOne
        && level >= rules.InterstitialFirstLevel
        && levelEndsSinceLast >= rules.InterstitialLevelsBetween
        && secondsSinceLast >= rules.InterstitialCooldownSeconds;
}
