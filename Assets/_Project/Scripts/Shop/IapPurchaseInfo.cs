using System;
using UnityEngine;

/// <summary>A delivered real-money purchase, for analytics (revenue): product, price paid and the store receipt.</summary>
public sealed class IapPurchaseInfo
{
    public readonly string ProductId;
    /// <summary>ISO 4217 currency of the price, e.g. "EUR". Empty if the store didn't give it.</summary>
    public readonly string Currency;
    /// <summary>Price in cents of that currency (GameAnalytics business events use cents).</summary>
    public readonly int AmountInCents;
    /// <summary>Unity IAP unified receipt.</summary>
    public readonly string Receipt;

    public IapPurchaseInfo(string productId, StorePrice price, string receipt)
    {
        ProductId = productId;
        Currency = price.Currency ?? "";
        AmountInCents = (int)Math.Round(price.Amount * 100m);
        Receipt = receipt ?? "";
    }

    /// <summary>
    /// Google Play purchase data and signature inside the unified receipt (Payload = {"json": ..., "signature": ...}),
    /// which GameAnalytics uses to verify the revenue. False if the receipt is not from Google Play.
    /// </summary>
    public bool TryGetGooglePlayData(out string purchaseJson, out string signature)
    {
        purchaseJson = null;
        signature = null;
        if (string.IsNullOrEmpty(Receipt)) return false;

        try
        {
            UnifiedReceipt unified = JsonUtility.FromJson<UnifiedReceipt>(Receipt);
            if (unified == null || string.IsNullOrEmpty(unified.Payload)) return false;

            GooglePayload payload = JsonUtility.FromJson<GooglePayload>(unified.Payload);
            if (payload == null || string.IsNullOrEmpty(payload.json)) return false;

            purchaseJson = payload.json;
            signature = payload.signature;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    [Serializable]
    private class UnifiedReceipt
    {
        public string Store;
        public string TransactionID;
        public string Payload;
    }

    [Serializable]
    private class GooglePayload
    {
        public string json;
        public string signature;
    }
}
