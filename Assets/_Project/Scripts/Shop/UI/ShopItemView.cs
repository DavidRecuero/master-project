using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One product of the shop: an icon, what it gives and a buy button with the price. For a booster offer: icon on a
/// blue frame, "x10", coin price and the "-33%" badge. For a coin pack: the pack, the coins and the store price. Dumb view: ShopView fills it and decides what the button
/// does. Without enough coins the button looks grey but can still be tapped: it doesn't buy, it plays the error
/// sound, vibrates and wiggles, so the player knows why. The press itself (pressed sprite + content sinking) is
/// the Button's sprite swap and PressSink, like every other button of the game, plus a light vibration.
/// </summary>
public class ShopItemView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [Tooltip("Blue frame behind the icon, only for boosters")]
    [SerializeField] private GameObject iconFrame;
    [Tooltip("Icon size on the blue frame (boosters) and without it (coin packs)")]
    [SerializeField] private Vector2 framedIconSize = new Vector2(96f, 96f);
    [SerializeField] private Vector2 bareIconSize = new Vector2(150f, 150f);
    [Tooltip("\"x10\" for boosters")]
    [SerializeField] private TextMeshProUGUI amountLabel;
    [SerializeField] private Button buyButton;
    [Tooltip("Text inside the buy button: the price")]
    [SerializeField] private TextMeshProUGUI priceLabel;
    [Tooltip("Coin next to the price, only when it is paid with coins")]
    [SerializeField] private GameObject priceCoin;
    [Tooltip("\"-33%\" badge of the booster offers")]
    [SerializeField] private GameObject badge;
    [SerializeField] private TextMeshProUGUI badgeLabel;

    [Header("Affordable / not affordable")]
    [SerializeField] private Sprite affordableSprite;
    [SerializeField] private Sprite affordablePressedSprite;
    [SerializeField] private Sprite unaffordableSprite;
    [SerializeField] private Sprite unaffordablePressedSprite;
    [Tooltip("Degrees of the wiggle when it can't be bought")]
    [SerializeField] private float wiggleAngle = 8f;
    [SerializeField] private float wiggleSeconds = 0.35f;

    private Action _onBuy;
    private Action _onDenied;
    private bool _affordable = true;
    private Coroutine _wiggle;

    private void Awake()
    {
        if (buyButton != null) buyButton.onClick.AddListener(OnBuyClicked);
    }

    private void OnDestroy()
    {
        if (buyButton != null) buyButton.onClick.RemoveListener(OnBuyClicked);
    }

    private void OnDisable()
    {
        _wiggle = null;
        if (buyButton != null) buyButton.transform.localRotation = Quaternion.identity;
    }

    /// <summary>A booster offer paid with coins. onDenied: tapped without enough coins (optional).</summary>
    public void ShowOffer(BoosterOffer offer, int savingPercent, Sprite sprite, Action onBuy, Action onDenied = null)
    {
        _onDenied = onDenied;
        Fill(sprite, true, $"x{offer.Units}", offer.Price.ToString("N0"), true, savingPercent, onBuy);
    }

    /// <summary>A real-money coin pack: the coins it gives and the store's price.</summary>
    public void ShowCoins(int coins, string price, Sprite sprite, Action onBuy)
    {
        _onDenied = null;
        Fill(sprite, false, coins.ToString("N0"), price, false, 0, onBuy);
        SetAffordable(true);
    }

    /// <summary>The "Remove ads" row: its icon and texts are in the row itself, only the price changes.</summary>
    public void ShowNoAds(string price, Action onBuy)
    {
        _onBuy = onBuy;
        _onDenied = null;
        if (priceLabel != null) priceLabel.text = price ?? "";
        if (priceCoin != null) priceCoin.SetActive(false);
        SetAffordable(true);
    }

    /// <summary>Off while a Google Play purchase is open, so nothing else can be bought meanwhile.</summary>
    public void SetInteractable(bool interactable)
    {
        if (buyButton != null) buyButton.interactable = interactable;
    }

    /// <summary>Grey button when the player can't pay it. It stays tappable (error feedback).</summary>
    public void SetAffordable(bool affordable)
    {
        _affordable = affordable;
        if (buyButton == null) return;

        Sprite normal = affordable ? affordableSprite : unaffordableSprite;
        Sprite pressed = affordable ? affordablePressedSprite : unaffordablePressedSprite;
        if (normal != null && buyButton.image != null) buyButton.image.sprite = normal;
        if (pressed != null)
        {
            SpriteState states = buyButton.spriteState;
            states.pressedSprite = pressed;
            buyButton.spriteState = states;
        }
    }

    public bool Affordable => _affordable;

    /// <summary>
    /// The icon on its blue frame (their common parent), to fly as one piece after buying a booster offer.
    /// Null for coin packs (no frame) or if the icon and the frame are not siblings.
    /// </summary>
    public RectTransform FlyVisual =>
        iconFrame != null && iconFrame.activeSelf && icon != null && icon.transform.parent != null
        && icon.transform.parent == iconFrame.transform.parent && icon.transform.parent != transform
            ? (RectTransform)icon.transform.parent
            : null;

    /// <summary>The icon alone (inside FlyVisual): what is made as big as a coin when it flies.</summary>
    public RectTransform FlyIcon => icon != null ? icon.rectTransform : null;

    /// <summary>The buy button: where the bought items fly out of.</summary>
    public RectTransform BuyButtonRect => buyButton != null ? (RectTransform)buyButton.transform : (RectTransform)transform;

    private void Fill(Sprite sprite, bool framed, string amount, string price, bool paidWithCoins, int savingPercent,
                      Action onBuy)
    {
        _onBuy = onBuy;

        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.rectTransform.sizeDelta = framed ? framedIconSize : bareIconSize;
        }

        if (iconFrame != null) iconFrame.SetActive(framed);

        if (amountLabel != null)
        {
            amountLabel.gameObject.SetActive(amount != null);
            amountLabel.text = amount ?? "";
        }

        if (priceLabel != null) priceLabel.text = price ?? "";
        if (priceCoin != null) priceCoin.SetActive(paidWithCoins);

        if (badge != null) badge.SetActive(savingPercent > 0);
        if (badgeLabel != null) badgeLabel.text = savingPercent > 0 ? $"-{savingPercent}%" : "";
    }

    private void OnBuyClicked()
    {
        if (_affordable)
        {
            Feedback(SfxId.ButtonClick, HapticType.LightImpact);
            _onBuy?.Invoke();
            return;
        }

        Feedback(SfxId.BoosterDenied, HapticType.Warning);
        if (isActiveAndEnabled && buyButton != null)
        {
            if (_wiggle != null) StopCoroutine(_wiggle);
            _wiggle = StartCoroutine(Wiggle(buyButton.transform));
        }
        _onDenied?.Invoke();
    }

    private static void Feedback(SfxId sound, HapticType haptic)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(sound);
        if (HapticsManager.Instance != null) HapticsManager.Instance.Play(haptic);
    }

    // Shakes its head "no": rotation only, so it never fights the layout
    private IEnumerator Wiggle(Transform target)
    {
        for (float t = 0f; t < wiggleSeconds; t += Time.unscaledDeltaTime)
        {
            float fade = 1f - t / wiggleSeconds;
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 50f) * wiggleAngle * fade);
            yield return null;
        }
        target.localRotation = Quaternion.identity;
        _wiggle = null;
    }
}
