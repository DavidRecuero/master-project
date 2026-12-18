using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class CoinsViewTests
{
    private GameObject _gameObject;
    private CoinsView _coinsView;
    private TextMeshProUGUI _amountText;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("CoinsView", typeof(RectTransform));
        _coinsView = _gameObject.AddComponent<CoinsView>();
        _amountText = new GameObject("Amount").AddComponent<TextMeshProUGUI>();
        _amountText.transform.SetParent(_gameObject.transform);

        typeof(CoinsView)
            .GetField("amountText", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.SetValue(_coinsView, _amountText);

        typeof(CoinsView)
            .GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.Invoke(_coinsView, null);
    }

    [TearDown]
    public void TearDown()
    {
        if (_coinsView != null)
        {
            typeof(CoinsView)
                .GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.Invoke(_coinsView, null);
        }

        Object.DestroyImmediate(_gameObject);
    }

    [Test]
    public void Initialize_ShowsTheInjectedBalance()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 1250 });

        Assert.AreEqual("1.250", _amountText.text);
    }

    [Test]
    public void CoinsChangedEvent_UpdatesTheAmount()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 300 });

        GameEvents.TriggerCoinsChanged(250);

        Assert.AreEqual("250", _amountText.text);
    }

    // ---------- Count-up after a purchase ----------

    [Test]
    public void BeginCountUp_ShowsTheOldBalanceButKeepsTheRealOne()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 300 });
        GameEvents.TriggerCoinsChanged(1300);

        _coinsView.BeginCountUp(300);

        Assert.AreEqual("300", _amountText.text);
        Assert.AreEqual(1300, _coinsView.Balance);
        Assert.IsTrue(_coinsView.IsCountingUp);
    }

    [Test]
    public void AddArrived_CountsUpWithEachCoin()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 300 });
        GameEvents.TriggerCoinsChanged(1300);
        _coinsView.BeginCountUp(300);

        _coinsView.AddArrived(400);
        Assert.AreEqual("700", _amountText.text);

        _coinsView.AddArrived(600);
        Assert.AreEqual("1.300", _amountText.text);
    }

    [Test]
    public void AddArrived_NeverGoesPastTheRealBalance()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 0 });
        GameEvents.TriggerCoinsChanged(200);
        _coinsView.BeginCountUp(0);

        _coinsView.AddArrived(500);

        Assert.AreEqual(200, _coinsView.ShownBalance);
    }

    [Test]
    public void AddArrived_WithoutCountUp_DoesNothing()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 300 });

        _coinsView.AddArrived(100);

        Assert.AreEqual("300", _amountText.text);
    }

    [Test]
    public void EndCountUp_ShowsTheRealBalance()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 300 });
        GameEvents.TriggerCoinsChanged(1300);
        _coinsView.BeginCountUp(300);
        _coinsView.AddArrived(100);

        _coinsView.EndCountUp();

        Assert.AreEqual("1.300", _amountText.text);
        Assert.IsFalse(_coinsView.IsCountingUp);
    }

    [Test]
    public void CountUps_Nest_TheLastEndShowsTheRealBalance()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 0 });
        GameEvents.TriggerCoinsChanged(1000);
        _coinsView.BeginCountUp(0);
        _coinsView.BeginCountUp(0);

        _coinsView.EndCountUp();
        Assert.AreEqual(0, _coinsView.ShownBalance);

        _coinsView.EndCountUp();
        Assert.AreEqual(1000, _coinsView.ShownBalance);
    }

    [Test]
    public void SpendWhileCountingUp_NeverShowsMoreThanTheRealBalance()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 500 });
        GameEvents.TriggerCoinsChanged(1500);
        _coinsView.BeginCountUp(1000);

        GameEvents.TriggerCoinsChanged(800);

        Assert.AreEqual(800, _coinsView.ShownBalance);
    }

    [Test]
    public void DisablingWhileCountingUp_ShowsTheRealBalance()
    {
        _coinsView.Initialize(new FakeUserDataProvider { Coins = 300 });
        GameEvents.TriggerCoinsChanged(1300);
        _coinsView.BeginCountUp(300);

        Call(_coinsView, "OnDisable");

        Assert.AreEqual("1.300", _amountText.text);
        Assert.IsFalse(_coinsView.IsCountingUp);
    }

    [Test]
    public void Visible_IsTheLastEnabledPill()
    {
        var other = new GameObject("OtherCoinsView", typeof(RectTransform));
        try
        {
            CoinsView second = other.AddComponent<CoinsView>();
            Call(second, "OnEnable");

            Assert.AreSame(second, CoinsView.Visible);

            Call(second, "OnDisable");
            Assert.AreSame(_coinsView, CoinsView.Visible);
        }
        finally
        {
            Object.DestroyImmediate(other);
        }
    }

    [Test]
    public void FlyTarget_WithoutCoinIcon_IsThePill()
    {
        Assert.AreSame(_gameObject.transform, _coinsView.FlyTarget);
        Assert.IsNull(_coinsView.CoinSprite);
    }

    // OnEnable / OnDisable don't run on their own in EditMode
    private static void Call(CoinsView view, string method) =>
        typeof(CoinsView).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(view, null);
}
