using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public class MainMenuControllerTests
{
    private GameObject _gameObject;
    private MainMenuController _controller;
    private FakeUserDataProvider _userDataProvider;
    private FakeSceneLoader _sceneLoader;
    private TextMeshProUGUI _coinsText;
    private LevelPathView _levelPath;

    [SetUp]
    public void SetUp()
    {
        PlayerSession.Reset();

        _gameObject = new GameObject("MainMenuController");
        _controller = _gameObject.AddComponent<MainMenuController>();

        _userDataProvider = new FakeUserDataProvider();
        _sceneLoader = new FakeSceneLoader();

        // CoinsPill and LevelPath prefabs, reduced to their views and labels
        var coinsGo = new GameObject("CoinsPill");
        var pathGo = new GameObject("LevelPath", typeof(RectTransform));
        coinsGo.transform.SetParent(_gameObject.transform);
        pathGo.transform.SetParent(_gameObject.transform);

        _coinsText = new GameObject("Amount").AddComponent<TextMeshProUGUI>();
        _coinsText.transform.SetParent(coinsGo.transform);
        var coinsView = coinsGo.AddComponent<CoinsView>();
        typeof(CoinsView).GetField("amountText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(coinsView, _coinsText);

        _levelPath = pathGo.AddComponent<LevelPathView>();
        _controller.SetDifficultyLookup(level => LevelDifficulty.Normal);

        SetField("coinsView", coinsView);
        SetField("levelPath", _levelPath);
    }

    [TearDown]
    public void TearDown()
    {
        PlayerSession.Reset();

        Object.DestroyImmediate(_gameObject);
    }

    [Test]
    public void Initialize_UpdatesCoinsAndLevelPath_Correctly()
    {
        _userDataProvider.Coins = 1250;
        _userDataProvider.CurrentLevel = 4;

        _controller.Initialize(_userDataProvider, _sceneLoader);

        Assert.AreEqual("1.250", _coinsText.text);
        Assert.AreEqual(4, _levelPath.CurrentLevel);
    }

    [TestCase("Ana", 14, "Ana")]
    [TestCase("PipeMasterSupreme2000", 14, "PipeMasterS...")]
    [TestCase("", 14, "")]
    public void Truncate_CutsLongNamesWithAnEllipsis(string name, int max, string expected)
    {
        Assert.AreEqual(expected, MainMenuController.Truncate(name, max));
    }

    [Test]
    public void OnPlayButtonClicked_CallsLoadSceneWithCorrectIndex()
    {
        _controller.Initialize(_userDataProvider, _sceneLoader);

        _controller.OnPlayButtonClicked();

        Assert.AreEqual(2, _sceneLoader.LoadedSceneIndex);
    }

    [Test]
    public void OnPlayButtonClicked_WithoutLives_OpensTheOutOfLivesPopupInstead()
    {
        var lives = new FakeLivesService { Lives = 0 };
        var popups = new FakePopupService();
        NoLivesPopup prefab = PopupTestUtils.MakePrefab<NoLivesPopup>("NoLivesPopup");
        SetField("noLivesPopupPrefab", prefab);
        _controller.Initialize(_userDataProvider, _sceneLoader, popups, lives);

        _controller.OnPlayButtonClicked();

        Assert.AreEqual(-1, _sceneLoader.LoadedSceneIndex, "The level doesn't load");
        Assert.AreSame(prefab, popups.Top);
        Object.DestroyImmediate(prefab.gameObject);
    }

    [Test]
    public void OnPlayButtonClicked_WithALife_LoadsTheLevel()
    {
        var lives = new FakeLivesService { Lives = 1 };
        _controller.Initialize(_userDataProvider, _sceneLoader, new FakePopupService(), lives);

        _controller.OnPlayButtonClicked();

        Assert.AreEqual(2, _sceneLoader.LoadedSceneIndex);
    }

    private void SetField(string name, object value)
    {
        typeof(MainMenuController)
            .GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(_controller, value);
    }

    [TestCase("1234567890", "12345678")]
    [TestCase("short", "short")]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void ShortGuestId_KeepsTheFirstEightCharacters(string userId, string expected)
    {
        Assert.AreEqual(expected, MainMenuController.ShortGuestId(userId));
    }

    private (TextMeshProUGUI text, LocalizeStringEvent label) AddPlayerLabel()
    {
        var go = new GameObject("PlayerIdText");
        go.transform.SetParent(_gameObject.transform);
        var text = go.AddComponent<TextMeshProUGUI>();
        var label = go.AddComponent<LocalizeStringEvent>();
        SetField("playerIdText", text);
        SetField("playerLabel", label);
        return (text, label);
    }

    private LocalizedString GetLocalized(string name)
    {
        return (LocalizedString)typeof(MainMenuController)
            .GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.GetValue(_controller);
    }

    [Test]
    public void Initialize_ShowsDisplayName_WhenSignedIn()
    {
        var (text, label) = AddPlayerLabel();
        PlayerSession.Set("Ana", "");
        _userDataProvider.UserId = "a_8473080197345671757";

        _controller.Initialize(_userDataProvider, _sceneLoader);

        Assert.AreEqual("Ana", text.text);
        Assert.IsFalse(label.enabled, "A Play Games name is never translated");
    }

    [Test]
    public void Initialize_ShowsGuestLabelWithId_WhenThereIsNoDisplayName()
    {
        var (_, label) = AddPlayerLabel();
        _userDataProvider.UserId = "abcdefghijk";

        _controller.Initialize(_userDataProvider, _sceneLoader);

        LocalizedString guestWithId = GetLocalized("guestWithIdLabel");
        Assert.IsTrue(label.enabled);
        Assert.AreSame(guestWithId, label.StringReference);
        Assert.AreEqual("abcdefgh", guestWithId.GetVariableValue("id"));
    }

    [Test]
    public void Initialize_ShowsPlainGuestLabel_WhenThereIsNoId()
    {
        var (_, label) = AddPlayerLabel();
        _userDataProvider.UserId = "";

        _controller.Initialize(_userDataProvider, _sceneLoader);

        Assert.AreSame(GetLocalized("guestLabel"), label.StringReference);
    }

    [Test]
    public void Initialize_ShowsCachedAvatar_WhenAvailable()
    {
        var go = new GameObject("Avatar");
        go.transform.SetParent(_gameObject.transform);
        var image = go.AddComponent<RawImage>();
        go.SetActive(false);
        SetField("avatarImage", image);
        var texture = new Texture2D(2, 2);
        PlayerSession.Avatar = texture;

        _controller.Initialize(_userDataProvider, _sceneLoader);

        Assert.IsTrue(go.activeSelf);
        Assert.AreSame(texture, image.texture);
        Object.DestroyImmediate(texture);
    }

    [Test]
    public void Initialize_HidesAvatar_WhenThereIsNothingToShow()
    {
        var go = new GameObject("Avatar");
        go.transform.SetParent(_gameObject.transform);
        var image = go.AddComponent<RawImage>();
        SetField("avatarImage", image);

        _controller.Initialize(_userDataProvider, _sceneLoader);

        Assert.IsFalse(go.activeSelf);
    }
}