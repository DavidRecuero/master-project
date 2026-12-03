using UnityEngine;

/// <summary>
/// The shop shared by the whole game, set up by the Boot. Until then it is a shop with the default offers and
/// no wallet (nothing can be bought), so ShopServices.Current is always safe to call.
/// </summary>
public static class ShopServices
{
    private static readonly ShopService None = new ShopService(ShopRules.Default, null);
    private static ShopService _current;

    public static ShopService Current => _current ?? None;

    public static bool IsSet => _current != null;

    public static void Set(ShopService shop) => _current = shop;

    // With "Enter Play Mode Options" (no domain reload) statics survive between Play sessions
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Set(null);
}
