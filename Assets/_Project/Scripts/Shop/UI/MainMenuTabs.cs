using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pages of the main menu, switched from the bottom bar: Shop, Home (Play, level...) and Settings.
/// The selected tab: yellow edge on its button, yellow label and a yellow bar under the label.
/// </summary>
public class MainMenuTabs : MonoBehaviour
{
    public enum Page { Home, Shop, Settings }

    /// <summary>The tabs of the open main menu (null in other scenes). ShopRouter uses it.</summary>
    public static MainMenuTabs Current { get; private set; }

    [Header("Pages")]
    [SerializeField] private GameObject homePage;
    [SerializeField] private GameObject shopPage;
    [SerializeField] private ShopView shopView;
    [Tooltip("SettingsPage prefab instance (same settings as the popup, laid out as a page)")]
    [SerializeField] private GameObject settingsPage;

    [Header("Tabs")]
    [SerializeField] private Button homeButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button settingsButton;
    [Tooltip("Button of the selected tab: same button with the edge and shadow in yellow")]
    [SerializeField] private Sprite selectedSprite;
    [SerializeField] private Sprite selectedPressedSprite;
    [Tooltip("Label of the selected tab (palette yellow, the coins' one)")]
    [SerializeField] private Color selectedLabelColor = new Color32(0xFF, 0xD2, 0x3F, 0xFF);

    public Page Shown { get; private set; }

    // How each tab looks in the scene, put back when it is not selected
    private struct TabLook
    {
        public Sprite Sprite;
        public SpriteState States;
        public TMP_Text Label;
        public Color LabelColor;
        public GameObject Indicator;
    }

    private readonly Dictionary<Button, TabLook> _normal = new Dictionary<Button, TabLook>();

    private void Awake()
    {
        Current = this;
        Remember(homeButton);
        Remember(shopButton);
        Remember(settingsButton);
        if (homeButton != null) homeButton.onClick.AddListener(ShowHome);
        if (shopButton != null) shopButton.onClick.AddListener(OnShopClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
        ShowHome();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (homeButton != null) homeButton.onClick.RemoveListener(ShowHome);
        if (shopButton != null) shopButton.onClick.RemoveListener(OnShopClicked);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(ShowSettings);
    }

    public void ShowHome() => Select(Page.Home);

    public void ShowSettings() => Select(Page.Settings);

    public void ShowShop(bool focusBoosters = false)
    {
        Select(Page.Shop);
        if (focusBoosters && shopView != null) shopView.FocusBoosters();
    }

    // Only a real change of page counts as opening the shop (tapping the tab already shown does nothing new)
    private void OnShopClicked()
    {
        bool wasShown = Shown == Page.Shop;
        ShowShop();
        if (!wasShown) GameEvents.TriggerShopOpened(ShopEntry.Tab);
    }

    private void Select(Page page)
    {
        Shown = page;
        if (homePage != null) homePage.SetActive(page == Page.Home);
        if (shopPage != null) shopPage.SetActive(page == Page.Shop);
        if (settingsPage != null) settingsPage.SetActive(page == Page.Settings);
        SetSelected(homeButton, page == Page.Home);
        SetSelected(shopButton, page == Page.Shop);
        SetSelected(settingsButton, page == Page.Settings);
    }

    // The tab object holds the button, its label and the yellow bar under the label ("Indicator")
    private void Remember(Button button)
    {
        if (button == null || _normal.ContainsKey(button)) return;
        Transform tab = button.transform.parent != null ? button.transform.parent : button.transform;

        TMP_Text label = null;
        foreach (TMP_Text text in tab.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!text.transform.IsChildOf(button.transform)) label = text;
        }
        Transform indicator = FindChild(tab, "Indicator");

        _normal[button] = new TabLook
        {
            Sprite = button.image != null ? button.image.sprite : null,
            States = button.spriteState,
            Label = label,
            LabelColor = label != null ? label.color : Color.white,
            Indicator = indicator != null ? indicator.gameObject : null,
        };
    }

    // Selected: yellow edge on the button, yellow label and the bar under it. The rest: as they are in the scene
    private void SetSelected(Button button, bool selected)
    {
        if (button == null || !_normal.TryGetValue(button, out TabLook normal)) return;

        if (button.image != null) button.image.sprite = selected && selectedSprite != null ? selectedSprite : normal.Sprite;
        SpriteState states = normal.States;
        if (selected && selectedPressedSprite != null) states.pressedSprite = selectedPressedSprite;
        button.spriteState = states;

        if (normal.Label != null) normal.Label.color = selected ? selectedLabelColor : normal.LabelColor;
        if (normal.Indicator != null) normal.Indicator.SetActive(selected);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name) return child;
        }
        return null;
    }
}
