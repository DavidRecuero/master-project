using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Coin pill of the top HUD: shows the player's balance and keeps it in sync through GameEvents.OnCoinsChanged.
/// The whole pill is the button (the "+" is just its icon): a tap only announces the request
/// (GameEvents.OnCoinStoreRequested), the store decides what to do.
/// After a coin purchase the number can count up as the flying coins land (BeginCountUp, AddArrived,
/// EndCountUp): only the number shown waits, the balance is already saved. If the pill is hidden halfway, it
/// shows the real balance again.
/// </summary>
public class CoinsView : MonoBehaviour
{
    [SerializeField] private TMP_Text amountText;
    [Tooltip("Button on the whole coin pill. The \"+\" inside it is only a picture.")]
    [FormerlySerializedAs("plusButton")]
    [SerializeField] private Button storeButton;
    [Tooltip("Thousands separator: \".\" shows 1.250, \",\" shows 1,250, empty shows 1250")]
    [SerializeField] private string thousandsSeparator = ".";

    [Header("Flying coins")]
    [Tooltip("Coin icon of the pill: where bought items fly to, and the picture of the flying coins")]
    [SerializeField] private Image coinIcon;
    [Tooltip("Size of the coin's bump on each arrival (1 = none)")]
    [SerializeField] private float pulseScale = 1.3f;
    [SerializeField] private float pulseSeconds = 0.14f;

    private static readonly List<CoinsView> Enabled = new List<CoinsView>();

    // Injected dependencies
    private IUserDataProvider _userDataProvider;

    private int _balance;          // the real one (last OnCoinsChanged)
    private int _shown;            // the one on screen
    private int _countUps;         // flights still counting up into this pill
    private Coroutine _pulse;

    /// <summary>The pill on screen (the last one shown), where bought items fly to. Null if none.</summary>
    public static CoinsView Visible
    {
        get
        {
            for (int i = Enabled.Count - 1; i >= 0; i--)
            {
                CoinsView view = Enabled[i];
                if (view != null && view.enabled && view.gameObject.activeInHierarchy) return view;
            }
            return null;
        }
    }

    /// <summary>Where flying items land: the coin icon, or the whole pill without one.</summary>
    public RectTransform FlyTarget => coinIcon != null ? coinIcon.rectTransform : transform as RectTransform;

    /// <summary>Picture of the flying coins (the pill's coin). Null without a coin icon.</summary>
    public Sprite CoinSprite => coinIcon != null ? coinIcon.sprite : null;

    /// <summary>Real balance, as last announced.</summary>
    public int Balance => _balance;

    /// <summary>Balance on screen (lower than Balance while coins are still flying in).</summary>
    public int ShownBalance => _shown;

    public bool IsCountingUp => _countUps > 0;

    // What bumps: the coin, or the whole pill without one
    private Transform PulseTransform => coinIcon != null ? coinIcon.transform : transform;

    public void Initialize(IUserDataProvider userDataProvider)
    {
        _userDataProvider = userDataProvider;
        Refresh();
    }

    private void Awake()
    {
        // Assign default dependencies if not injected before
        _userDataProvider ??= UserDataManager.Instance;
    }

    private void OnEnable()
    {
        Enabled.Remove(this);
        Enabled.Add(this);
        GameEvents.OnCoinsChanged += Show;
        if (storeButton != null) storeButton.onClick.AddListener(OnStoreClicked);
    }

    private void OnDisable()
    {
        Enabled.Remove(this);
        GameEvents.OnCoinsChanged -= Show;
        if (storeButton != null) storeButton.onClick.RemoveListener(OnStoreClicked);

        // Hidden halfway through a flight: back to the truth, no bump left behind
        _countUps = 0;
        StopPulse();
        SetShown(_balance);
    }

    private static void OnStoreClicked() => GameEvents.TriggerCoinStoreRequested(ShopEntry.CoinsPill);

    private void Start()
    {
        Refresh();
    }

    private void Refresh()
    {
        Show(_userDataProvider != null ? _userDataProvider.Coins : 0);
    }

    private void Show(int balance)
    {
        _balance = balance;

        // While counting up, the number only moves with the arrivals. A spend in the meantime can't leave it
        // above the real balance.
        if (IsCountingUp) SetShown(Mathf.Min(_shown, balance));
        else SetShown(balance);
    }

    // ---------- Count-up after a purchase ----------

    /// <summary>
    /// Holds the number at "from" (the balance before the purchase) until the coins land. Calls nest: each one
    /// needs its EndCountUp.
    /// </summary>
    public void BeginCountUp(int from)
    {
        _countUps++;
        SetShown(Mathf.Clamp(from, 0, Mathf.Max(0, _balance)));
    }

    /// <summary>A flying coin landed carrying "amount": the number goes up (never past the real balance) and bumps.</summary>
    public void AddArrived(int amount)
    {
        if (!IsCountingUp) return;
        SetShown(Mathf.Min(_shown + Mathf.Max(0, amount), _balance));
        Pulse();
    }

    /// <summary>The last coin landed: the number shows the real balance.</summary>
    public void EndCountUp()
    {
        if (_countUps == 0) return;
        _countUps--;
        if (_countUps == 0) SetShown(_balance);
    }

    /// <summary>The coin bumps (something landed on it). Only while playing.</summary>
    public void Pulse()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || pulseScale <= 1f || pulseSeconds <= 0f) return;
        StopPulse();
        _pulse = StartCoroutine(PulseRoutine(PulseTransform));
    }

    private IEnumerator PulseRoutine(Transform target)
    {
        for (float t = 0f; t < pulseSeconds; t += Time.unscaledDeltaTime)
        {
            float s = Mathf.Lerp(pulseScale, 1f, t / pulseSeconds);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
        _pulse = null;
    }

    private void StopPulse()
    {
        if (_pulse != null) StopCoroutine(_pulse);
        _pulse = null;
        if (PulseTransform != null) PulseTransform.localScale = Vector3.one;
    }

    private void SetShown(int value)
    {
        _shown = value;
        if (amountText != null) amountText.text = Format(value, thousandsSeparator);
    }

    /// <summary>1250 -> "1.250" (with "."). Negative values are shown as 0.</summary>
    public static string Format(int amount, string separator)
    {
        string digits = Mathf.Max(0, amount).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (string.IsNullOrEmpty(separator)) return digits;

        var sb = new System.Text.StringBuilder(digits.Length + digits.Length / 3);
        for (int i = 0; i < digits.Length; i++)
        {
            if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(separator);
            sb.Append(digits[i]);
        }
        return sb.ToString();
    }

    // With "Enter Play Mode Options" (no domain reload) statics survive between Play sessions
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Enabled.Clear();
}
