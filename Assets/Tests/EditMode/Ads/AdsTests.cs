using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ads SDK stand-in: records the calls and closes the interstitial when the test says so.</summary>
public class FakeAdsBackend : IAdsBackend
{
    public bool InitResult = true;
    public bool AnswerInitLater;
    public bool Ready = true;
    public bool PrivacyAvailable;
    public float BannerHeight = 150f;
    public int Inits, BannerShows, BannerHides, Loads, Shows, PrivacyShows;
    public string LastPlacement;
    public bool BannerOnScreen;

    private Action<bool> _pendingInit;
    private Action<bool> _pendingClose;

    public void Initialize(Action<bool> onDone)
    {
        Inits++;
        if (AnswerInitLater) _pendingInit = onDone;
        else onDone?.Invoke(InitResult);
    }

    public void FinishInit() { _pendingInit?.Invoke(InitResult); _pendingInit = null; }

    public bool PrivacyOptionsAvailable => PrivacyAvailable;
    public void ShowPrivacyOptions(Action onDone) { PrivacyShows++; onDone?.Invoke(); }

    public void ShowBanner() { BannerShows++; BannerOnScreen = true; }
    public void HideBanner() { BannerHides++; BannerOnScreen = false; }
    public float BannerHeightPixels => BannerHeight;

    public void LoadInterstitial() => Loads++;
    public bool IsInterstitialReady => Ready;

    public void ShowInterstitial(string placement, Action<bool> onClosed)
    {
        Shows++;
        LastPlacement = placement;
        _pendingClose = onClosed;
    }

    public bool AdOnScreen => _pendingClose != null;

    public event Action<AdKind, AdActivity> Activity;

    /// <summary>The SDK reports something on its own (banner impression, no fill, a tap).</summary>
    public void Raise(AdKind kind, AdActivity activity) => Activity?.Invoke(kind, activity);

    public void CloseAd(bool shown = true)
    {
        Action<bool> close = _pendingClose;
        _pendingClose = null;
        close?.Invoke(shown);
    }
}

/// <summary>When an interstitial may show: first level, level ends between ads, cooldown, review card.</summary>
public class InterstitialPolicyTests
{
    private static readonly AdsRules On = new AdsRules(true, true, true, 5, 90, 2);

    [Test]
    public void AllConditionsMet_Shows() =>
        Assert.IsTrue(InterstitialPolicy.ShouldShow(On, 5, 2, 90, false));

    [Test]
    public void BeforeTheFirstLevel_DoesNotShow() =>
        Assert.IsFalse(InterstitialPolicy.ShouldShow(On, 4, 10, 1000, false));

    [Test]
    public void NotEnoughLevelEnds_DoesNotShow() =>
        Assert.IsFalse(InterstitialPolicy.ShouldShow(On, 10, 1, 1000, false));

    [Test]
    public void InsideTheCooldown_DoesNotShow() =>
        Assert.IsFalse(InterstitialPolicy.ShouldShow(On, 10, 5, 89.9, false));

    [Test]
    public void RightAfterTheReviewCard_DoesNotShow() =>
        Assert.IsFalse(InterstitialPolicy.ShouldShow(On, 10, 5, 1000, true));

    [Test]
    public void AdsOff_OrInterstitialOff_DoesNotShow()
    {
        Assert.IsFalse(InterstitialPolicy.ShouldShow(new AdsRules(false, true, true, 1, 0, 1), 10, 5, 1000, false));
        Assert.IsFalse(InterstitialPolicy.ShouldShow(new AdsRules(true, true, false, 1, 0, 1), 10, 5, 1000, false));
    }

    [Test]
    public void Rules_ClampNonsense()
    {
        var rules = new AdsRules(true, true, true, 0, -5, 0);
        Assert.AreEqual(1, rules.InterstitialFirstLevel);
        Assert.AreEqual(0, rules.InterstitialCooldownSeconds);
        Assert.AreEqual(1, rules.InterstitialLevelsBetween);
    }

    [Test]
    public void DefaultRules_AreOff() => Assert.IsFalse(AdsRules.Default.Enabled, "A build never shows ads unless Remote Config says so");
}

/// <summary>AdsService: SDK start, banner per scene and space, interstitial flow.</summary>
public class AdsServiceTests
{
    private FakeAdsBackend _backend;
    private FakeClock _clock;
    private AdsService _service;

    private AdsService Make(AdsRules rules)
    {
        _service?.Dispose();
        _service = new AdsService(rules, _backend, _clock);
        return _service;
    }

    [SetUp]
    public void SetUp()
    {
        _backend = new FakeAdsBackend();
        _clock = new FakeClock();
        Make(new AdsRules(true, true, true, 1, 0, 1));
    }

    [TearDown]
    public void TearDown() => _service?.Dispose();

    [Test]
    public void AdsOff_NeverStartsTheSdk_ButFinishes()
    {
        Make(AdsRules.Default);
        bool done = false;

        _service.Initialize(() => done = true);

        Assert.IsTrue(done);
        Assert.AreEqual(0, _backend.Inits);
        Assert.IsFalse(_service.IsInitialized);
    }

    [Test]
    public void Initialize_StartsTheSdk_AndPreloadsAnInterstitial()
    {
        bool done = false;
        _service.Initialize(() => done = true);

        Assert.IsTrue(done);
        Assert.IsTrue(_service.IsInitialized);
        Assert.AreEqual(1, _backend.Loads);
    }

    [Test]
    public void SdkFails_NoAdsAndNoSpace()
    {
        _backend.InitResult = false;
        _service.Initialize(null);
        _service.SetGameplayScene(true);

        Assert.IsFalse(_service.IsInitialized);
        Assert.AreEqual(0f, _service.BannerReservedPixels);
        Assert.AreEqual(0, _backend.BannerShows);
    }

    [Test]
    public void Banner_OnlyInGameplay()
    {
        _service.Initialize(null);

        _service.SetGameplayScene(true);
        Assert.IsTrue(_backend.BannerOnScreen);
        Assert.AreEqual(150f, _service.BannerReservedPixels);

        _service.SetGameplayScene(false);
        Assert.IsFalse(_backend.BannerOnScreen);
        Assert.AreEqual(0f, _service.BannerReservedPixels, "The menu keeps its whole screen");
    }

    [Test]
    public void Banner_GameplayBeforeTheSdkIsReady_ShowsWhenReady()
    {
        _backend.AnswerInitLater = true;
        _service.Initialize(null);
        _service.SetGameplayScene(true);
        Assert.AreEqual(0, _backend.BannerShows);

        _backend.FinishInit();

        Assert.IsTrue(_backend.BannerOnScreen);
    }

    [Test]
    public void Banner_TurnedOffRemotely_InterstitialStillWorks()
    {
        Make(new AdsRules(true, false, true, 1, 0, 1));
        _service.Initialize(null);
        _service.SetGameplayScene(true);

        Assert.AreEqual(0, _backend.BannerShows);
        Assert.AreEqual(0f, _service.BannerReservedPixels);

        bool done = false;
        _service.TryShowInterstitial(3, AdPlacements.LevelWin, () => done = true);
        Assert.AreEqual(1, _backend.Shows);
        _backend.CloseAd();
        Assert.IsTrue(done);
    }

    [Test]
    public void Interstitial_ContinuesOnlyAfterTheAdCloses()
    {
        _service.Initialize(null);
        bool done = false;

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, () => done = true);

        Assert.IsFalse(done, "The level must not load under the ad");
        Assert.AreEqual(AdPlacements.LevelWin, _backend.LastPlacement);
        _backend.CloseAd();
        Assert.IsTrue(done);
    }

    [Test]
    public void Interstitial_DoubleTapWhileShowing_IsIgnored()
    {
        _service.Initialize(null);
        int done = 0;

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, () => done++);
        _service.TryShowInterstitial(3, AdPlacements.LevelWin, () => done++);
        _backend.CloseAd();

        Assert.AreEqual(1, _backend.Shows);
        Assert.AreEqual(1, done);
    }

    [Test]
    public void Interstitial_NotLoaded_GoesOnAtOnce_AndAsksForAnother()
    {
        _service.Initialize(null);
        _backend.Ready = false;
        int loadsBefore = _backend.Loads;
        bool done = false;

        _service.TryShowInterstitial(3, AdPlacements.LevelRetry, () => done = true);

        Assert.IsTrue(done);
        Assert.AreEqual(0, _backend.Shows);
        Assert.AreEqual(loadsBefore + 1, _backend.Loads);
    }

    [Test]
    public void Interstitial_RespectsLevelsBetweenAndCooldown()
    {
        Make(new AdsRules(true, true, true, 1, 60, 2));
        _service.Initialize(null);
        _clock.Advance(TimeSpan.FromSeconds(120));

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, null);   // 1st level end: not yet
        Assert.AreEqual(0, _backend.Shows);
        _service.TryShowInterstitial(4, AdPlacements.LevelWin, null);   // 2nd: shows
        Assert.AreEqual(1, _backend.Shows);
        _backend.CloseAd();

        _service.TryShowInterstitial(5, AdPlacements.LevelWin, null);
        _service.TryShowInterstitial(6, AdPlacements.LevelWin, null);   // 2 level ends, but only 0 s later
        Assert.AreEqual(1, _backend.Shows);

        _clock.Advance(TimeSpan.FromSeconds(61));
        _service.TryShowInterstitial(7, AdPlacements.LevelWin, null);
        Assert.AreEqual(2, _backend.Shows);
    }

    [Test]
    public void Interstitial_CooldownCountsFromTheSessionStart()
    {
        Make(new AdsRules(true, true, true, 1, 90, 1));
        _service.Initialize(null);

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, null);

        Assert.AreEqual(0, _backend.Shows, "No ad right after opening the game");
    }

    [Test]
    public void Interstitial_SkippedOnceAfterTheReviewCard()
    {
        _service.Initialize(null);

        GameEvents.TriggerReviewRequested();
        _service.TryShowInterstitial(8, AdPlacements.LevelWin, null);
        Assert.AreEqual(0, _backend.Shows);

        _service.TryShowInterstitial(9, AdPlacements.LevelWin, null);
        Assert.AreEqual(1, _backend.Shows);
    }

    // Records GameEvents.OnAdActivity as "Kind:Activity:placement" while the test runs
    private List<string> ListenToAdActivity(out Action stop)
    {
        var events = new List<string>();
        Action<AdKind, AdActivity, string> listener = (kind, activity, placement) => events.Add($"{kind}:{activity}:{placement}");
        GameEvents.OnAdActivity += listener;
        stop = () => GameEvents.OnAdActivity -= listener;
        return events;
    }

    [Test]
    public void Interstitial_Shown_RaisesTheAdActivityWithThePlacement()
    {
        _service.Initialize(null);
        var events = ListenToAdActivity(out Action stop);

        _service.TryShowInterstitial(3, AdPlacements.LevelRetry, null);
        _backend.CloseAd();
        stop();

        CollectionAssert.AreEqual(new[] { "Interstitial:Shown:LevelRetry" }, events);
    }

    [Test]
    public void Interstitial_CouldNotOpen_IsAFailedShow()
    {
        _service.Initialize(null);
        var events = ListenToAdActivity(out Action stop);

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, null);
        _backend.CloseAd(false);
        stop();

        CollectionAssert.AreEqual(new[] { "Interstitial:FailedToShow:LevelWin" }, events);
    }

    [Test]
    public void Interstitial_AllowedButNotLoaded_IsAFailedShow()
    {
        _service.Initialize(null);
        _backend.Ready = false;
        var events = ListenToAdActivity(out Action stop);

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, null);
        stop();

        CollectionAssert.AreEqual(new[] { "Interstitial:FailedToShow:LevelWin" }, events, "A missed opportunity: it counts for the fill rate");
    }

    [Test]
    public void Interstitial_NotAllowed_RaisesNothing()
    {
        Make(new AdsRules(true, true, true, 10, 0, 1));
        _service.Initialize(null);
        var events = ListenToAdActivity(out Action stop);

        _service.TryShowInterstitial(3, AdPlacements.LevelWin, null);   // before the first level with ads
        stop();

        Assert.IsEmpty(events, "The rules said no: it is not a missed ad");
    }

    [Test]
    public void BackendActivity_ForwardedWithThePlacement()
    {
        _service.Initialize(null);
        var events = ListenToAdActivity(out Action stop);

        _backend.Raise(AdKind.Banner, AdActivity.Shown);
        _backend.Raise(AdKind.Banner, AdActivity.FailedToShow);
        _service.TryShowInterstitial(3, AdPlacements.LevelRetry, null);
        _backend.Raise(AdKind.Interstitial, AdActivity.Clicked);
        _backend.CloseAd();
        stop();

        CollectionAssert.AreEqual(new[]
        {
            "Banner:Shown:Gameplay",
            "Banner:FailedToShow:Gameplay",
            "Interstitial:Clicked:LevelRetry",
            "Interstitial:Shown:LevelRetry",
        }, events);
    }

    [Test]
    public void AfterDispose_BackendActivityIsIgnored()
    {
        _service.Initialize(null);
        _service.Dispose();
        var events = ListenToAdActivity(out Action stop);

        _backend.Raise(AdKind.Banner, AdActivity.Shown);
        stop();

        Assert.IsEmpty(events);
    }

    [Test]
    public void Interstitial_FailedToShow_DoesNotCountAsShown()
    {
        Make(new AdsRules(true, true, true, 1, 0, 2));
        _service.Initialize(null);
        _service.TryShowInterstitial(3, AdPlacements.LevelWin, null);
        _service.TryShowInterstitial(4, AdPlacements.LevelWin, null);
        _backend.CloseAd(false);

        _service.TryShowInterstitial(5, AdPlacements.LevelWin, null);

        Assert.AreEqual(2, _backend.Shows, "The counters were not reset, so the next level end tries again");
    }

    [Test]
    public void PrivacyOptions_OnlyWhenTheSdkSaysSo()
    {
        _service.Initialize(null);
        Assert.IsFalse(_service.PrivacyOptionsAvailable);

        _backend.PrivacyAvailable = true;
        Assert.IsTrue(_service.PrivacyOptionsAvailable);

        bool done = false;
        _service.ShowPrivacyOptions(() => done = true);
        Assert.AreEqual(1, _backend.PrivacyShows);
        Assert.IsTrue(done);
    }

    [Test]
    public void SharedService_WithoutBoot_DoesNothingAndGoesOn()
    {
        AdsServices.Set(null);
        bool done = false;

        AdsServices.Current.TryShowInterstitial(50, AdPlacements.LevelWin, () => done = true);

        Assert.IsTrue(done);
        Assert.AreEqual(0f, AdsServices.Current.BannerReservedPixels);
    }
}

/// <summary>Remote Config over the local ads rules.</summary>
public class AdsTuningTests
{
    [Test]
    public void NoRemoteValues_KeepsAdsOff() =>
        Assert.IsFalse(GameTuning.Ads(RemoteValues.Empty, AdsRules.Default).Enabled);

    [Test]
    public void RemoteValues_TurnAdsOnAndTuneThem()
    {
        var remote = new RemoteValues(new Dictionary<string, string>
        {
            { RemoteKeys.AdsEnabled, "True" },
            { RemoteKeys.AdsBannerEnabled, "false" },
            { RemoteKeys.AdsInterstitialFirstLevel, "3" },
            { RemoteKeys.AdsInterstitialCooldownSeconds, "120" },
            { RemoteKeys.AdsInterstitialLevelsBetween, "4" },
        });

        AdsRules rules = GameTuning.Ads(remote, AdsRules.Default);

        Assert.IsTrue(rules.Enabled);
        Assert.IsFalse(rules.BannerEnabled);
        Assert.IsTrue(rules.InterstitialEnabled, "Missing key: local value");
        Assert.AreEqual(3, rules.InterstitialFirstLevel);
        Assert.AreEqual(120, rules.InterstitialCooldownSeconds);
        Assert.AreEqual(4, rules.InterstitialLevelsBetween);
    }

    [Test]
    public void OutOfRangeNumber_KeepsTheLocalValue()
    {
        var remote = new RemoteValues(new Dictionary<string, string> { { RemoteKeys.AdsInterstitialLevelsBetween, "0" } });
        UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("ads_interstitial_levels_between"));

        Assert.AreEqual(AdsRules.Default.InterstitialLevelsBetween, GameTuning.Ads(remote, AdsRules.Default).InterstitialLevelsBetween);
    }
}

/// <summary>Layout: the boosters go above the banner, with a gap.</summary>
public class BannerLayoutTests
{
    [Test]
    public void NoBanner_SameInsetAsBefore() =>
        Assert.AreEqual(BottomBand.BottomInsetPixels(0f, 24f, 3f), BottomBand.BottomInsetPixels(0f, 24f, 3f, 0f, 24f), 1e-4f);

    [Test]
    public void WithBanner_SafeAreaPlusBannerPlusGap() =>
        Assert.AreEqual(10f + 150f + 24f, BottomBand.BottomInsetPixels(10f, 24f, 3f, 150f, 24f), 1e-4f);
}

/// <summary>The result popup goes through the interstitial before loading the next level.</summary>
public class UIManagerAdsTests
{
    private GameObject _go;
    private UIManager _ui;
    private FakeAdsBackend _backend;
    private AdsService _ads;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("UIManager");
        _ui = _go.AddComponent<UIManager>();
        _ui.resultDelay = 0f;
        _ui.resultPanel = new GameObject("Panel");
        _ui.resultPanel.transform.SetParent(_go.transform);
        _ui.playButton = new GameObject("PlayButton").AddComponent<Button>();
        _ui.playButton.transform.SetParent(_go.transform);

        _backend = new FakeAdsBackend();
        _ads = new AdsService(new AdsRules(true, false, true, 1, 0, 1), _backend, new FakeClock());
        _ads.Initialize(null);
        _ui.InitializeAds(_ads);

        // OnEnable doesn't run by itself in EditMode: it subscribes to the level end events
        typeof(UIManager).GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.Invoke(_ui, null);
    }

    [TearDown]
    public void TearDown()
    {
        typeof(UIManager).GetMethod("OnDisable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.Invoke(_ui, null);
        _ads.Dispose();
        UnityEngine.Object.DestroyImmediate(_go);
    }

    [Test]
    public void NextLevel_WaitsForTheAd()
    {
        bool played = false;
        _ui.Initialize(6, () => played = true);

        GameEvents.TriggerLevelCleared();
        _ui.playButton.onClick.Invoke();

        Assert.IsFalse(played);
        Assert.AreEqual(AdPlacements.LevelWin, _backend.LastPlacement);
        _backend.CloseAd();
        Assert.IsTrue(played);
    }

    [Test]
    public void Retry_WithoutLives_NoAd()
    {
        var lives = new FakeLivesService { Lives = 0 };
        var popups = new FakePopupService();
        NoLivesPopup prefab = PopupTestUtils.MakePrefab<NoLivesPopup>("NoLivesPopup");
        _ui.noLivesPopupPrefab = prefab;
        _ui.Initialize(6, () => { }, lives, popups);

        GameEvents.TriggerLevelFailed();
        _ui.playButton.onClick.Invoke();

        Assert.AreEqual(0, _backend.Shows, "The out of lives popup comes first; no ad on top of it");
        UnityEngine.Object.DestroyImmediate(prefab.gameObject);
    }

    [Test]
    public void Retry_WithALife_ShowsTheRetryPlacement()
    {
        var lives = new FakeLivesService { Lives = 3 };
        _ui.Initialize(6, () => { }, lives, new FakePopupService());

        GameEvents.TriggerLevelFailed();
        _ui.playButton.onClick.Invoke();

        Assert.AreEqual(AdPlacements.LevelRetry, _backend.LastPlacement);
    }
}
