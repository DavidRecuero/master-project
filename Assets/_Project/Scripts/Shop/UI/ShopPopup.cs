using UnityEngine;

/// <summary>
/// The shop as a popup, for the level (tapping the coins, or a booster the player can't pay) and on top of other
/// popups (e.g. "out of lives" without enough coins). Same content as the main menu "Shop" tab.
/// </summary>
public class ShopPopup : PopupView
{
    [SerializeField] private ShopView shopView;

    public ShopView View => shopView;

    /// <summary>Scrolls to the booster offers.</summary>
    public void FocusBoosters()
    {
        if (shopView != null) shopView.FocusBoosters();
    }
}
