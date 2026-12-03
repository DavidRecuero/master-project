using UnityEngine;

/// <summary>
/// Plugs Unity IAP into the shop before the first scene: the game assembly can't see this one, so it is given
/// factories. In the editor the fake store has no real receipts, so they are not checked there.
/// </summary>
public static class UnityIapRegistration
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        ShopServices.StoreFactory = () => new UnityIapStore();
        ShopServices.ValidatorFactory = () => Application.isEditor
            ? new AcceptAllReceiptValidator()
            : new GooglePlayReceiptValidator();
    }
}
