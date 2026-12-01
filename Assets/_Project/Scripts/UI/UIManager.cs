using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;

public class UIManager : MonoBehaviour
{
    [Header("Result Popup")]
    public GameObject resultPanel;
    [Tooltip("LocalizeStringEvent of the title. Leave its String Reference empty: it is set when the level ends.")]
    public LocalizeStringEvent resultTitleLabel;
    [Tooltip("Optional line under the title (LocalizeStringEvent, String Reference empty)")]
    public LocalizeStringEvent resultSubtitleLabel;
    [Tooltip("Shown only when the level is lost (the full grey tray)")]
    public GameObject resultLoseArt;
    [Tooltip("Seconds between the end of the level and the popup, so the last match can finish its animation")]
    public float resultDelay = 0.6f;

    [Header("Buttons")]
    public Button playButton;
    [Tooltip("LocalizeStringEvent of the button text (String Reference empty)")]
    public LocalizeStringEvent playButtonLabel;

    [Header("Reward")]
    [Tooltip("Reward row of the result popup (coin + amount). Shown only on a win.")]
    public RewardView rewardView;

    [Header("Lives")]
    [Tooltip("NoLivesPopup prefab: Retry opens it instead of the level when the player has no lives left")]
    public NoLivesPopup noLivesPopupPrefab;

    [Header("Indicators")]
    [Tooltip("Every LevelPill that shows the current level (gameplay HUD, result popup)")]
    public LevelPillView[] levelPills;

    [Header("Texts (UI table)")]
    [Tooltip("result.win_title")]
    public LocalizedString winTitle = new LocalizedString();
    [Tooltip("result.win_subtitle")]
    public LocalizedString winSubtitle = new LocalizedString();
    [Tooltip("result.next_level")]
    public LocalizedString nextLevelButton = new LocalizedString();
    [Tooltip("result.lose_title")]
    public LocalizedString loseTitle = new LocalizedString();
    [Tooltip("result.lose_subtitle")]
    public LocalizedString loseSubtitle = new LocalizedString();
    [Tooltip("result.retry")]
    public LocalizedString retryButton = new LocalizedString();

    /// <summary>The result popup is on screen. True when the level was won (the Rate Us prompt listens to it).</summary>
    public event Action<bool> ResultShown;

    private Action _onPlayAgainAction;
    private UnityEngine.Events.UnityAction _resultButtonAction;
    private int _currentLevelIndex = 1;
    private Coroutine _resultRoutine;
    private ILivesService _lives;
    private IPopupService _popups;
    private IAdsService _ads;
    private int _reward;

    public void Initialize(int currentLevelIndex, Action onPlayAgainAction, ILivesService lives = null, IPopupService popups = null)
    {
        _currentLevelIndex = currentLevelIndex;
        _onPlayAgainAction = onPlayAgainAction;
        if (lives != null) _lives = lives;
        if (popups != null) _popups = popups;
        UpdateLevelIndicator();
    }

    /// <summary>Optional injection of the ads (tests). Without it, the shared AdsServices (nothing when ads are off).</summary>
    public void InitializeAds(IAdsService ads) => _ads = ads;

    private void OnEnable()
    {
        GameEvents.OnLevelCleared += ShowWinScreen;
        GameEvents.OnLevelFailed += ShowLoseScreen;
        GameEvents.OnLevelRewarded += OnLevelRewarded;
    }

    private void OnDisable()
    {
        GameEvents.OnLevelCleared -= ShowWinScreen;
        GameEvents.OnLevelFailed -= ShowLoseScreen;
        GameEvents.OnLevelRewarded -= OnLevelRewarded;
    }

    // Raised by the UserDataManager when the win is saved, before the popup shows up
    private void OnLevelRewarded(int coins) => _reward = coins;

    private void Start()
    {
        if (resultPanel != null) resultPanel.SetActive(false);

        // Get the current level from GameManager
        if (_onPlayAgainAction == null && GameManager.Instance != null)
        {
            _currentLevelIndex = GameManager.Instance.CurrentLevelIndex;
            _onPlayAgainAction = GameManager.Instance.PlayAgain;
        }

        UpdateLevelIndicator();
    }

    private void UpdateLevelIndicator()
    {
        if (levelPills == null) return;

        foreach (LevelPillView pill in levelPills)
        {
            if (pill != null) pill.SetLevel(_currentLevelIndex);
        }
    }

    private void ShowWinScreen() => ShowResult(true);
    private void ShowLoseScreen() => ShowResult(false);

    private void ShowResult(bool won)
    {
        if (_resultRoutine != null) StopCoroutine(_resultRoutine);
        _resultRoutine = null;

        if (resultDelay > 0f && isActiveAndEnabled) _resultRoutine = StartCoroutine(ShowResultAfterDelay(won));
        else ApplyResult(won);
    }

    // Real time, so it also works if the game is paused at the end of the level
    private IEnumerator ShowResultAfterDelay(bool won)
    {
        yield return new WaitForSecondsRealtime(resultDelay);
        _resultRoutine = null;
        ApplyResult(won);
    }

    private void ApplyResult(bool won)
    {
        if (resultLoseArt != null) resultLoseArt.SetActive(!won);
        if (rewardView != null)
        {
            if (won) rewardView.Show(_reward);
            else rewardView.Hide();
        }

        if (won) SetupResultScreen(winTitle, winSubtitle, nextLevelButton, NextLevel);
        else SetupResultScreen(loseTitle, loseSubtitle, retryButton, Retry);

        ResultShown?.Invoke(won);
    }

    /// <summary>
    /// Retry after losing: the level only starts again if there is a life. Without one, the "out of lives"
    /// popup opens on top of the result (closing it leaves the result as it was).
    /// "Next level" doesn't need the check: winning gives the life back.
    /// Looked up on click: the lives and the PopupService come from the Boot scene.
    /// </summary>
    public void Retry()
    {
        ILivesService lives = _lives ?? (UserDataManager.Instance != null ? UserDataManager.Instance.Lives : null);
        IPopupService popups = _popups ?? PopupService.Instance;

        // The interstitial only once the level is really going to start (not before the "out of lives" popup)
        new LivesGate(lives, popups, noLivesPopupPrefab).TryEnter(() => ContinueAfterAd(AdPlacements.LevelRetry));
    }

    /// <summary>"Next level" after a win.</summary>
    public void NextLevel() => ContinueAfterAd(AdPlacements.LevelWin);

    /// <summary>
    /// Leaving the result: an interstitial may show first (AdsService decides with InterstitialPolicy), then the
    /// level loads. With ads off, or no ad loaded, the level loads at once.
    /// </summary>
    private void ContinueAfterAd(string placement)
    {
        IAdsService ads = _ads ?? AdsServices.Current;
        ads.TryShowInterstitial(_currentLevelIndex, placement, () => _onPlayAgainAction?.Invoke());
    }

    /// <summary>
    /// Configures the final panel, points its texts to the right entries of the UI table
    /// (the LocalizeStringEvents translate them and follow language changes) and assigns the button action
    /// </summary>
    private void SetupResultScreen(LocalizedString title, LocalizedString subtitle, LocalizedString buttonLabel, UnityEngine.Events.UnityAction buttonAction)
    {
        if (resultPanel != null) resultPanel.SetActive(true);
        if (resultTitleLabel != null) resultTitleLabel.StringReference = title;
        if (resultSubtitleLabel != null) resultSubtitleLabel.StringReference = subtitle;
        if (playButtonLabel != null) playButtonLabel.StringReference = buttonLabel;

        if (playButton != null)
        {
            // Swaps only our own action, so the calls don't pile up. Not RemoveAllListeners: that also
            // removed the click sound (ButtonSound) and the vibration (UiHaptic) of the button.
            if (_resultButtonAction != null) playButton.onClick.RemoveListener(_resultButtonAction);
            _resultButtonAction = buttonAction;
            playButton.onClick.AddListener(_resultButtonAction);
        }
    }
}