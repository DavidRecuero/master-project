/// <summary>
/// Coin sounds, everywhere (menu, shop, levels): gain when the balance goes up, spend when it goes down.
/// Pure C# so it is tested in EditMode; AudioManager owns it for the whole session, started by the Boot once the
/// player's coins are loaded.
/// </summary>
public sealed class CoinsAudioRouter
{
    private readonly IAudioService _audio;
    private int _lastCoins;
    private bool _subscribed;

    /// <param name="startingCoins">Coin balance when it starts, to tell gains from spends.</param>
    public CoinsAudioRouter(IAudioService audio, int startingCoins)
    {
        _audio = audio;
        _lastCoins = startingCoins;
    }

    public void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
        GameEvents.OnCoinsChanged += HandleCoinsChanged;
    }

    public void Unsubscribe()
    {
        if (!_subscribed) return;
        _subscribed = false;
        GameEvents.OnCoinsChanged -= HandleCoinsChanged;
    }

    private void HandleCoinsChanged(int balance)
    {
        if (balance > _lastCoins) _audio?.PlaySfx(SfxId.CoinsGain);
        else if (balance < _lastCoins) _audio?.PlaySfx(SfxId.CoinsSpend);
        _lastCoins = balance;
    }
}
