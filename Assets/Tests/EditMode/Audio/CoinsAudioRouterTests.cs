using NUnit.Framework;

/// <summary>Coin sounds, the same in every scene.</summary>
public class CoinsAudioRouterTests
{
    private FakeAudioService _audio;
    private CoinsAudioRouter _router;

    [SetUp]
    public void SetUp()
    {
        _audio = new FakeAudioService();
        _router = new CoinsAudioRouter(_audio, startingCoins: 100);
        _router.Subscribe();
    }

    [TearDown]
    public void TearDown() => _router.Unsubscribe();

    [Test]
    public void Coins_UpIsGain_DownIsSpend_SameIsSilent()
    {
        GameEvents.TriggerCoinsChanged(150);
        Assert.AreEqual(SfxId.CoinsGain, _audio.Last);

        GameEvents.TriggerCoinsChanged(120);
        Assert.AreEqual(SfxId.CoinsSpend, _audio.Last);

        int before = _audio.Sfx.Count;
        GameEvents.TriggerCoinsChanged(120);
        Assert.AreEqual(before, _audio.Sfx.Count);
    }

    [Test]
    public void Unsubscribed_IsSilent()
    {
        _router.Unsubscribe();

        GameEvents.TriggerCoinsChanged(500);

        Assert.AreEqual(0, _audio.Sfx.Count);
    }
}
