/// <summary>
/// A pack of boosters bought with coins (no real money), e.g. 10 Match for 100 coins. Always cheaper than buying
/// them one by one: that is the point of the offer.
/// </summary>
public readonly struct BoosterOffer
{
    public readonly BoosterType Type;
    public readonly int Units;
    public readonly int Price;

    public BoosterOffer(BoosterType type, int units, int price)
    {
        Type = type;
        Units = units < 1 ? 1 : units;
        Price = price < 0 ? 0 : price;
    }

    /// <summary>
    /// Saving against buying the same units one by one, in percent (0 if there is none). For the "-33%" badge.
    /// </summary>
    public int SavingPercent(int unitPrice)
    {
        int full = unitPrice * Units;
        if (full <= 0 || Price >= full) return 0;
        return (int)System.Math.Round(100.0 * (full - Price) / full);
    }
}
