/// <summary>
/// Checks that a purchase really comes from Google Play for this app and this product, before delivering it.
/// Today on the device (GooglePlayTangle + the app's license key); with the Economy migration it moves to the
/// server and only this implementation changes.
/// </summary>
public interface IReceiptValidator
{
    bool IsValid(StorePurchase purchase);
}

/// <summary>Accepts everything. Only for the editor (Unity IAP's fake store has no real receipts) and tests.</summary>
public sealed class AcceptAllReceiptValidator : IReceiptValidator
{
    public bool IsValid(StorePurchase purchase) => purchase != null;
}

/// <summary>Accepts nothing: what the shop uses when no real check is registered (never deliver unchecked).</summary>
public sealed class RejectAllReceiptValidator : IReceiptValidator
{
    public bool IsValid(StorePurchase purchase) => false;
}
