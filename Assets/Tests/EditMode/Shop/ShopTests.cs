using System.Collections.Generic;
using NUnit.Framework;

public class FakeShopWallet : IShopWallet
{
    public int Coins { get; set; } = 100;
    public readonly Dictionary<BoosterType, int> Boosters = new Dictionary<BoosterType, int>();
    public int Saves;

    public bool TryBuyBoosters(BoosterType type, int units, int price)
    {
        if (Coins < price) return false;
        Coins -= price;
        Boosters[type] = (Boosters.TryGetValue(type, out int n) ? n : 0) + units;
        Saves++;
        return true;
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
    public void SharedShop_WithoutBoot_IsSafe()
    {
        ShopServices.Set(null);

        Assert.AreEqual(3, new List<BoosterOffer>(ShopServices.Current.BoosterOffers).Count);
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
}
