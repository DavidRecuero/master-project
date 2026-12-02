using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shop content, the same in the main menu "Shop" tab and in the shop popup of the level. A scroll list that
/// the next sections fill (booster offers with coins, then the real-money products).
/// </summary>
public class ShopView : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;

    private void OnEnable()
    {
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>Scrolls to the booster offers (opened from a booster the player couldn't pay).</summary>
    public void FocusBoosters()
    {
        // The booster offers arrive with the next section of the shop
    }
}
