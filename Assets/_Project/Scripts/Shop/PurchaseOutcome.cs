/// <summary>How a real-money purchase ended, for the UI and analytics.</summary>
public enum PurchaseOutcome
{
    /// <summary>Paid, checked and delivered.</summary>
    Delivered,
    /// <summary>The player closed the Google Play dialog.</summary>
    Cancelled,
    /// <summary>Paid with a slow method (e.g. cash at a shop): delivered when Google confirms the payment.</summary>
    PendingPayment,
    /// <summary>The store said no (no connection, product unavailable, already owned...).</summary>
    Failed,
    /// <summary>The receipt didn't pass the check: nothing is delivered, Google refunds it in a few days.</summary>
    InvalidReceipt,
    /// <summary>The store is not ready, the shop is off, or another purchase is in progress.</summary>
    Unavailable
}
