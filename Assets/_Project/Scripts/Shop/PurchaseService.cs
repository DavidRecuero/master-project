using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Real-money purchases, the safe way. For every paid purchase the store reports:
///   1. Check the receipt (IReceiptValidator). A bad one is NOT delivered and NOT confirmed: Google refunds
///      unconfirmed purchases by itself after a few days.
///   2. Deliver it (coins / "no ads") and remember the transaction, in one save (IShopWallet.DeliverPurchase).
///   3. Only then confirm it to the store.
/// If the app dies between 2 and 3, the store sends the purchase again next session: it is confirmed without
/// delivering twice. If it dies before 2, it is delivered then. Nothing is lost and nothing is given twice.
///
/// Pure C#: the store, the validator and the wallet come from outside, so the flow is tested in EditMode.
/// </summary>
public sealed class PurchaseService : IDisposable
{
    private readonly IPurchaseStore _store;
    private readonly IReceiptValidator _validator;
    private readonly IShopWallet _wallet;
    private ShopRules _rules;

    private string _buyingProductId;
    private Action<PurchaseOutcome> _onBuyDone;
    private bool _initializing;
    private bool _disposed;

    public PurchaseService(ShopRules rules, IPurchaseStore store, IReceiptValidator validator, IShopWallet wallet)
    {
        _rules = rules ?? ShopRules.Default;
        _store = store;
        // Fails closed: without a receipt check nothing is delivered
        _validator = validator ?? new RejectAllReceiptValidator();
        _wallet = wallet;

        if (_store != null)
        {
            _store.PurchasePending += OnPurchasePending;
            _store.PurchaseFailed += OnPurchaseFailed;
            _store.PurchaseDeferred += OnPurchaseDeferred;
            _store.OwnedProductsFetched += OnOwnedProductsFetched;
        }
    }

    public ShopRules Rules => _rules;

    /// <summary>Real-money products can be shown and bought: the shop is on and the store answered.</summary>
    public bool IsAvailable => _rules.IapEnabled && _store != null && _store.IsReady && !_disposed;

    /// <summary>A purchase dialog is open: the shop blocks other buttons.</summary>
    public bool IsBusy => _buyingProductId != null;

    public bool OwnsNoAds => _wallet != null && _wallet.NoAds;

    /// <summary>Connects to the store if the shop is on. onDone always runs.</summary>
    public void Initialize(Action onDone = null)
    {
        if (!_rules.IapEnabled || _store == null || _store.IsReady || _initializing)
        {
            onDone?.Invoke();
            return;
        }

        _initializing = true;
        _store.Initialize(ShopCatalog.Products, ok =>
        {
            _initializing = false;
            Debug.Log(ok ? "[Shop] Store ready." : "[Shop] Store not available. Real-money products hidden.");

            // Owned "no ads" and purchases left unfinished in an earlier session
            if (ok && !_disposed) _store.FetchPurchases();
            onDone?.Invoke();
        });
    }

    /// <summary>The price to show on the button, from the store. Empty while it is not available.</summary>
    public StorePrice PriceOf(string productId) => IsAvailable ? _store.GetPrice(productId) : default;

    /// <summary>Coins a pack gives this session (Remote Config).</summary>
    public int CoinsOf(IapProduct product) => _rules.CoinsFor(product);

    /// <summary>
    /// Starts a purchase. onDone runs once with how it ended (for the UI: close a spinner, show a message).
    /// While one purchase is open, others are refused (Unavailable).
    /// </summary>
    public void Buy(string productId, Action<PurchaseOutcome> onDone)
    {
        if (!IsAvailable || IsBusy || !ShopCatalog.TryGet(productId, out IapProduct product)
            || (product.Kind == IapProductKind.NoAds && OwnsNoAds))
        {
            onDone?.Invoke(PurchaseOutcome.Unavailable);
            return;
        }

        _buyingProductId = productId;
        _onBuyDone = onDone;
        GameEvents.TriggerIapStarted(productId);
        _store.Purchase(productId);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_store == null) return;

        _store.PurchasePending -= OnPurchasePending;
        _store.PurchaseFailed -= OnPurchaseFailed;
        _store.PurchaseDeferred -= OnPurchaseDeferred;
        _store.OwnedProductsFetched -= OnOwnedProductsFetched;
    }

    // ---------- Store events ----------

    private void OnPurchasePending(StorePurchase purchase)
    {
        if (purchase == null || _wallet == null) return;

        if (!ShopCatalog.TryGet(purchase.ProductId, out IapProduct product))
        {
            // Not ours (an old product removed from the catalog): nothing to deliver, leave it to Google
            Debug.LogWarning($"[Shop] Unknown product {purchase.ProductId}. Not delivered.");
            Finish(purchase.ProductId, PurchaseOutcome.Failed);
            return;
        }

        // Already delivered in an earlier session (the app closed before confirming): just confirm it
        if (_wallet.WasDelivered(purchase.TransactionId))
        {
            _store.Confirm(purchase);
            Finish(purchase.ProductId, PurchaseOutcome.Delivered, raiseEvent: false);
            return;
        }

        if (!_validator.IsValid(purchase))
        {
            Debug.LogWarning($"[Shop] Receipt for {purchase.ProductId} did not pass the check. Not delivered.");
            Finish(purchase.ProductId, PurchaseOutcome.InvalidReceipt);
            return;
        }

        int coins = product.Kind == IapProductKind.Coins ? _rules.CoinsFor(product) : 0;
        bool noAds = product.Kind == IapProductKind.NoAds;

        _wallet.DeliverPurchase(purchase.TransactionId, coins, noAds);
        _store.Confirm(purchase);

        Debug.Log($"[Shop] Delivered {purchase.ProductId} ({(noAds ? "no ads" : coins + " coins")}).");
        if (noAds) GameEvents.TriggerNoAdsOwned();
        GameEvents.TriggerIapPurchased(new IapPurchaseInfo(purchase.ProductId, _store.GetPrice(purchase.ProductId), purchase.Receipt));
        Finish(purchase.ProductId, PurchaseOutcome.Delivered, raiseEvent: false);
    }

    private void OnPurchaseFailed(string productId, bool cancelled) =>
        Finish(productId, cancelled ? PurchaseOutcome.Cancelled : PurchaseOutcome.Failed);

    private void OnPurchaseDeferred(string productId) => Finish(productId, PurchaseOutcome.PendingPayment);

    // A purchase confirmed in an earlier session (or on another device): only "no ads" gives something back
    private void OnOwnedProductsFetched(IReadOnlyList<string> productIds)
    {
        if (productIds == null || _wallet == null) return;

        foreach (string id in productIds)
        {
            if (id != ShopCatalog.NoAdsId || _wallet.NoAds) continue;

            _wallet.RestoreNoAds();
            Debug.Log("[Shop] \"Remove ads\" restored from Google Play.");
            GameEvents.TriggerNoAdsOwned();
        }
    }

    private void Finish(string productId, PurchaseOutcome outcome, bool raiseEvent = true)
    {
        if (raiseEvent && outcome != PurchaseOutcome.Delivered) GameEvents.TriggerIapNotPurchased(productId, outcome);

        // Only the purchase the player started closes its dialog (redelivered ones arrive on their own)
        // (a failure without a product ID, e.g. the store disconnected, closes the open one too)
        if (_buyingProductId == null || (productId != null && _buyingProductId != productId)) return;

        Action<PurchaseOutcome> callback = _onBuyDone;
        _buyingProductId = null;
        _onBuyDone = null;
        callback?.Invoke(outcome);
    }
}
