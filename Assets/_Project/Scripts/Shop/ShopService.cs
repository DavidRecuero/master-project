using System;
using System.Collections.Generic;

/// <summary>
/// The shop as the UI sees it: booster offers paid with coins (always) and real-money products (through
/// PurchaseService, only when Remote Config turns them on and the store answered).
/// </summary>
public sealed class ShopService : IDisposable
{
    private readonly IShopWallet _wallet;
    private readonly Func<BoosterType, int> _unitPrice;
    private readonly PurchaseService _purchases;

    /// <param name="unitPrice">Coin price of one booster (BoosterManager's price), for the "-33%" badge.</param>
    /// <param name="purchases">Real-money purchases. Null: none (only the coin offers).</param>
    public ShopService(ShopRules rules, IShopWallet wallet, Func<BoosterType, int> unitPrice = null,
                       PurchaseService purchases = null)
    {
        Rules = rules ?? purchases?.Rules ?? ShopRules.Default;
        _wallet = wallet;
        _unitPrice = unitPrice;
        _purchases = purchases;
    }

    public ShopRules Rules { get; }

    public PurchaseService Purchases => _purchases;

    // ---------- Real money ----------

    /// <summary>Real-money products are shown (shop on in Remote Config and the store is ready).</summary>
    public bool IapAvailable => _purchases != null && _purchases.IsAvailable;

    /// <summary>The products to show, in catalog order. "Remove ads" is left out once owned.</summary>
    public IEnumerable<IapProduct> VisibleIapProducts
    {
        get
        {
            if (!IapAvailable) yield break;

            foreach (IapProduct product in ShopCatalog.Products)
            {
                if (product.Kind == IapProductKind.NoAds && _purchases.OwnsNoAds) continue;
                if (!_purchases.PriceOf(product.Id).IsValid) continue;   // the store didn't return it
                yield return product;
            }
        }
    }

    public StorePrice PriceOf(IapProduct product) => _purchases != null ? _purchases.PriceOf(product.Id) : default;

    public int CoinsOf(IapProduct product) => Rules.CoinsFor(product);

    public bool IsBuying => _purchases != null && _purchases.IsBusy;

    public void Buy(IapProduct product, Action<PurchaseOutcome> onDone)
    {
        if (_purchases == null)
        {
            onDone?.Invoke(PurchaseOutcome.Unavailable);
            return;
        }

        _purchases.Buy(product.Id, onDone);
    }

    // ---------- Coins ----------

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

    public void Dispose() => _purchases?.Dispose();
}
