using System;
using UnityEngine;

public class UserDataManager : MonoBehaviour, IUserDataProvider, IBoosterInventory, IProfileRepository, IShopWallet
{
    public static UserDataManager Instance { get; private set; }

    [Tooltip("Numbers of the lives system (Data/LivesConfig). Without it the defaults are used: 5 lives, 30 minutes, 20 coins.")]
    [SerializeField] private LivesConfig livesConfig;
    [Tooltip("Coins for winning a level (Data/RewardsConfig). Without it: 4.")]
    [SerializeField] private RewardsConfig rewardsConfig;

    public UserProfile Profile { get; private set; }
    private IUserDataService _dataService;
    private LivesService _lives;
    private LevelRewards _rewards;

    /// <summary>The player's lives, kept in this profile (so they are saved and synced with it).</summary>
    public ILivesService Lives => _lives;

    public int CurrentLevel => Profile != null ? Profile.CurrentLevel : 1;
    public int Coins => Profile != null ? Profile.Coins : 0;
    public string UserId => Profile != null ? Profile.UserId : "";

    /// <summary>Raised after every save on the device. The cloud sync listens to it.</summary>
    public event Action ProfileSaved;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // The device copy is always the one the game uses; CloudProfileSync keeps the cloud one equal
        _dataService = new LocalJsonUserDataService();
        Profile = _dataService.LoadProfile();

        _lives = new LivesService(LocalLivesRules, () => Profile, this, () => Save(), new SystemClock());
        _rewards = LevelRewards.From(rewardsConfig);
    }

    private LivesRules LocalLivesRules => livesConfig != null ? livesConfig.Rules : LivesRules.Default;

    private int LocalCoinsPerWin => rewardsConfig != null ? rewardsConfig.coinsPerWin : RewardsConfig.DefaultCoinsPerWin;

    /// <summary>
    /// Puts the remote settings over LivesConfig and RewardsConfig. Called by the Boot once, before the menu, so the
    /// numbers never change in the middle of a session. Empty values go back to the local assets.
    /// </summary>
    public void ApplyRemoteConfig(RemoteValues values)
    {
        _lives?.SetRules(GameTuning.Lives(values, LocalLivesRules));
        _rewards = new LevelRewards(GameTuning.CoinsPerWin(values, LocalCoinsPerWin));
    }

    private void OnEnable()
    {
        GameEvents.OnLevelCleared += AddLevelAndCoins;
        GameEvents.OnLevelFailed += AddFail;
        GameEvents.OnLevelAbandoned += AddFail;
    }

    private void OnDisable()
    {
        GameEvents.OnLevelCleared -= AddLevelAndCoins;
        GameEvents.OnLevelFailed -= AddFail;
        GameEvents.OnLevelAbandoned -= AddFail;
    }

    /// <summary>
    /// A launch: counts the day if it is a new one and remembers when it was. The Boot calls it once, after
    /// Remote Config read the activity of the previous launches.
    /// </summary>
    public void RegisterSession(DateTime utcNow)
    {
        if (Profile == null) return;

        long today = utcNow.Ticks / TimeSpan.TicksPerDay;
        long lastDay = Profile.LastSessionTicks / TimeSpan.TicksPerDay;
        if (Profile.LastSessionTicks <= 0 || today > lastDay) Profile.DaysPlayed++;

        Profile.LastSessionTicks = utcNow.Ticks;
        Save();
    }

    /// <summary>Lost or abandoned: one more in the streak (Remote Config segments the players who are stuck).</summary>
    private void AddFail()
    {
        if (Profile == null) return;

        Profile.FailStreak++;
        Save();
    }

    /// <summary>
    /// Level won: next level and the coin reward, saved together right away (closing the app on the win
    /// popup doesn't lose them, and there is nothing to "collect").
    /// </summary>
    private void AddLevelAndCoins()
    {
        int coins = (_rewards ?? LevelRewards.From(rewardsConfig)).CoinsForWin(Profile.CurrentLevel);

        Profile.CurrentLevel++;
        Profile.Coins += coins;
        Profile.FailStreak = 0;

        Save();
        Debug.Log($"Saved. CurrentLvl: {Profile.CurrentLevel}, Coins: {Profile.Coins} (+{coins})");

        if (coins > 0) GameEvents.TriggerCoinsChanged(Profile.Coins);
        GameEvents.TriggerLevelRewarded(coins);
    }

    /// <summary>
    /// Saves on the device and tells the listeners (cloud sync).
    /// touch: stamps the save time. False only when taking the cloud copy, which keeps its own.
    /// </summary>
    private void Save(bool touch = true)
    {
        if (touch) Profile.UpdatedAtTicks = DateTime.UtcNow.Ticks;

        _dataService.SaveProfile(Profile);
        ProfileSaved?.Invoke();
    }

    // --- IBoosterInventory ---

    public int GetCount(BoosterType type)
    {
        return Profile != null ? Profile.GetBoosterCount(type) : 0;
    }

    public bool TryConsume(BoosterType type)
    {
        int current = GetCount(type);
        if (current <= 0) return false;

        Profile.SetBoosterCount(type, current - 1);
        Save();
        return true;
    }

    public void Add(BoosterType type, int amount)
    {
        if (amount <= 0 || Profile == null) return;

        Profile.SetBoosterCount(type, GetCount(type) + amount);
        Save();
    }

    public void EnsureStarterStock(BoosterType type, int amount)
    {
        if (Profile == null || Profile.HasBoosterEntry(type)) return;

        Profile.SetBoosterCount(type, amount);
        Save();
    }

    // --- Currency spending (used to buy boosters once free stock runs out) ---

    public bool TrySpendCoins(int amount)
    {
        if (Profile == null || Profile.Coins < amount) return false;

        Profile.Coins -= amount;
        Save();
        GameEvents.TriggerCoinsChanged(Profile.Coins);
        return true;
    }

    // --- IShopWallet (shop purchases) ---

    /// <summary>Transactions kept in DeliveredPurchases. Google redelivers within days, so the last ones are enough.</summary>
    private const int MaxDeliveredPurchases = 100;

    public bool NoAds => Profile != null && Profile.NoAds;

    public bool WasDelivered(string transactionId) =>
        Profile != null && !string.IsNullOrEmpty(transactionId)
        && Profile.DeliveredPurchases != null && Profile.DeliveredPurchases.Contains(transactionId);

    public bool DeliverPurchase(string transactionId, int coins, bool noAds)
    {
        if (Profile == null || WasDelivered(transactionId)) return false;

        if (coins > 0) Profile.Coins += coins;
        if (noAds) Profile.NoAds = true;

        if (!string.IsNullOrEmpty(transactionId))
        {
            Profile.DeliveredPurchases ??= new System.Collections.Generic.List<string>();
            Profile.DeliveredPurchases.Add(transactionId);
            while (Profile.DeliveredPurchases.Count > MaxDeliveredPurchases) Profile.DeliveredPurchases.RemoveAt(0);
        }

        // One save for everything: the coins and the "already delivered" mark can never get out of step
        Save();
        if (coins > 0) GameEvents.TriggerCoinsChanged(Profile.Coins);
        return true;
    }

    public void RestoreNoAds()
    {
        if (Profile == null || Profile.NoAds) return;

        Profile.NoAds = true;
        Save();
    }

    public bool TryBuyBoosters(BoosterType type, int units, int price)
    {
        if (Profile == null || units <= 0 || price < 0 || Profile.Coins < price) return false;

        // One save for the coins and the boosters: they can never get out of step
        Profile.Coins -= price;
        Profile.SetBoosterCount(type, GetCount(type) + units);
        Save();
        GameEvents.TriggerCoinsChanged(Profile.Coins);
        return true;
    }

    // Only sets it if empty, so signing in later never relinks a player's existing local progress.
    // Used only when the cloud is off: with the cloud on, CloudProfileSync sets the owner (SetOwner).
    public void SetUserId(string userId)
    {
        if (Profile == null || string.IsNullOrEmpty(userId) || !string.IsNullOrEmpty(Profile.UserId)) return;

        Profile.UserId = userId;
        Save();
    }

    // --- IProfileRepository (cloud sync) ---

    public void ReplaceProfile(UserProfile profile)
    {
        if (profile == null) return;

        Profile = profile;
        Save(touch: false);
        GameEvents.TriggerCoinsChanged(Profile.Coins);
        _lives?.NotifyChanged();
    }

    public void SetOwner(string playerId)
    {
        if (Profile == null || string.IsNullOrEmpty(playerId) || Profile.UserId == playerId) return;

        Profile.UserId = playerId;
        Save(touch: false);
    }

    public void ResetData()
    {
        // New profile applying default values
        Profile = new UserProfile();

        Save();
        GameEvents.TriggerCoinsChanged(Profile.Coins);
        _lives?.NotifyChanged();

        Debug.Log($"[DataReset] CurrentLvl: {Profile.CurrentLevel}, Coins: {Profile.Coins}");
    }
}
