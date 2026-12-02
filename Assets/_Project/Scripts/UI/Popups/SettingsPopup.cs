using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

/// <summary>
/// Settings popup: music, SFX and vibration on/off, the language selector, the button that opens the credits
/// on top, the Privacy button (opens the privacy preferences on top: analytics switch and the privacy policy,
/// which Google Play requires to be reachable from inside the game), the button that opens the "delete account" confirmation (Google Play
/// requires it for apps that create accounts), and a footer with the game version and the player ID (for
/// support and bug reports).
/// The same component drives the gameplay Settings (GameplaySettingsPopup prefab): there it only has the audio
/// toggles (vibration included), the language selector and the "Abandon level" button, which opens the confirmation on top. Every
/// section is optional: a prefab without that button simply doesn't show it.
/// It only talks to IAudioService and IHapticsService, which already save their choices on the device.
/// The vibration row hides on devices without a vibrator.
/// The language selector is its own component (LanguageDropdown) inside the popup.
/// Every fixed label of the prefab uses a LocalizeStringEvent; only the footer is filled from here.
/// </summary>
public class SettingsPopup : PopupView
{
    public const string VersionVariable = "version";
    public const string IdVariable = "id";

    [Header("Audio")]
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Toggle sfxToggle;

    [Header("Haptics")]
    [SerializeField] private Toggle vibrationToggle;
    [Tooltip("Whole vibration row, hidden on devices without a vibrator. Empty = the toggle's parent")]
    [SerializeField] private GameObject vibrationRow;

    [Header("Credits")]
    [SerializeField] private Button creditsButton;
    [Tooltip("CreditsPopup prefab, opened on top of this one")]
    [SerializeField] private CreditsPopup creditsPopupPrefab;

    [Header("Privacy")]
    [Tooltip("Opens the privacy preferences on top. Without a PrivacySettingsPopup prefab it opens the privacy policy in the browser instead.")]
    [SerializeField] private Button privacyButton;
    [Tooltip("PrivacySettingsPopup prefab, opened on top of this one")]
    [SerializeField] private PrivacySettingsPopup privacySettingsPopupPrefab;

    [Header("Account")]
    [SerializeField] private Button deleteAccountButton;
    [Tooltip("DeleteAccountPopup prefab, opened on top of this one")]
    [SerializeField] private DeleteAccountPopup deleteAccountPopupPrefab;

    [Header("Level (gameplay only)")]
    [Tooltip("Abandon level button. Only in the gameplay Settings")]
    [SerializeField] private Button abandonButton;
    [Tooltip("AbandonLevelPopup prefab, opened on top of this one")]
    [SerializeField] private AbandonLevelPopup abandonLevelPopupPrefab;

    [Header("Info")]
    [Tooltip("LocalizeStringEvent of the small text at the bottom. Leave its String Reference empty: the popup sets it.")]
    [SerializeField] private LocalizeStringEvent infoLabel;
    [Tooltip("UI/settings.info, Smart String with {version} and {id}")]
    [SerializeField] private LocalizedString infoText = new LocalizedString();

    [Tooltip("On in the main menu Settings page (SettingsPage prefab), which is not opened by the PopupService: " +
             "it refreshes every time it is shown and opens its sub-popups with the shared PopupService.")]
    [SerializeField] private bool asPage;

    private IAudioService _audio;
    private IHapticsService _haptics;
    private IUserDataProvider _userData;
    private string _version;
    private ILocalizationService _localization;
    private IUrlOpener _urlOpener;

    /// <summary>
    /// Optional injection (tests). Without it, the AudioManager, the UserDataManager, Application.version,
    /// the shared UnityLocalizationService, the device browser and the HapticsManager are used.
    /// </summary>
    public void Initialize(IAudioService audio, IUserDataProvider userData = null, string version = null,
        ILocalizationService localization = null, IUrlOpener urlOpener = null, IHapticsService haptics = null)
    {
        _audio = audio;
        if (haptics != null) _haptics = haptics;
        if (userData != null) _userData = userData;
        if (version != null) _version = version;
        if (localization != null) _localization = localization;
        if (urlOpener != null) _urlOpener = urlOpener;
        Refresh();
    }

    private void Awake()
    {
        if (musicToggle != null) musicToggle.onValueChanged.AddListener(OnMusicToggled);
        if (sfxToggle != null) sfxToggle.onValueChanged.AddListener(OnSfxToggled);
        if (vibrationToggle != null) vibrationToggle.onValueChanged.AddListener(OnVibrationToggled);
        if (creditsButton != null) creditsButton.onClick.AddListener(OnCreditsClicked);
        if (privacyButton != null) privacyButton.onClick.AddListener(OnPrivacyClicked);
        if (deleteAccountButton != null) deleteAccountButton.onClick.AddListener(OnDeleteAccountClicked);
        if (abandonButton != null) abandonButton.onClick.AddListener(OnAbandonClicked);
    }

    private void OnDestroy()
    {
        if (musicToggle != null) musicToggle.onValueChanged.RemoveListener(OnMusicToggled);
        if (sfxToggle != null) sfxToggle.onValueChanged.RemoveListener(OnSfxToggled);
        if (vibrationToggle != null) vibrationToggle.onValueChanged.RemoveListener(OnVibrationToggled);
        if (creditsButton != null) creditsButton.onClick.RemoveListener(OnCreditsClicked);
        if (privacyButton != null) privacyButton.onClick.RemoveListener(OnPrivacyClicked);
        if (deleteAccountButton != null) deleteAccountButton.onClick.RemoveListener(OnDeleteAccountClicked);
        if (abandonButton != null) abandonButton.onClick.RemoveListener(OnAbandonClicked);
    }

    // As a page nobody calls NotifyOpened
    private void OnEnable()
    {
        if (asPage) OnOpened();
    }

    // A page is part of the menu: nothing closes it
    public override bool CanClose => !asPage;

    /// <summary>The popup's own service, or the shared one when it is a page.</summary>
    private IPopupService Popups => Service ?? (asPage ? PopupService.Instance : null);

    protected override void OnOpened()
    {
        _audio ??= AudioManager.Instance;
        _haptics ??= HapticsManager.Instance;
        _userData ??= UserDataManager.Instance;
        _localization ??= UnityLocalizationService.Instance;
        if (_audio == null) Debug.LogWarning("[SettingsPopup] No AudioManager found. Start from Boot scene.");

        Refresh();
    }

    /// <summary>Puts the toggles on the saved state without firing their events (that would save it again), and fills the footer.</summary>
    private void Refresh()
    {
        if (_audio != null)
        {
            if (musicToggle != null) musicToggle.SetIsOnWithoutNotify(_audio.MusicEnabled);
            if (sfxToggle != null) sfxToggle.SetIsOnWithoutNotify(_audio.SfxEnabled);
        }

        RefreshVibration();

        // The gameplay Settings has no footer
        if (infoLabel == null) return;

        // The full ID is shown (not cut) so the player can send it with a bug report.
        // Variables first, then the string: it is never formatted without them.
        infoText.SetVariable(VersionVariable, SafeValue(_version ?? Application.version));
        infoText.SetVariable(IdVariable, SafeValue(_userData?.UserId));

        if (!ReferenceEquals(infoLabel.StringReference, infoText))
            infoLabel.StringReference = infoText;
    }

    /// <summary>Shows the saved vibration choice, or hides the row where the device can't vibrate.</summary>
    private void RefreshVibration()
    {
        if (vibrationToggle == null) return;

        GameObject row = vibrationRow != null ? vibrationRow : vibrationToggle.transform.parent?.gameObject;
        bool supported = _haptics != null && _haptics.IsSupported;
        if (row != null && row != gameObject) row.SetActive(supported);

        if (_haptics != null) vibrationToggle.SetIsOnWithoutNotify(_haptics.Enabled);
    }

    /// <summary>A missing value shows as a dash, never as an empty gap.</summary>
    public static string SafeValue(string value) => string.IsNullOrEmpty(value) ? "-" : value;

    public void OnMusicToggled(bool isOn)
    {
        if (_audio != null) _audio.MusicEnabled = isOn;
    }

    public void OnSfxToggled(bool isOn)
    {
        if (_audio == null) return;
        _audio.SfxEnabled = isOn;

        // Turning the sounds back on gives a click, so the player hears they are on
        if (isOn) _audio.PlaySfx(SfxId.ButtonClick);
    }

    public void OnVibrationToggled(bool isOn)
    {
        if (_haptics == null) return;
        _haptics.Enabled = isOn;

        // Turning vibration back on gives a pulse, so the player feels it is on
        if (isOn) _haptics.Play(HapticType.MediumImpact);
    }

    public void OnCreditsClicked()
    {
        if (creditsPopupPrefab == null)
        {
            Debug.LogWarning("[SettingsPopup] No CreditsPopup prefab assigned.");
            return;
        }

        Popups?.Open(creditsPopupPrefab);
    }

    /// <summary>
    /// Opens the privacy preferences on top (analytics switch and policy link). Without that prefab, opens the
    /// privacy policy in the browser, at the section of the language on screen, as before.
    /// </summary>
    public void OnPrivacyClicked()
    {
        if (privacySettingsPopupPrefab != null)
        {
            Popups?.Open(privacySettingsPopupPrefab);
            return;
        }

        _urlOpener ??= new UnityUrlOpener();
        _urlOpener.Open(LegalLinks.PrivacyPolicyUrl(_localization?.CurrentLanguage));
    }

    /// <summary>Opens the confirmation on top. Nothing is deleted until the player confirms there.</summary>
    public void OnDeleteAccountClicked()
    {
        if (deleteAccountPopupPrefab == null)
        {
            Debug.LogWarning("[SettingsPopup] No DeleteAccountPopup prefab assigned.");
            return;
        }

        Popups?.Open(deleteAccountPopupPrefab);
    }

    /// <summary>Opens the "abandon level?" confirmation on top. Nothing happens until the player confirms there.</summary>
    public void OnAbandonClicked()
    {
        if (abandonLevelPopupPrefab == null)
        {
            Debug.LogWarning("[SettingsPopup] No AbandonLevelPopup prefab assigned.");
            return;
        }

        Popups?.Open(abandonLevelPopupPrefab);
    }
}
