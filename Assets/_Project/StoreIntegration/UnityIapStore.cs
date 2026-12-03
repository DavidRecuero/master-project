using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// IPurchaseStore on Unity IAP 5 (StoreController) and Google Play Billing.
///
/// Lives OUTSIDE the GameScripts assembly on purpose: here (Assembly-CSharp) the Unity IAP package and the
/// generated GooglePlayTangle are referenced automatically, and the game only knows the IPurchaseStore interface.
/// It registers itself in ShopServices at startup (UnityIapRegistration).
///
/// In the editor Unity IAP uses its fake store: purchases can be tested with a dialog, without Google.
/// </summary>
public sealed class UnityIapStore : IPurchaseStore
{
    private StoreController _controller;
    private Action<bool> _onInitialized;

    public bool IsReady { get; private set; }

    public event Action<StorePurchase> PurchasePending;
    public event Action<string, bool> PurchaseFailed;
    public event Action<string> PurchaseDeferred;
    public event Action<IReadOnlyList<string>> OwnedProductsFetched;

    public async void Initialize(IReadOnlyList<IapProduct> products, Action<bool> onDone)
    {
        _onInitialized = onDone;

        try
        {
            _controller = UnityIAPServices.StoreController();

            _controller.OnProductsFetched += OnProductsFetched;
            _controller.OnProductsFetchFailed += OnProductsFetchFailed;
            _controller.OnPurchasePending += OnPurchasePending;
            _controller.OnPurchaseFailed += OnPurchaseFailed;
            _controller.OnPurchaseDeferred += OnPurchaseDeferred;
            _controller.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _controller.OnPurchasesFetched += OnPurchasesFetched;
            _controller.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            _controller.OnStoreDisconnected += OnStoreDisconnected;

            // Unfinished purchases found when fetching purchases go through OnPurchasePending like new ones
            _controller.ProcessPendingOrdersOnPurchasesFetched(true);

            await _controller.Connect();

            var definitions = new List<ProductDefinition>();
            foreach (IapProduct product in products)
            {
                definitions.Add(new ProductDefinition(product.Id,
                    product.IsConsumable ? ProductType.Consumable : ProductType.NonConsumable));
            }

            _controller.FetchProducts(definitions);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Shop] Could not connect to the store: {e.Message}");
            FinishInitialize(false);
        }
    }

    public StorePrice GetPrice(string productId)
    {
        Product product = IsReady ? _controller.GetProductById(productId) : null;
        if (product == null || product.metadata == null) return default;

        return new StorePrice(product.metadata.localizedPriceString, product.metadata.localizedPrice,
            product.metadata.isoCurrencyCode);
    }

    public void Purchase(string productId)
    {
        Product product = IsReady ? _controller.GetProductById(productId) : null;
        if (product == null)
        {
            PurchaseFailed?.Invoke(productId, false);
            return;
        }

        _controller.PurchaseProduct(product);
    }

    public void Confirm(StorePurchase purchase)
    {
        if (purchase?.Token is PendingOrder order) _controller.ConfirmPurchase(order);
    }

    public void FetchPurchases()
    {
        if (IsReady) _controller.FetchPurchases();
    }

    // ---------- Unity IAP events ----------

    private void OnProductsFetched(List<Product> products)
    {
        Debug.Log($"[Shop] {products?.Count ?? 0} products from the store.");
        FinishInitialize(products != null && products.Count > 0);
    }

    private void OnProductsFetchFailed(ProductFetchFailed failure)
    {
        Debug.LogWarning($"[Shop] Products not fetched: {failure}");
        FinishInitialize(false);
    }

    private void FinishInitialize(bool ok)
    {
        IsReady = ok;
        Action<bool> callback = _onInitialized;
        _onInitialized = null;
        callback?.Invoke(ok);
    }

    private void OnPurchasePending(PendingOrder order)
    {
        string productId = FirstProductId(order);
        PurchasePending?.Invoke(new StorePurchase(productId, order.Info?.TransactionID, order.Info?.Receipt, order));
    }

    private void OnPurchaseFailed(FailedOrder order)
    {
        bool cancelled = order.FailureReason == PurchaseFailureReason.UserCancelled;
        if (!cancelled) Debug.LogWarning($"[Shop] Purchase failed: {order.FailureReason} {order.Details}");
        PurchaseFailed?.Invoke(FirstProductId(order), cancelled);
    }

    private void OnPurchaseDeferred(DeferredOrder order) => PurchaseDeferred?.Invoke(FirstProductId(order));

    // Confirm only fails in odd cases; the order stays pending and Unity IAP sends it again next session
    private void OnPurchaseConfirmed(Order order)
    {
        if (order is FailedOrder failed) Debug.LogWarning($"[Shop] Confirm failed: {failed.FailureReason} {failed.Details}");
    }

    private void OnPurchasesFetched(Orders orders)
    {
        var owned = new List<string>();
        if (orders?.ConfirmedOrders != null)
        {
            foreach (ConfirmedOrder order in orders.ConfirmedOrders)
            {
                string id = FirstProductId(order);
                if (!string.IsNullOrEmpty(id)) owned.Add(id);
            }
        }

        OwnedProductsFetched?.Invoke(owned);
    }

    private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure) =>
        Debug.LogWarning($"[Shop] Owned purchases not fetched: {failure}");

    private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
    {
        Debug.LogWarning($"[Shop] Store disconnected: {failure}");
        PurchaseFailed?.Invoke(null, false);
    }

    private static string FirstProductId(Order order)
    {
        IReadOnlyList<CartItem> items = order?.CartOrdered?.Items();
        return items != null && items.Count > 0 ? items[0].Product?.definition?.id : null;
    }
}
