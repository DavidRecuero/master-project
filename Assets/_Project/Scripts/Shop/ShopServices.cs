using System;
using UnityEngine;

/// <summary>
/// The shop shared by the whole game, set up by the Boot. Until then it is a shop with the default offers, no
/// real-money products and no wallet (nothing can be bought), so ShopServices.Current is always safe to call.
/// </summary>
public static class ShopServices
{
    private static readonly ShopService None = new ShopService(ShopRules.Default, null);
    private static ShopService _current;

    public static ShopService Current => _current ?? None;

    public static bool IsSet => _current != null;

    /// <summary>
    /// Creates the real store (Unity IAP). Registered by UnityIapRegistration, which lives next to the Unity IAP
    /// package outside the game assembly. Null: no store (real-money products hidden).
    /// </summary>
    public static Func<IPurchaseStore> StoreFactory;

    /// <summary>Creates the receipt check for this platform (registered together with the store).</summary>
    public static Func<IReceiptValidator> ValidatorFactory;

    /// <summary>The real shop over the player's save. The store is only created when Remote Config turns IAP on.</summary>
    public static ShopService CreateDefault(ShopRules rules, IShopWallet wallet, Func<BoosterType, int> unitPrice)
    {
        rules ??= ShopRules.Default;
        IPurchaseStore store = rules.IapEnabled ? StoreFactory?.Invoke() : null;
        IReceiptValidator validator = ValidatorFactory?.Invoke();
        var purchases = new PurchaseService(rules, store, validator, wallet);
        return new ShopService(rules, wallet, unitPrice, purchases);
    }

    public static void Set(ShopService shop)
    {
        if (_current != null && !ReferenceEquals(_current, shop)) _current.Dispose();
        _current = shop;
    }

    // With "Enter Play Mode Options" (no domain reload) statics survive between Play sessions
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Set(null);
}
