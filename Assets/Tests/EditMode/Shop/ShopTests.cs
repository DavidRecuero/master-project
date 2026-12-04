using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Store stand-in: the test decides when Google answers and what it says.</summary>
public class FakePurchaseStore : IPurchaseStore
{
    public bool Ready = true;
    public bool AnswerInitLater;
    public int Inits, FetchPurchasesCalls;
    public readonly List<string> Purchases = new List<string>();
    public readonly List<StorePurchase> Confirmed = new List<StorePurchase>();
    public readonly Dictionary<string, StorePrice> Prices = new Dictionary<string, StorePrice>();
    private Action<bool> _pendingInit;

    public FakePurchaseStore()
    {
        foreach (IapProduct p in ShopCatalog.Products) Prices[p.Id] = new StorePrice("1,99 €", 1.99m, "EUR");
    }

    public bool IsReady { get; private set; }

    public event Action<StorePurchase> PurchasePending;
    public event Action<string, bool> PurchaseFailed;
    public event Action<string> PurchaseDeferred;
    public event Action<IReadOnlyList<string>> OwnedProductsFetched;

    public void Initialize(IReadOnlyList<IapProduct> products, Action<bool> onDone)
    {
        Inits++;
        if (AnswerInitLater) _pendingInit = onDone;
        else Finish(onDone);
    }

    public void FinishInit() => Finish(_pendingInit);

    private void Finish(Action<bool> onDone)
    {
        IsReady = Ready;
        onDone?.Invoke(Ready);
    }

    public StorePrice GetPrice(string productId) => Prices.TryGetValue(productId, out StorePrice p) ? p : default;
    public void Purchase(string productId) => Purchases.Add(productId);
    public void Confirm(StorePurchase purchase) => Confirmed.Add(purchase);
    public void FetchPurchases() => FetchPurchasesCalls++;

    public StorePurchase Pay(string productId, string transactionId = "tx-1")
    {
        var purchase = new StorePurchase(productId, transactionId, "{}", null);
        PurchasePending?.Invoke(purchase);
        return purchase;
    }

    public void Fail(string productId, bool cancelled) => PurchaseFailed?.Invoke(productId, cancelled);
    public void Defer(string productId) => PurchaseDeferred?.Invoke(productId);
    public void Owned(params string[] ids) => OwnedProductsFetched?.Invoke(ids);
}

public class FakeShopWallet : IShopWallet
{
    public int Coins { get; set; } = 100;
    public bool NoAds { get; private set; }
    public readonly Dictionary<BoosterType, int> Boosters = new Dictionary<BoosterType, int>();
    public readonly HashSet<string> Delivered = new HashSet<string>();
    public int Saves;

    public bool WasDelivered(string transactionId) => transactionId != null && Delivered.Contains(transactionId);

    public bool DeliverPurchase(string transactionId, int coins, bool noAds)
    {
        if (WasDelivered(transactionId)) return false;
        Coins += coins;
        if (noAds) NoAds = true;
        if (transactionId != null) Delivered.Add(transactionId);
        Saves++;
        return true;
    }

    public void RestoreNoAds() => NoAds = true;

    public bool TryBuyBoosters(BoosterType type, int units, int price)
    {
        if (Coins < price) return false;
        Coins -= price;
        Boosters[type] = (Boosters.TryGetValue(type, out int n) ? n : 0) + units;
        Saves++;
        return true;
    }
}

public class FixedValidator : IReceiptValidator
{
    public bool Answer = true;
    public bool IsValid(StorePurchase purchase) => Answer;
}

/// <summary>Real-money purchases: check, deliver once, then confirm.</summary>
public class PurchaseServiceTests
{
    private static readonly ShopRules On = new ShopRules(true, null, ShopRules.Default.BoosterOffers);

    private FakePurchaseStore _store;
    private FakeShopWallet _wallet;
    private FixedValidator _validator;
    private PurchaseService _service;

    [SetUp]
    public void SetUp()
    {
        _store = new FakePurchaseStore();
        _wallet = new FakeShopWallet();
        _validator = new FixedValidator();
        _service = new PurchaseService(On, _store, _validator, _wallet);
        _service.Initialize();
    }

    [TearDown]
    public void TearDown() => _service.Dispose();

    [Test]
    public void ShopOff_NeverConnects()
    {
        var store = new FakePurchaseStore();
        using var service = new PurchaseService(ShopRules.Default, store, _validator, _wallet);
        bool done = false;

        service.Initialize(() => done = true);

        Assert.IsTrue(done);
        Assert.AreEqual(0, store.Inits);
        Assert.IsFalse(service.IsAvailable);
    }

    [Test]
    public void Initialize_ConnectsAndAsksForOwnedPurchases()
    {
        Assert.IsTrue(_service.IsAvailable);
        Assert.AreEqual(1, _store.FetchPurchasesCalls);
    }

    [Test]
    public void StoreDown_NothingToSell()
    {
        var store = new FakePurchaseStore { Ready = false };
        using var service = new PurchaseService(On, store, _validator, _wallet);
        service.Initialize();

        PurchaseOutcome? outcome = null;
        service.Buy("coins_200", o => outcome = o);

        Assert.IsFalse(service.IsAvailable);
        Assert.AreEqual(PurchaseOutcome.Unavailable, outcome);
    }

    [Test]
    public void Buy_Paid_DeliversThenConfirms()
    {
        PurchaseOutcome? outcome = null;
        _service.Buy("coins_600", o => outcome = o);
        Assert.AreEqual("coins_600", _store.Purchases[0]);
        Assert.IsTrue(_service.IsBusy);

        _store.Pay("coins_600");

        Assert.AreEqual(700, _wallet.Coins);
        Assert.AreEqual(1, _store.Confirmed.Count);
        Assert.AreEqual(PurchaseOutcome.Delivered, outcome);
        Assert.IsFalse(_service.IsBusy);
    }

    [Test]
    public void Buy_AnnouncesTheStartOnce_BeforeTheStoreDialog()
    {
        var started = new List<string>();
        System.Action<string> onStarted = id => started.Add($"{id}:{_store.Purchases.Count}");
        GameEvents.OnIapStarted += onStarted;
        try
        {
            _service.Buy("coins_600", null);
            _service.Buy("coins_200", null);   // refused: another purchase is open
        }
        finally
        {
            GameEvents.OnIapStarted -= onStarted;
        }

        CollectionAssert.AreEqual(new[] { "coins_600:0" }, started, "Once, before the Google Play dialog opens");
    }

    [Test]
    public void Buy_Unavailable_AnnouncesNoStart()
    {
        int started = 0;
        System.Action<string> onStarted = _ => started++;
        GameEvents.OnIapStarted += onStarted;
        try
        {
            _service.Buy("not_a_product", null);
        }
        finally
        {
            GameEvents.OnIapStarted -= onStarted;
        }

        Assert.AreEqual(0, started);
    }

    [Test]
    public void SameTransactionTwice_DeliveredOnce_ConfirmedBothTimes()
    {
        _store.Pay("coins_200", "tx-A");
        _store.Pay("coins_200", "tx-A");   // Google sends it again (app closed before confirming)

        Assert.AreEqual(300, _wallet.Coins);
        Assert.AreEqual(2, _store.Confirmed.Count, "Confirmed again so Google stops sending it");
    }

    [Test]
    public void InvalidReceipt_NotDelivered_NotConfirmed()
    {
        _validator.Answer = false;
        PurchaseOutcome? outcome = null;
        _service.Buy("coins_9000", o => outcome = o);

        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("did not pass"));
        _store.Pay("coins_9000");

        Assert.AreEqual(100, _wallet.Coins);
        Assert.AreEqual(0, _store.Confirmed.Count, "Unconfirmed: Google refunds it");
        Assert.AreEqual(PurchaseOutcome.InvalidReceipt, outcome);
    }

    [Test]
    public void WithoutValidator_NothingIsDelivered()
    {
        var store = new FakePurchaseStore();
        using var service = new PurchaseService(On, store, null, _wallet);
        service.Initialize();

        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("did not pass"));
        store.Pay("coins_200");

        Assert.AreEqual(100, _wallet.Coins);
    }

    [Test]
    public void Cancelled_AndFailed_ReachTheButton()
    {
        PurchaseOutcome? outcome = null;
        _service.Buy("coins_200", o => outcome = o);
        _store.Fail("coins_200", cancelled: true);
        Assert.AreEqual(PurchaseOutcome.Cancelled, outcome);

        _service.Buy("coins_200", o => outcome = o);
        _store.Fail(null, cancelled: false);   // store disconnected: no product ID
        Assert.AreEqual(PurchaseOutcome.Failed, outcome);
        Assert.IsFalse(_service.IsBusy);
    }

    [Test]
    public void SlowPayment_PendingUntilGoogleConfirms()
    {
        PurchaseOutcome? outcome = null;
        _service.Buy("coins_2000", o => outcome = o);
        _store.Defer("coins_2000");

        Assert.AreEqual(PurchaseOutcome.PendingPayment, outcome);
        Assert.AreEqual(100, _wallet.Coins);

        _store.Pay("coins_2000", "tx-later");   // days later, maybe next session
        Assert.AreEqual(2100, _wallet.Coins);
    }

    [Test]
    public void SecondPurchaseWhileOneIsOpen_Refused()
    {
        _service.Buy("coins_200", null);
        PurchaseOutcome? second = null;

        _service.Buy("coins_600", o => second = o);

        Assert.AreEqual(PurchaseOutcome.Unavailable, second);
        Assert.AreEqual(1, _store.Purchases.Count);
    }

    [Test]
    public void RemoteConfigCoins_AreTheOnesDelivered()
    {
        var rules = new ShopRules(true, new Dictionary<string, int> { { "coins_200", 250 } }, null);
        var store = new FakePurchaseStore();
        using var service = new PurchaseService(rules, store, _validator, _wallet);
        service.Initialize();

        store.Pay("coins_200");

        Assert.AreEqual(350, _wallet.Coins);
    }

    [Test]
    public void NoAds_Bought_RaisesTheEventAndCantBeBoughtAgain()
    {
        int owned = 0;
        Action listener = () => owned++;
        GameEvents.OnNoAdsOwned += listener;

        _store.Pay(ShopCatalog.NoAdsId);
        PurchaseOutcome? again = null;
        _service.Buy(ShopCatalog.NoAdsId, o => again = o);
        GameEvents.OnNoAdsOwned -= listener;

        Assert.IsTrue(_wallet.NoAds);
        Assert.AreEqual(1, owned);
        Assert.AreEqual(PurchaseOutcome.Unavailable, again);
    }

    [Test]
    public void NoAds_RestoredFromGooglePlay()
    {
        int owned = 0;
        Action listener = () => owned++;
        GameEvents.OnNoAdsOwned += listener;

        _store.Owned(ShopCatalog.NoAdsId);
        _store.Owned(ShopCatalog.NoAdsId);
        GameEvents.OnNoAdsOwned -= listener;

        Assert.IsTrue(_wallet.NoAds);
        Assert.AreEqual(1, owned);
    }

    [Test]
    public void Delivered_RaisesRevenueEventWithPrice()
    {
        IapPurchaseInfo info = null;
        Action<IapPurchaseInfo> listener = i => info = i;
        GameEvents.OnIapPurchased += listener;

        _store.Pay("coins_1000");
        GameEvents.OnIapPurchased -= listener;

        Assert.AreEqual("coins_1000", info.ProductId);
        Assert.AreEqual("EUR", info.Currency);
        Assert.AreEqual(199, info.AmountInCents);
    }
}

/// <summary>Booster offers paid with coins: 10 units, cheaper than one by one, coins and boosters in one save.</summary>
public class ShopServiceTests
{
    private readonly List<string> _events = new List<string>();

    private void OnBought(BoosterType type, int units, int price) => _events.Add($"{type}:{units}:{price}");

    [SetUp]
    public void SetUp()
    {
        _events.Clear();
        GameEvents.OnShopBoostersBought += OnBought;
    }

    [TearDown]
    public void TearDown()
    {
        GameEvents.OnShopBoostersBought -= OnBought;
        ShopServices.Set(null);
    }

    [Test]
    public void BoosterOffer_PaysAndGivesInOneGo()
    {
        var wallet = new FakeShopWallet { Coins = 150 };
        var shop = new ShopService(ShopRules.Default, wallet, t => 15);

        Assert.IsTrue(shop.BuyBoosterOffer(BoosterType.Match));

        Assert.AreEqual(50, wallet.Coins);
        Assert.AreEqual(10, wallet.Boosters[BoosterType.Match]);
        Assert.AreEqual(1, wallet.Saves);
        CollectionAssert.AreEqual(new[] { "Match:10:100" }, _events);
    }

    [Test]
    public void BoosterOffer_NotEnoughCoins_NothingChanges()
    {
        var wallet = new FakeShopWallet { Coins = 99 };
        var shop = new ShopService(ShopRules.Default, wallet);

        Assert.IsFalse(shop.CanAfford(new BoosterOffer(BoosterType.Match, 10, 100)));
        Assert.IsFalse(shop.BuyBoosterOffer(BoosterType.Match));
        Assert.AreEqual(99, wallet.Coins);
        Assert.AreEqual(0, wallet.Saves);
        Assert.IsEmpty(_events);
    }

    [Test]
    public void DefaultOffers_AreCheaperThanOneByOne()
    {
        var prices = new Dictionary<BoosterType, int>
            { { BoosterType.Match, 15 }, { BoosterType.Shuffle, 10 }, { BoosterType.TrayClearer, 5 } };

        foreach (BoosterOffer offer in ShopRules.Default.BoosterOffers)
            Assert.Greater(offer.SavingPercent(prices[offer.Type]), 0, offer.Type.ToString());

        Assert.AreEqual(33, new BoosterOffer(BoosterType.Match, 10, 100).SavingPercent(15));
    }

    [Test]
    public void Offers_ComeInBoosterOrder()
    {
        var types = new List<BoosterType>();
        foreach (BoosterOffer offer in new ShopService(ShopRules.Default, null).BoosterOffers) types.Add(offer.Type);

        CollectionAssert.AreEqual(new[] { BoosterType.Match, BoosterType.Shuffle, BoosterType.TrayClearer }, types);
    }

    [Test]
    public void IapOff_OnlyBoosterOffersAreShown()
    {
        var wallet = new FakeShopWallet();
        var purchases = new PurchaseService(ShopRules.Default, new FakePurchaseStore(), null, wallet);
        var shop = new ShopService(ShopRules.Default, wallet, null, purchases);

        Assert.IsFalse(shop.IapAvailable);
        Assert.IsEmpty(new List<IapProduct>(shop.VisibleIapProducts));
        Assert.AreEqual(3, new List<BoosterOffer>(shop.BoosterOffers).Count);
    }

    [Test]
    public void IapOn_ShowsAllProducts_AndHidesNoAdsOnceOwned()
    {
        var wallet = new FakeShopWallet();
        var store = new FakePurchaseStore();
        var rules = new ShopRules(true, null, ShopRules.Default.BoosterOffers);
        var purchases = new PurchaseService(rules, store, new FixedValidator(), wallet);
        purchases.Initialize();
        var shop = new ShopService(rules, wallet, null, purchases);

        Assert.AreEqual(7, new List<IapProduct>(shop.VisibleIapProducts).Count);

        store.Pay(ShopCatalog.NoAdsId);
        Assert.AreEqual(6, new List<IapProduct>(shop.VisibleIapProducts).Count);
        purchases.Dispose();
    }

    [Test]
    public void SharedShop_WithoutBoot_IsSafe()
    {
        ShopServices.Set(null);

        Assert.AreEqual(3, new List<BoosterOffer>(ShopServices.Current.BoosterOffers).Count);
        Assert.IsFalse(ShopServices.Current.IapAvailable);
        Assert.IsFalse(ShopServices.Current.BuyBoosterOffer(BoosterType.Match));
    }
}

/// <summary>Remote Config over the booster offers.</summary>
public class ShopTuningTests
{
    [Test]
    public void NoRemoteValues_OffersAsDefault()
    {
        ShopRules rules = GameTuning.Shop(RemoteValues.Empty, ShopRules.Default);

        Assert.IsTrue(rules.TryGetOffer(BoosterType.Shuffle, out BoosterOffer shuffle));
        Assert.AreEqual(10, shuffle.Units);
        Assert.AreEqual(70, shuffle.Price);
    }

    [Test]
    public void RemoteValues_TuneTheOffers()
    {
        var remote = new RemoteValues(new Dictionary<string, string>
        {
            { RemoteKeys.BoosterOfferUnits(BoosterType.Match), "5" },
            { RemoteKeys.BoosterOfferPrice(BoosterType.Match), "60" },
        });

        ShopRules rules = GameTuning.Shop(remote, ShopRules.Default);

        rules.TryGetOffer(BoosterType.Match, out BoosterOffer match);
        Assert.AreEqual(5, match.Units);
        Assert.AreEqual(60, match.Price);
    }

    [Test]
    public void NoRemoteValues_RealMoneyOff()
    {
        ShopRules rules = GameTuning.Shop(RemoteValues.Empty, ShopRules.Default);

        Assert.IsFalse(rules.IapEnabled);
        Assert.AreEqual(9000, rules.CoinsFor(new IapProduct("coins_9000", IapProductKind.Coins, 9000)));
    }

    [Test]
    public void OutOfRangeValues_KeepTheLocalOnes()
    {
        var remote = new RemoteValues(new Dictionary<string, string>
        {
            { RemoteKeys.BoosterOfferUnits(BoosterType.Match), "0" },
            { RemoteKeys.BoosterOfferPrice(BoosterType.Match), "-5" },
        });

        ShopRules rules = GameTuning.Shop(remote, ShopRules.Default);

        rules.TryGetOffer(BoosterType.Match, out BoosterOffer match);
        Assert.AreEqual(10, match.Units);
        Assert.AreEqual(100, match.Price);
    }

    [Test]
    public void RemoteValues_TurnOnAndTune()
    {
        var remote = new RemoteValues(new Dictionary<string, string>
        {
            { RemoteKeys.IapEnabled, "true" },
            { RemoteKeys.IapCoins("coins_200"), "220" },
            { RemoteKeys.BoosterOfferUnits(BoosterType.Match), "5" },
            { RemoteKeys.BoosterOfferPrice(BoosterType.Match), "60" },
        });

        ShopRules rules = GameTuning.Shop(remote, ShopRules.Default);

        Assert.IsTrue(rules.IapEnabled);
        Assert.AreEqual(220, rules.CoinsFor(new IapProduct("coins_200", IapProductKind.Coins, 200)));
        rules.TryGetOffer(BoosterType.Match, out BoosterOffer match);
        Assert.AreEqual(5, match.Units);
        Assert.AreEqual(60, match.Price);
    }

    [Test]
    public void GooglePlayReceipt_DataAndSignatureAreRead()
    {
        string payload = JsonUtility.ToJson(new Payload { json = "{\"orderId\":\"GPA.1\"}", signature = "SIG" });
        string receipt = JsonUtility.ToJson(new Unified { Store = "GooglePlay", TransactionID = "t", Payload = payload });
        var info = new IapPurchaseInfo("coins_200", new StorePrice("1,99 €", 1.99m, "EUR"), receipt);

        Assert.IsTrue(info.TryGetGooglePlayData(out string json, out string signature));
        Assert.AreEqual("{\"orderId\":\"GPA.1\"}", json);
        Assert.AreEqual("SIG", signature);
        Assert.IsFalse(new IapPurchaseInfo("x", default, "not json").TryGetGooglePlayData(out _, out _));
    }

    [Serializable] private class Payload { public string json; public string signature; }
    [Serializable] private class Unified { public string Store; public string TransactionID; public string Payload; }
}

/// <summary>"Remove ads" switches the ads off for good.</summary>
public class NoAdsTests
{
    [Test]
    public void NoAdsOwned_HidesBannerAndStopsInterstitials()
    {
        var backend = new FakeAdsBackend();
        var ads = new AdsService(new AdsRules(true, true, true, 1, 0, 1), backend, new FakeClock());
        ads.Initialize(null);
        ads.SetGameplayScene(true);
        Assert.IsTrue(backend.BannerOnScreen);

        GameEvents.TriggerNoAdsOwned();

        Assert.IsTrue(ads.AdsRemoved);
        Assert.IsFalse(backend.BannerOnScreen);
        Assert.AreEqual(0f, ads.BannerReservedPixels);
        bool done = false;
        ads.TryShowInterstitial(10, AdPlacements.LevelWin, () => done = true);
        Assert.IsTrue(done);
        Assert.AreEqual(0, backend.Shows);
        ads.Dispose();
    }
}
