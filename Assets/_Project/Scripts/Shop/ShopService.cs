using System;
using System.Collections.Generic;

/// <summary>
/// The shop as the UI sees it: the booster offers paid with coins.
/// </summary>
public sealed class ShopService
{
    private readonly IShopWallet _wallet;
    private readonly Func<BoosterType, int> _unitPrice;

    /// <param name="unitPrice">Coin price of one booster (BoosterManager's price), for the "-33%" badge.</param>
    public ShopService(ShopRules rules, IShopWallet wallet, Func<BoosterType, int> unitPrice = null)
    {
        Rules = rules ?? ShopRules.Default;
        _wallet = wallet;
        _unitPrice = unitPrice;
    }

    public ShopRules Rules { get; }

    public IEnumerable<BoosterOffer> BoosterOffers => Rules.BoosterOffers;

    public int Coins => _wallet != null ? _wallet.Coins : 0;

    public bool CanAfford(BoosterOffer offer) => _wallet != null && _wallet.Coins >= offer.Price;

    /// <summary>Saving of the offer against buying one by one, in percent (0 if unknown).</summary>
    public int SavingPercent(BoosterOffer offer) => _unitPrice != null ? offer.SavingPercent(_unitPrice(offer.Type)) : 0;

    /// <summary>Pays the coins and adds the boosters. False if the coins are not enough.</summary>
    public bool BuyBoosterOffer(BoosterType type)
    {
        if (_wallet == null || !Rules.TryGetOffer(type, out BoosterOffer offer)) return false;
        if (!_wallet.TryBuyBoosters(type, offer.Units, offer.Price)) return false;

        GameEvents.TriggerShopBoostersBought(type, offer.Units, offer.Price);
        return true;
    }
}
