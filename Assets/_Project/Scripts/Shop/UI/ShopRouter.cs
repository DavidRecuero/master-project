using UnityEngine;

/// <summary>
/// Decides where the shop opens when the game asks for it (GameEvents.OnCoinStoreRequested: the coins pill, the
/// "Get coins" button of "out of lives"; GameEvents.OnBoosterDenied: a booster without coins to pay it):
///   - main menu with nothing on top: switches to the "Shop" tab;
///   - anywhere else (level, or over another popup): opens the shop popup on top.
/// Installs itself before the first scene (so it also works when Play starts from another scene). The popup
/// prefab is in Resources/Shop/ShopPopup.
/// </summary>
public static class ShopRouter
{
    public const string PopupResourcePath = "Shop/ShopPopup";

    private static bool _installed;
    private static ShopPopup _prefab;

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        GameEvents.OnCoinStoreRequested += OpenShop;
        GameEvents.OnBoosterDenied += OpenForBoosters;
    }

    public static void OpenShop() => Open(focusBoosters: false);

    private static void OpenForBoosters(BoosterType type) => Open(focusBoosters: true);

    private static void Open(bool focusBoosters)
    {
        PopupService popups = PopupService.Instance;

        if (MainMenuTabs.Current != null && (popups == null || popups.Count == 0))
        {
            MainMenuTabs.Current.ShowShop(focusBoosters);
            return;
        }

        if (popups == null)
        {
            Debug.LogWarning("[Shop] No PopupService. Start from the Boot scene.");
            return;
        }

        if (_prefab == null) _prefab = Resources.Load<ShopPopup>(PopupResourcePath);
        if (_prefab == null)
        {
            Debug.LogWarning($"[Shop] Missing popup prefab at Resources/{PopupResourcePath}.");
            return;
        }

        ShopPopup popup = popups.Open(_prefab);
        if (popup != null && focusBoosters) popup.FocusBoosters();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInstall() => Install();

    // With "Enter Play Mode Options" (no domain reload) statics survive between Play sessions
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        if (_installed)
        {
            GameEvents.OnCoinStoreRequested -= OpenShop;
            GameEvents.OnBoosterDenied -= OpenForBoosters;
        }
        _installed = false;
        _prefab = null;
    }
}
