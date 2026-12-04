using System;

public static class GameEvents
{
    public static event Action OnLevelCleared;
    public static event Action OnLevelFailed;
    /// <summary>The player abandoned the level from Settings (it counts as lost). Raised just before going back to the menu.</summary>
    public static event Action OnLevelAbandoned;
    public static event Action<BoosterType> OnBoosterUsed;
    public static event Action OnTrayChanged;
    public static event Action OnBoardChanged;
    public static event Action<Item, Pipe> OnItemCollectedByPlayer;
    public static event Action<Item, Pipe, UnityEngine.Vector2Int> OnItemRemovedFromBoard;
    public static event Action<LevelData> OnLevelLoaded;
    /// <summary>A barrel lost lives. The int is the lives left: 0 means it just broke open.</summary>
    public static event Action<Item, int> OnBarrelDamaged;
    /// <summary>The player's coin balance changed. The int is the new balance.</summary>
    public static event Action<int> OnCoinsChanged;
    /// <summary>The player asked for more coins (coins pill, "out of lives"). The shop opens (ShopRouter).</summary>
    public static event Action<ShopEntry> OnCoinStoreRequested;
    /// <summary>Three (or more) items of one color just matched in the tray. The int is their colorID.</summary>
    public static event Action<int> OnMatchCompleted;
    /// <summary>An item reached its slot in the tray (after the fly-in animation).</summary>
    public static event Action<Item> OnItemLandedInTray;
    /// <summary>A hidden item showed its real color when it entered the tray.</summary>
    public static event Action<Item> OnHiddenItemRevealed;
    /// <summary>The fog moved one step.</summary>
    public static event Action OnFogMoved;
    /// <summary>The player tried a booster with no free stock and not enough coins.</summary>
    public static event Action<BoosterType> OnBoosterDenied;
    /// <summary>The player got the reward of the level just won. The int is the coins given (already added and saved).</summary>
    public static event Action<int> OnLevelRewarded;
    /// <summary>The player changed a privacy choice (consent popup, Settings, debug reset). The bool is the new "may use".</summary>
    public static event Action<ConsentPurpose, bool> OnConsentChanged;
    /// <summary>A booster was paid with coins (no free stock left). Raised just before OnBoosterUsed. The int is the price.</summary>
    public static event Action<BoosterType, int> OnBoosterPurchased;
    /// <summary>Lives were bought with coins. The ints are the lives given and the coins paid.</summary>
    public static event Action<int, int> OnLivesBought;
    /// <summary>The player tried to play with no lives left (the "out of lives" popup opens).</summary>
    public static event Action OnOutOfLives;
    /// <summary>The Google Play review card was asked for (Rate Us). The next interstitial is skipped.</summary>
    public static event Action OnReviewRequested;
    /// <summary>Something happened to an ad: shown, failed to show or tapped. The string is its placement (AdPlacements).</summary>
    public static event Action<AdKind, AdActivity, string> OnAdActivity;
    /// <summary>Boosters bought with coins in the shop. Type, units given and coins paid.</summary>
    public static event Action<BoosterType, int, int> OnShopBoostersBought;
    /// <summary>A real-money purchase was delivered: product, price and receipt (revenue analytics).</summary>
    public static event Action<IapPurchaseInfo> OnIapPurchased;
    /// <summary>A real-money purchase did not end in a delivery. Product ID and outcome.</summary>
    public static event Action<string, PurchaseOutcome> OnIapNotPurchased;
    /// <summary>The player owns "Remove ads" (bought now or restored). Ads stop for good.</summary>
    public static event Action OnNoAdsOwned;
    /// <summary>The shop was opened (tab or popup). Where it was opened from.</summary>
    public static event Action<ShopEntry> OnShopOpened;
    /// <summary>A real-money purchase started (the Google Play dialog opens). Product ID.</summary>
    public static event Action<string> OnIapStarted;

    public static void TriggerLevelCleared() => OnLevelCleared?.Invoke();
    public static void TriggerLevelFailed() => OnLevelFailed?.Invoke();
    public static void TriggerLevelAbandoned() => OnLevelAbandoned?.Invoke();
    public static void TriggerBoosterUsed(BoosterType type) => OnBoosterUsed?.Invoke(type);
    public static void TriggerTrayChanged() => OnTrayChanged?.Invoke();
    public static void TriggerBoardChanged() => OnBoardChanged?.Invoke();
    public static void TriggerItemCollectedByPlayer(Item item, Pipe pipe) => OnItemCollectedByPlayer?.Invoke(item, pipe);
    public static void TriggerItemRemovedFromBoard(Item item, Pipe pipe, UnityEngine.Vector2Int cell) => OnItemRemovedFromBoard?.Invoke(item, pipe, cell);
    public static void TriggerLevelLoaded(LevelData data) => OnLevelLoaded?.Invoke(data);
    public static void TriggerBarrelDamaged(Item barrel, int livesLeft) => OnBarrelDamaged?.Invoke(barrel, livesLeft);
    public static void TriggerCoinsChanged(int balance) => OnCoinsChanged?.Invoke(balance);
    public static void TriggerCoinStoreRequested(ShopEntry from) => OnCoinStoreRequested?.Invoke(from);
    public static void TriggerMatchCompleted(int colorId) => OnMatchCompleted?.Invoke(colorId);
    public static void TriggerItemLandedInTray(Item item) => OnItemLandedInTray?.Invoke(item);
    public static void TriggerHiddenItemRevealed(Item item) => OnHiddenItemRevealed?.Invoke(item);
    public static void TriggerFogMoved() => OnFogMoved?.Invoke();
    public static void TriggerBoosterDenied(BoosterType type) => OnBoosterDenied?.Invoke(type);
    public static void TriggerLevelRewarded(int coins) => OnLevelRewarded?.Invoke(coins);
    public static void TriggerConsentChanged(ConsentPurpose purpose, bool granted) => OnConsentChanged?.Invoke(purpose, granted);
    public static void TriggerBoosterPurchased(BoosterType type, int price) => OnBoosterPurchased?.Invoke(type, price);
    public static void TriggerLivesBought(int lives, int price) => OnLivesBought?.Invoke(lives, price);
    public static void TriggerOutOfLives() => OnOutOfLives?.Invoke();
    public static void TriggerReviewRequested() => OnReviewRequested?.Invoke();
    public static void TriggerAdActivity(AdKind kind, AdActivity activity, string placement) => OnAdActivity?.Invoke(kind, activity, placement);
    public static void TriggerShopBoostersBought(BoosterType type, int units, int price) => OnShopBoostersBought?.Invoke(type, units, price);
    public static void TriggerIapPurchased(IapPurchaseInfo info) => OnIapPurchased?.Invoke(info);
    public static void TriggerIapNotPurchased(string productId, PurchaseOutcome outcome) => OnIapNotPurchased?.Invoke(productId, outcome);
    public static void TriggerNoAdsOwned() => OnNoAdsOwned?.Invoke();
    public static void TriggerShopOpened(ShopEntry from) => OnShopOpened?.Invoke(from);
    public static void TriggerIapStarted(string productId) => OnIapStarted?.Invoke(productId);
}