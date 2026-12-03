using System.Collections.Generic;

/// <summary>What an in-app product gives.</summary>
public enum IapProductKind
{
    /// <summary>A coin pack. Consumable: it can be bought again and again.</summary>
    Coins,
    /// <summary>"Remove ads". Non-consumable: bought once, Google Play gives it back on a new device.</summary>
    NoAds
}

/// <summary>One real-money product. The ID is the one in Play Console (Monetize > Products > One-time products).</summary>
public readonly struct IapProduct
{
    public readonly string Id;
    public readonly IapProductKind Kind;
    /// <summary>Coins of the pack when Remote Config says nothing (0 for NoAds).</summary>
    public readonly int DefaultCoins;

    public IapProduct(string id, IapProductKind kind, int defaultCoins = 0)
    {
        Id = id;
        Kind = kind;
        DefaultCoins = defaultCoins;
    }

    public bool IsConsumable => Kind == IapProductKind.Coins;
}

/// <summary>
/// The real-money products of the game, in shop order. The prices are NOT here: they live in Play Console and the
/// shop shows the store's localized price. The coins of each pack can change from Remote Config (iap_{id}_coins).
/// Adding a product: create it in Play Console with the same ID, then add a line here.
/// </summary>
public static class ShopCatalog
{
    public const string NoAdsId = "no_ads";

    public static readonly IReadOnlyList<IapProduct> Products = new[]
    {
        new IapProduct("coins_200", IapProductKind.Coins, 200),
        new IapProduct("coins_600", IapProductKind.Coins, 600),
        new IapProduct("coins_1000", IapProductKind.Coins, 1000),
        new IapProduct("coins_2000", IapProductKind.Coins, 2000),
        new IapProduct("coins_4000", IapProductKind.Coins, 4000),
        new IapProduct("coins_9000", IapProductKind.Coins, 9000),
        new IapProduct(NoAdsId, IapProductKind.NoAds),
    };

    public static bool TryGet(string id, out IapProduct product)
    {
        foreach (IapProduct p in Products)
        {
            if (p.Id == id)
            {
                product = p;
                return true;
            }
        }

        product = default;
        return false;
    }
}
