using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns the game events (GameEvents) into analytics events, so the gameplay knows nothing about analytics.
/// Everything goes through IAnalyticsService, which drops it all without consent.
///
/// The measuring plan:
///   Progression  Start / Complete / Fail "Level_012" (abandoning counts as Fail, plus the design event
///                Level:Abandoned with the level as value). Levels forced with Tools > Level Loader are not sent.
///   Resources    Coins only. Source: Reward/LevelWin. Sink: Booster/Match|Shuffle|TrayClearer, Life/Single|Refill.
///                The currency and item types are declared in Resources/GameAnalytics/Settings (Events tab):
///                GameAnalytics rejects resource events that are not declared there.
///   Design       Booster:Used:{Type}:Free|Coins, Booster:Denied:{Type}, Lives:OutOfLives,
///                Shop:Opened:{Tab|CoinsPill|OutOfLives|BoosterDenied}, Shop:Iap:Started:{productId},
///                Shop:Iap:{Cancelled|PendingPayment|Failed|InvalidReceipt|Unavailable}:{productId},
///                RateUs:Prompted (the Google Play review card was asked for; Google decides if it shows).
///                Shop funnel: Shop:Opened -> Shop:Iap:Started -> Business (paid) or Shop:Iap:{outcome}.
///   Ad           GameAnalytics ad events (Ad Activity reports): Show | FailedShow | Clicked, Banner | Interstitial,
///                SDK "admob", placement LevelWin | LevelRetry (interstitial) or Gameplay (banner).
///                FailedShow = the rules allowed an ad but none could show (no fill, offline): the fill rate.
///   Business     IAP revenue: currency, price in cents, "Coins"|"NoAds", product ID, cart "Shop" (Google receipt).
///   Resource     Source "Coins" {n} "IAP" {productId}; Sink "Coins" {price} "Shop" "{Type}Pack" (booster offers).
///                Item types "IAP" and "Shop" are declared in the GameAnalytics settings.
/// Errors and crashes are sent by the SDK itself (Settings > Advanced > Health tracking).
///
/// One shared tracker for the whole session, started by the Boot (StartShared).
/// </summary>
public sealed class AnalyticsEventsTracker
{
    public const string Currency = "Coins";
    public const string ItemReward = "Reward";
    public const string ItemBooster = "Booster";
    public const string ItemLife = "Life";
    public const string ItemIap = "IAP";
    public const string ItemShop = "Shop";

    /// <summary>The network that serves the ads (AdMob directly, no mediation). Lower case, as GameAnalytics asks.</summary>
    public const string AdSdk = "admob";

    private static AnalyticsEventsTracker _shared;

    private readonly IAnalyticsService _analytics;
    private readonly Func<int?> _levelBeingPlayed;
    private readonly HashSet<BoosterType> _paidWithCoins = new HashSet<BoosterType>();
    private int? _level;
    private bool _started;

    /// <param name="levelBeingPlayed">The level of the scene, or null when it must not be measured (forced level, no game). Read when a level loads.</param>
    public AnalyticsEventsTracker(IAnalyticsService analytics, Func<int?> levelBeingPlayed = null)
    {
        _analytics = analytics;
        _levelBeingPlayed = levelBeingPlayed ?? LevelFromGameManager;
    }

    /// <summary>Starts the shared tracker (Boot). A previous one stops, so events are never counted twice.</summary>
    public static void StartShared(IAnalyticsService analytics)
    {
        _shared?.Stop();
        _shared = new AnalyticsEventsTracker(analytics);
        _shared.Start();
    }

    // With "Enter Play Mode Options" (no domain reload) statics survive between Play sessions
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetShared()
    {
        _shared?.Stop();
        _shared = null;
    }

    /// <summary>Level names sort well in the dashboard: Level_001, Level_012, Level_120.</summary>
    public static string LevelName(int level) => $"Level_{level:000}";

    public void Start()
    {
        if (_started) return;
        _started = true;

        GameEvents.OnLevelLoaded += OnLevelLoaded;
        GameEvents.OnLevelCleared += OnLevelCleared;
        GameEvents.OnLevelFailed += OnLevelFailed;
        GameEvents.OnLevelAbandoned += OnLevelAbandoned;
        GameEvents.OnLevelRewarded += OnLevelRewarded;
        GameEvents.OnBoosterPurchased += OnBoosterPurchased;
        GameEvents.OnBoosterUsed += OnBoosterUsed;
        GameEvents.OnBoosterDenied += OnBoosterDenied;
        GameEvents.OnLivesBought += OnLivesBought;
        GameEvents.OnOutOfLives += OnOutOfLives;
        GameEvents.OnAdActivity += OnAdActivity;
        GameEvents.OnIapPurchased += OnIapPurchased;
        GameEvents.OnIapNotPurchased += OnIapNotPurchased;
        GameEvents.OnShopBoostersBought += OnShopBoostersBought;
        GameEvents.OnShopOpened += OnShopOpened;
        GameEvents.OnIapStarted += OnIapStarted;
        GameEvents.OnReviewRequested += OnReviewRequested;
    }

    public void Stop()
    {
        if (!_started) return;
        _started = false;

        GameEvents.OnLevelLoaded -= OnLevelLoaded;
        GameEvents.OnLevelCleared -= OnLevelCleared;
        GameEvents.OnLevelFailed -= OnLevelFailed;
        GameEvents.OnLevelAbandoned -= OnLevelAbandoned;
        GameEvents.OnLevelRewarded -= OnLevelRewarded;
        GameEvents.OnBoosterPurchased -= OnBoosterPurchased;
        GameEvents.OnBoosterUsed -= OnBoosterUsed;
        GameEvents.OnBoosterDenied -= OnBoosterDenied;
        GameEvents.OnLivesBought -= OnLivesBought;
        GameEvents.OnOutOfLives -= OnOutOfLives;
        GameEvents.OnAdActivity -= OnAdActivity;
        GameEvents.OnIapPurchased -= OnIapPurchased;
        GameEvents.OnIapNotPurchased -= OnIapNotPurchased;
        GameEvents.OnShopBoostersBought -= OnShopBoostersBought;
        GameEvents.OnShopOpened -= OnShopOpened;
        GameEvents.OnIapStarted -= OnIapStarted;
        GameEvents.OnReviewRequested -= OnReviewRequested;
    }

    // ---------- Progression ----------

    private void OnLevelLoaded(LevelData data)
    {
        _level = _levelBeingPlayed();
        _paidWithCoins.Clear();
        if (_level.HasValue) _analytics.Progression(AnalyticsProgressionStatus.Start, LevelName(_level.Value));
    }

    private void OnLevelCleared() => EndLevel(AnalyticsProgressionStatus.Complete);

    private void OnLevelFailed() => EndLevel(AnalyticsProgressionStatus.Fail);

    private void OnLevelAbandoned()
    {
        if (_level.HasValue) _analytics.Design("Level:Abandoned", _level.Value);
        EndLevel(AnalyticsProgressionStatus.Fail);
    }

    // Each level ends once: a later result event of the same attempt is ignored
    private void EndLevel(AnalyticsProgressionStatus status)
    {
        if (!_level.HasValue) return;
        _analytics.Progression(status, LevelName(_level.Value));
        _level = null;
    }

    // ---------- Resources ----------

    private void OnLevelRewarded(int coins) =>
        _analytics.Resource(AnalyticsResourceFlow.Source, Currency, coins, ItemReward, "LevelWin");

    private void OnBoosterPurchased(BoosterType type, int price)
    {
        _paidWithCoins.Add(type);
        _analytics.Resource(AnalyticsResourceFlow.Sink, Currency, price, ItemBooster, type.ToString());
    }

    private void OnLivesBought(int lives, int price) =>
        _analytics.Resource(AnalyticsResourceFlow.Sink, Currency, price, ItemLife, lives == 1 ? "Single" : "Refill");

    // ---------- Design ----------

    private void OnBoosterUsed(BoosterType type)
    {
        // OnBoosterPurchased comes right before OnBoosterUsed when the booster was paid with coins
        string payment = _paidWithCoins.Remove(type) ? "Coins" : "Free";
        _analytics.Design($"Booster:Used:{type}:{payment}");
    }

    private void OnBoosterDenied(BoosterType type) => _analytics.Design($"Booster:Denied:{type}");

    private void OnOutOfLives() => _analytics.Design("Lives:OutOfLives");

    private void OnReviewRequested() => _analytics.Design("RateUs:Prompted");

    // ---------- Ads ----------

    private void OnAdActivity(AdKind kind, AdActivity activity, string placement) =>
        _analytics.Ad(kind, activity, AdSdk, placement);

    // ---------- Defaults ----------

    private static int? LevelFromGameManager()
    {
        GameManager game = GameManager.Instance;
        if (game == null || game.IsDebugLevel) return null;
        return game.CurrentLevelIndex;
    }

    // ---------- Shop ----------

    private void OnIapPurchased(IapPurchaseInfo info)
    {
        if (info == null) return;

        bool isNoAds = info.ProductId == ShopCatalog.NoAdsId;
        info.TryGetGooglePlayData(out string receipt, out string signature);
        _analytics.Business(info.Currency, info.AmountInCents, isNoAds ? "NoAds" : "Coins", info.ProductId, "Shop", receipt, signature);

        if (!isNoAds && ShopCatalog.TryGet(info.ProductId, out IapProduct product))
        {
            int coins = ShopServices.Current.CoinsOf(product);
            _analytics.Resource(AnalyticsResourceFlow.Source, Currency, coins, ItemIap, info.ProductId);
        }
    }

    private void OnIapNotPurchased(string productId, PurchaseOutcome outcome) =>
        _analytics.Design($"Shop:Iap:{outcome}:{(string.IsNullOrEmpty(productId) ? "Unknown" : productId)}");

    private void OnShopOpened(ShopEntry from) => _analytics.Design($"Shop:Opened:{from}");

    private void OnIapStarted(string productId) =>
        _analytics.Design($"Shop:Iap:Started:{(string.IsNullOrEmpty(productId) ? "Unknown" : productId)}");

    private void OnShopBoostersBought(BoosterType type, int units, int price) =>
        _analytics.Resource(AnalyticsResourceFlow.Sink, Currency, price, ItemShop, $"{type}Pack");
}
