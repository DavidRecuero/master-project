/// <summary>Where the player is in a progression (a level).</summary>
public enum AnalyticsProgressionStatus
{
    Start,
    Complete,
    Fail,
}

/// <summary>Direction of a resource: Source = the player gets it, Sink = the player spends it.</summary>
public enum AnalyticsResourceFlow
{
    Source,
    Sink,
}

/// <summary>
/// The analytics provider behind the game (GameAnalytics today). Only AnalyticsService talks to it, and only
/// with consent: the game never calls the provider directly, so changing provider means writing one new backend.
/// </summary>
public interface IAnalyticsBackend
{
    /// <summary>True once the provider was started. It is never "un-started": withdrawing consent stops the sending.</summary>
    bool IsInitialized { get; }

    /// <summary>Starts the provider (session, automatic error reports...). Called once, the first time there is consent.</summary>
    void Initialize();

    /// <summary>Turns the sending on or off. Off also drops what would be sent: nothing is kept for later.</summary>
    void SetSubmissionEnabled(bool enabled);

    /// <summary>
    /// Starts a session (the app came back to the foreground, or consent was given again). Sessions are handled by
    /// the game, not by the provider: on its own, the provider would open a session (and contact its server) every
    /// time the app comes back, even without consent.
    /// </summary>
    void StartSession();

    /// <summary>Ends the session (the app went to the background, or consent was withdrawn).</summary>
    void EndSession();

    /// <summary>Progression event, e.g. Start "Level_012". score: optional (only Complete/Fail).</summary>
    void Progression(AnalyticsProgressionStatus status, string progression01, string progression02 = null, int? score = null);

    /// <summary>Resource event, e.g. Source "Coins" 20 "Reward" "LevelWin". Currency and item type must be declared in the provider settings.</summary>
    void Resource(AnalyticsResourceFlow flow, string currency, float amount, string itemType, string itemId);

    /// <summary>Design (custom) event, e.g. "Booster:Used:Shuffle". Up to 5 parts separated by ':'.</summary>
    void Design(string eventId, float? value = null);

    /// <summary>
    /// Business (revenue) event for a Google Play purchase: currency, price in cents, item type and ID, where it
    /// was bought, and Google's purchase data and signature so the provider can verify it.
    /// </summary>
    void Business(string currency, int amountInCents, string itemType, string itemId, string cartType, string receipt, string signature);

    /// <summary>
    /// Ad event: shown, failed to show or tapped, for the ad SDK (lower case, no spaces: "admob") and the placement.
    /// Feeds the provider's ad reports (impressions per user, fill rate, taps).
    /// </summary>
    void Ad(AdKind kind, AdActivity activity, string adSdk, string placement);

    /// <summary>
    /// Custom dimensions attached to the events from now on: 01 = segment, 02 = A/B variant, 03 = lifecycle
    /// (see PlayerSegments). The values must be declared in the provider settings. Null or empty: left as it was.
    /// </summary>
    void SetCustomDimensions(string dimension01, string dimension02, string dimension03);
}
