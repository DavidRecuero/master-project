using System;
using System.Collections.Generic;

/// <summary>A purchase the store reports. Token is the store's own order object (only the store reads it).</summary>
public sealed class StorePurchase
{
    public readonly string ProductId;
    public readonly string TransactionId;
    /// <summary>Unity IAP unified receipt (JSON with Store, TransactionID and Payload).</summary>
    public readonly string Receipt;
    public readonly object Token;

    public StorePurchase(string productId, string transactionId, string receipt, object token)
    {
        ProductId = productId;
        TransactionId = transactionId;
        Receipt = receipt;
        Token = token;
    }
}

/// <summary>Price of a product as the store gives it, in the player's currency.</summary>
public readonly struct StorePrice
{
    /// <summary>Ready to show, e.g. "1,99 €" or "$1.99".</summary>
    public readonly string Text;
    public readonly decimal Amount;
    /// <summary>ISO 4217, e.g. "EUR".</summary>
    public readonly string Currency;

    public StorePrice(string text, decimal amount, string currency)
    {
        Text = text;
        Amount = amount;
        Currency = currency;
    }

    public bool IsValid => !string.IsNullOrEmpty(Text);
}

/// <summary>
/// The app store behind the shop (Google Play through Unity IAP 5). Only PurchaseService talks to it.
/// The implementation lives outside the game assembly (UnityIapStore, next to the Unity IAP package) and registers
/// itself in PurchaseServices.StoreFactory; tests use a fake.
/// Every event arrives on the main thread.
/// </summary>
public interface IPurchaseStore
{
    /// <summary>Connected and products fetched: prices can be shown and purchases started.</summary>
    bool IsReady { get; }

    /// <summary>Connects to the store and fetches these products. onDone(true) once IsReady.</summary>
    void Initialize(IReadOnlyList<IapProduct> products, Action<bool> onDone);

    StorePrice GetPrice(string productId);

    /// <summary>Opens the store's payment dialog.</summary>
    void Purchase(string productId);

    /// <summary>Finishes a purchase after delivering it (consumes coin packs, acknowledges "no ads").</summary>
    void Confirm(StorePurchase purchase);

    /// <summary>Asks the store for the purchases the player already owns (non-consumables) and unfinished ones.</summary>
    void FetchPurchases();

    /// <summary>A paid purchase waiting to be checked, delivered and confirmed. Also unfinished ones from earlier sessions.</summary>
    event Action<StorePurchase> PurchasePending;

    /// <summary>A purchase that didn't go through: product ID and whether the player cancelled it.</summary>
    event Action<string, bool> PurchaseFailed;

    /// <summary>Paid with a slow method: the product ID. PurchasePending comes later, when Google confirms it.</summary>
    event Action<string> PurchaseDeferred;

    /// <summary>Product IDs of the purchases already confirmed in an earlier session (e.g. "no_ads").</summary>
    event Action<IReadOnlyList<string>> OwnedProductsFetched;
}
