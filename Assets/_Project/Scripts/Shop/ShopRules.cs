using System.Collections.Generic;

/// <summary>
/// What the shop sells this session (Remote Config over these local values, see GameTuning.Shop): the booster
/// offers paid with coins, always on.
/// </summary>
public sealed class ShopRules
{
    private readonly Dictionary<BoosterType, BoosterOffer> _offers;

    public ShopRules(IEnumerable<BoosterOffer> offers)
    {
        _offers = new Dictionary<BoosterType, BoosterOffer>();
        if (offers != null)
        {
            foreach (BoosterOffer offer in offers) _offers[offer.Type] = offer;
        }
    }

    /// <summary>
    /// Local values: 10 boosters for about 30% less than one by one
    /// (single prices 15 / 10 / 5 coins: Match 100, Shuffle 70, TrayClearer 35).
    /// </summary>
    public static ShopRules Default => new ShopRules(new[]
    {
        new BoosterOffer(BoosterType.Match, 10, 100),
        new BoosterOffer(BoosterType.Shuffle, 10, 70),
        new BoosterOffer(BoosterType.TrayClearer, 10, 35),
    });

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
}
