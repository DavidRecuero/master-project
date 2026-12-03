using System.Collections.Generic;

/// <summary>
/// What the shop sells this session (Remote Config over these local values, see GameTuning.Shop):
///   - real-money products only with IapEnabled (off by default: a build never sells by accident);
///   - the coins of each pack;
///   - the booster offers (coins only), always on.
/// </summary>
public sealed class ShopRules
{
    public readonly bool IapEnabled;
    private readonly Dictionary<string, int> _coins;
    private readonly Dictionary<BoosterType, BoosterOffer> _offers;

    public ShopRules(bool iapEnabled, IDictionary<string, int> coinsByProduct, IEnumerable<BoosterOffer> offers)
    {
        IapEnabled = iapEnabled;
        _coins = coinsByProduct != null ? new Dictionary<string, int>(coinsByProduct) : new Dictionary<string, int>();
        _offers = new Dictionary<BoosterType, BoosterOffer>();
        if (offers != null)
        {
            foreach (BoosterOffer offer in offers) _offers[offer.Type] = offer;
        }
    }

    /// <summary>
    /// Local values: real-money shop off; packs as in ShopCatalog; 10 boosters for about 30% less than one by one
    /// (single prices 15 / 10 / 5 coins: Match 100, Shuffle 70, TrayClearer 35).
    /// </summary>
    public static ShopRules Default => new ShopRules(false, null, new[]
    {
        new BoosterOffer(BoosterType.Match, 10, 100),
        new BoosterOffer(BoosterType.Shuffle, 10, 70),
        new BoosterOffer(BoosterType.TrayClearer, 10, 35),
    });

    /// <summary>Coins a pack gives (the catalog value if nothing else was set).</summary>
    public int CoinsFor(IapProduct product) =>
        _coins.TryGetValue(product.Id, out int coins) ? coins : product.DefaultCoins;

    /// <summary>Booster offers in BoosterType order.</summary>
    public IEnumerable<BoosterOffer> BoosterOffers
    {
        get
        {
            foreach (BoosterType type in System.Enum.GetValues(typeof(BoosterType)))
            {
                if (_offers.TryGetValue(type, out BoosterOffer offer)) yield return offer;
            }
        }
    }

    public bool TryGetOffer(BoosterType type, out BoosterOffer offer) => _offers.TryGetValue(type, out offer);

    public IReadOnlyDictionary<string, int> CoinsByProduct => _coins;
}
