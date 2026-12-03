using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shop content, the same in the main menu "Shop" tab and in the shop popup of the level:
///   - Boosters: the coin offers (10 units cheaper than one by one), always. Grey without enough coins (tapping
///     it then gives error feedback instead of buying).
/// The real-money products (no ads, coin packs) arrive in their own sections, above the boosters.
/// </summary>
public class ShopView : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;

    [Header("Boosters")]
    [SerializeField] private RectTransform boostersSection;
    [SerializeField] private Transform boostersGrid;
    [Tooltip("One per BoosterType, in enum order: Match, Shuffle, TrayClearer")]
    [SerializeField] private Sprite[] boosterIcons;

    [Header("Cards")]
    [SerializeField] private ShopItemView itemPrefab;

    private readonly List<(ShopItemView view, BoosterOffer offer)> _offerItems = new List<(ShopItemView, BoosterOffer)>();
    private ShopService _shop;

    /// <summary>Optional injection (tests). Without it, the shared shop of the Boot.</summary>
    public void Initialize(ShopService shop)
    {
        _shop = shop;
        Rebuild();
    }

    private ShopService Shop => _shop ?? ShopServices.Current;

    private void OnEnable()
    {
        GameEvents.OnCoinsChanged += HandleCoinsChanged;
        Rebuild();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    private void OnDisable()
    {
        GameEvents.OnCoinsChanged -= HandleCoinsChanged;
    }

    /// <summary>Scrolls to the booster offers (opened from a booster the player couldn't pay).</summary>
    public void FocusBoosters()
    {
        if (scroll == null || boostersSection == null) return;

        Canvas.ForceUpdateCanvases();
        RectTransform content = scroll.content;
        RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        float scrollable = content.rect.height - viewport.rect.height;
        if (scrollable <= 0f) return;

        // Distance from the top of the content to the top of the section
        Vector3 sectionTop = content.InverseTransformPoint(boostersSection.TransformPoint(new Vector3(0f, boostersSection.rect.yMax, 0f)));
        float fromTop = content.rect.yMax - sectionTop.y;
        scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - fromTop / scrollable);
    }

    /// <summary>Recreates the cards from the shop's current state. Public for tests.</summary>
    public void Rebuild()
    {
        ShopService shop = Shop;

        foreach ((ShopItemView view, BoosterOffer _) in _offerItems)
        {
            if (view != null) Destroy(view.gameObject);
        }
        _offerItems.Clear();

        if (itemPrefab != null && boostersGrid != null)
        {
            foreach (BoosterOffer offer in shop.BoosterOffers)
            {
                ShopItemView view = Instantiate(itemPrefab, boostersGrid);
                BoosterType type = offer.Type;
                view.ShowOffer(offer, shop.SavingPercent(offer), BoosterIcon(type), () => BuyOffer(type));
                _offerItems.Add((view, offer));
            }
        }

        RefreshInteractable();
    }

    private void BuyOffer(BoosterType type)
    {
        Shop.BuyBoosterOffer(type);
        RefreshInteractable();
    }

    private void HandleCoinsChanged(int balance) => RefreshInteractable();

    private void RefreshInteractable()
    {
        ShopService shop = Shop;
        foreach ((ShopItemView view, BoosterOffer offer) in _offerItems)
        {
            if (view != null) view.SetAffordable(shop.CanAfford(offer));
        }
    }

    private Sprite BoosterIcon(BoosterType type)
    {
        int index = (int)type;
        return boosterIcons != null && index >= 0 && index < boosterIcons.Length ? boosterIcons[index] : null;
    }
}
