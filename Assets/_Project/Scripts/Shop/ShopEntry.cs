/// <summary>Where the player opened the shop from (analytics: Shop:Opened:{entry}).</summary>
public enum ShopEntry
{
    /// <summary>The Shop tab of the main menu.</summary>
    Tab,
    /// <summary>The coins pill of the top bar.</summary>
    CoinsPill,
    /// <summary>"Out of lives" without coins to buy a life.</summary>
    OutOfLives,
    /// <summary>A booster without free stock nor coins to pay it.</summary>
    BoosterDenied
}
