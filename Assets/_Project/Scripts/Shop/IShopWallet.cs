/// <summary>
/// What the shop changes in the player's save. Every operation is one single save, so closing the app half-way
/// can never leave a purchase paid but not delivered, or delivered twice.
/// UserDataManager implements it on the UserProfile (saved on the device and synced with Cloud Save); tests use a fake.
///
/// When the coin wallet moves to UGS Economy (tech-debt ticket), this is the interface that gets a new
/// implementation: the shop doesn't change.
/// </summary>
public interface IShopWallet
{
    int Coins { get; }

    bool NoAds { get; }

    /// <summary>True if this store transaction was already delivered (Google can send the same one again).</summary>
    bool WasDelivered(string transactionId);

    /// <summary>
    /// Delivers a real-money purchase: adds the coins and/or "no ads" and remembers the transaction, in one save.
    /// False (and nothing changes) if that transaction was already delivered.
    /// </summary>
    bool DeliverPurchase(string transactionId, int coins, bool noAds);

    /// <summary>Turns "no ads" on without a transaction (Google Play restoring a purchase on a new device).</summary>
    void RestoreNoAds();

    /// <summary>Pays the coins and adds the boosters, in one save. False if the coins are not enough.</summary>
    bool TryBuyBoosters(BoosterType type, int units, int price);
}
