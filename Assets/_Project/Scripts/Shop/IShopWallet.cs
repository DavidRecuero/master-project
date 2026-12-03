/// <summary>
/// What the shop changes in the player's save. Every operation is one single save, so closing the app half-way
/// can never leave a purchase paid but not delivered.
/// UserDataManager implements it on the UserProfile (saved on the device and synced with Cloud Save); tests use a fake.
///
/// When the coin wallet moves to UGS Economy (tech-debt ticket), this is the interface that gets a new
/// implementation: the shop doesn't change.
/// </summary>
public interface IShopWallet
{
    int Coins { get; }

    /// <summary>Pays the coins and adds the boosters, in one save. False if the coins are not enough.</summary>
    bool TryBuyBoosters(BoosterType type, int units, int price);
}
