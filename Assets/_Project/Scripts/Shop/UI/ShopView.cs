using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shop content, the same in the main menu "Shop" tab and in the shop popup of the level:
///   - No ads: one wide row, until the player owns it.
///   - Coins: the real-money packs.
///     Both only when Remote Config turns real money on (iap_enabled) and Google Play answered. Prices come from
///     the store, in the player's currency.
///   - Boosters: the coin offers (10 units cheaper than one by one), always. Grey without enough coins: tapping
///     it gives error feedback and, if the coin packs are shown, scrolls to them.
/// After a purchase, what was bought flies from the buy button into the coin pill (IconFlyEffect), each arrival
/// vibrating: coins make the pill count up as they land; boosters (on their blue frame) only make it bump (the
/// coins they cost are already gone). "Remove ads" has nothing to fly: it gets a sound and a long, strong vibration.
/// Only feedback: the purchase is saved before it starts.
/// </summary>
public class ShopView : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;

    [Header("No ads")]
    [Tooltip("Header + row, hidden when real money is off or \"Remove ads\" is owned")]
    [SerializeField] private GameObject noAdsSection;
    [SerializeField] private ShopItemView noAdsItem;

    [Header("Coins")]
    [Tooltip("Header + grid of the coin packs, hidden when real money is off")]
    [SerializeField] private RectTransform coinsSection;
    [SerializeField] private Transform coinsGrid;
    [Tooltip("One per coin pack, smallest first")]
    [SerializeField] private Sprite[] coinPackIcons;

    [Header("Boosters")]
    [SerializeField] private RectTransform boostersSection;
    [SerializeField] private Transform boostersGrid;
    [Tooltip("One per BoosterType, in enum order: Match, Shuffle, TrayClearer")]
    [SerializeField] private Sprite[] boosterIcons;

    [Header("Cards")]
    [SerializeField] private ShopItemView itemPrefab;

    [Header("Store")]
    [Tooltip("Seconds between checks while the store is still connecting")]
    [SerializeField] private float storeCheckSeconds = 0.5f;

    [Header("Purchase feedback")]
    [Tooltip("Icons flying from the buy button into the coin pill after a purchase")]
    [SerializeField] private IconFlySettings flySettings = new IconFlySettings();
    [Tooltip("Sound after buying \"Remove ads\" (it gives no coins, so the coin sound doesn't play)")]
    [SerializeField] private SfxId noAdsSfx = SfxId.LevelWin;
    [Tooltip("Vibration after buying \"Remove ads\": each step plays its type after its delay (seconds from the start)")]
    [SerializeField] private HapticStep[] noAdsHaptics =
    {
        new HapticStep(HapticType.HeavyImpact, 0f),
        new HapticStep(HapticType.HeavyImpact, 0.12f),
        new HapticStep(HapticType.HeavyImpact, 0.24f),
        new HapticStep(HapticType.Success, 0.45f)
    };

    private readonly List<ShopItemView> _coinItems = new List<ShopItemView>();
    private readonly List<(ShopItemView view, BoosterOffer offer)> _offerItems = new List<(ShopItemView, BoosterOffer)>();
    private ShopService _shop;
    private bool _shownIap;
    private float _nextStoreCheck;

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
        GameEvents.OnNoAdsOwned += Rebuild;
        Rebuild();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    private void OnDisable()
    {
        GameEvents.OnCoinsChanged -= HandleCoinsChanged;
        GameEvents.OnNoAdsOwned -= Rebuild;
    }

    // The store connects in the background: the products appear as soon as it answers
    private void Update()
    {
        if (_shownIap || !Shop.Rules.IapEnabled || Time.unscaledTime < _nextStoreCheck) return;
        _nextStoreCheck = Time.unscaledTime + storeCheckSeconds;
        if (Shop.IapAvailable) Rebuild();
    }

    /// <summary>Scrolls to the booster offers (opened from a booster the player couldn't pay).</summary>
    public void FocusBoosters() => FocusOn(boostersSection);

    /// <summary>Scrolls to the coin packs, if they are shown.</summary>
    public void FocusCoins()
    {
        if (coinsSection != null && coinsSection.gameObject.activeInHierarchy) FocusOn(coinsSection);
    }

    private void FocusOn(RectTransform section)
    {
        if (scroll == null || section == null) return;

        Canvas.ForceUpdateCanvases();
        RectTransform content = scroll.content;
        RectTransform viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        float scrollable = content.rect.height - viewport.rect.height;
        if (scrollable <= 0f) return;

        // Distance from the top of the content to the top of the section
        Vector3 sectionTop = content.InverseTransformPoint(section.TransformPoint(new Vector3(0f, section.rect.yMax, 0f)));
        float fromTop = content.rect.yMax - sectionTop.y;
        scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - fromTop / scrollable);
    }

    /// <summary>Recreates the cards from the shop's current state. Public for tests.</summary>
    public void Rebuild()
    {
        ShopService shop = Shop;

        foreach (ShopItemView view in _coinItems)
        {
            if (view != null) Destroy(view.gameObject);
        }
        _coinItems.Clear();
        foreach ((ShopItemView view, BoosterOffer _) in _offerItems)
        {
            if (view != null) Destroy(view.gameObject);
        }
        _offerItems.Clear();

        _shownIap = shop.IapAvailable;
        bool noAdsShown = false;

        if (_shownIap && itemPrefab != null && coinsGrid != null)
        {
            int packIndex = 0;
            foreach (IapProduct product in shop.VisibleIapProducts)
            {
                IapProduct captured = product;
                string price = shop.PriceOf(product).Text;

                if (product.Kind == IapProductKind.NoAds)
                {
                    if (noAdsItem == null) continue;
                    noAdsItem.ShowNoAds(price, () => BuyIap(captured, noAdsItem));
                    noAdsShown = true;
                    continue;
                }

                ShopItemView view = Instantiate(itemPrefab, coinsGrid);
                view.ShowCoins(shop.CoinsOf(product), price, PackIcon(packIndex++), () => BuyIap(captured, view));
                _coinItems.Add(view);
            }
        }

        if (noAdsSection != null) noAdsSection.SetActive(noAdsShown);
        if (coinsSection != null) coinsSection.gameObject.SetActive(_coinItems.Count > 0);

        if (itemPrefab != null && boostersGrid != null)
        {
            foreach (BoosterOffer offer in shop.BoosterOffers)
            {
                ShopItemView view = Instantiate(itemPrefab, boostersGrid);
                BoosterOffer captured = offer;
                view.ShowOffer(offer, shop.SavingPercent(offer), BoosterIcon(offer.Type), () => BuyOffer(captured, view),
                               FocusCoins);
                _offerItems.Add((view, offer));
            }
        }

        RefreshInteractable();
    }

    private void BuyIap(IapProduct product, ShopItemView source)
    {
        Shop.Buy(product, outcome =>
        {
            if (this == null) return;   // closed while Google's dialog was open: the pill already shows the coins

            // Before Rebuild: it replaces the cards, and the coins fly out of this one
            if (outcome == PurchaseOutcome.Delivered && product.Kind == IapProductKind.Coins)
            {
                PlayCoinsFlight(source, Shop.CoinsOf(product));
            }
            else if (outcome == PurchaseOutcome.Delivered && product.Kind == IapProductKind.NoAds)
            {
                // Nothing to fly and no coins (so no coin sound): its own sound and a long vibration
                if (noAdsSfx != SfxId.None && AudioManager.Instance != null) AudioManager.Instance.PlaySfx(noAdsSfx);
                HapticSequence.Play(noAdsHaptics);
            }

            // Whatever the outcome, the cards show the new state (e.g. the "No ads" row goes away once owned)
            Rebuild();
        });
        RefreshInteractable();
    }

    private void BuyOffer(BoosterOffer offer, ShopItemView source)
    {
        if (Shop.BuyBoosterOffer(offer.Type)) PlayBoostersFlight(source, offer);
        RefreshInteractable();
    }

    // ---------- Purchase feedback ----------

    // The coins are already in the balance (and the pill already showed it): the pill goes back to the old
    // number and counts up as they land
    private void PlayCoinsFlight(ShopItemView source, int coins)
    {
        CoinsView wallet = CoinsView.Visible;
        if (source == null || wallet == null || coins <= 0) return;

        IconFlySettings s = flySettings ?? new IconFlySettings();
        int icons = IconFlyMath.IconCount(coins, s.amountPerIcon, s.minIcons, s.maxIcons);

        wallet.BeginCountUp(wallet.Balance - coins);
        IconFlyEffect.Play(wallet.CoinSprite, source.BuyButtonRect, wallet.FlyTarget, icons,
            i => { if (wallet != null) wallet.AddArrived(IconFlyMath.Share(coins, icons, i)); },
            () => { if (wallet != null) wallet.EndCountUp(); },
            s);
    }

    // One icon per booster bought (10), on its blue frame, into the pill as well; it bumps but its number doesn't move
    private void PlayBoostersFlight(ShopItemView source, BoosterOffer offer)
    {
        CoinsView wallet = CoinsView.Visible;
        if (source == null || wallet == null) return;

        IconFlySettings s = flySettings ?? new IconFlySettings();
        int icons = Mathf.Clamp(offer.Units, 1, Mathf.Max(1, s.maxIcons));

        IconFlyEffect.Play(BoosterIcon(offer.Type), source.BuyButtonRect, wallet.FlyTarget, icons,
            _ => { if (wallet != null) wallet.Pulse(); },
            null,
            s,
            source.FlyVisual,    // the booster on its blue frame; without it, the bare icon
            source.FlyIcon);     // the booster itself ends as big as a coin (the frame, a bit bigger)
    }

    private void HandleCoinsChanged(int balance) => RefreshInteractable();

    // While Google's dialog is open nothing else can be bought
    private void RefreshInteractable()
    {
        ShopService shop = Shop;
        bool buying = shop.IsBuying;

        if (noAdsItem != null) noAdsItem.SetInteractable(!buying);
        foreach (ShopItemView view in _coinItems)
        {
            if (view != null) view.SetInteractable(!buying);
        }

        foreach ((ShopItemView view, BoosterOffer offer) in _offerItems)
        {
            if (view == null) continue;
            view.SetInteractable(!buying);
            view.SetAffordable(shop.CanAfford(offer));
        }
    }

    private Sprite PackIcon(int index)
    {
        if (coinPackIcons == null || coinPackIcons.Length == 0) return null;
        return coinPackIcons[Mathf.Clamp(index, 0, coinPackIcons.Length - 1)];
    }

    private Sprite BoosterIcon(BoosterType type)
    {
        int index = (int)type;
        return boosterIcons != null && index >= 0 && index < boosterIcons.Length ? boosterIcons[index] : null;
    }
}
