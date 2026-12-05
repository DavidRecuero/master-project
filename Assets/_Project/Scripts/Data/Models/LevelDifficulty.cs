/// <summary>
/// How hard a level is meant to be. Set per level in its JSON ("difficulty": "hard" / "very_hard");
/// a level without it is Normal, so every existing level (local or delivered by CCD) keeps working unchanged.
/// </summary>
public enum LevelDifficulty
{
    Normal = 0,
    Hard = 1,
    VeryHard = 2
}

public static class LevelDifficulties
{
    /// <summary>
    /// Reads the JSON value. Case and separators don't matter ("very_hard", "Very Hard", "very-hard", "veryhard").
    /// Empty or unknown = Normal: a typo never breaks a level, it just shows no label.
    /// </summary>
    public static LevelDifficulty Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return LevelDifficulty.Normal;

        string key = value.Trim().ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");
        switch (key)
        {
            case "hard": return LevelDifficulty.Hard;
            case "veryhard": return LevelDifficulty.VeryHard;
            default: return LevelDifficulty.Normal;
        }
    }

    /// <summary>True for the difficulties that carry a label in the level path (Normal shows none).</summary>
    public static bool HasLabel(LevelDifficulty difficulty) => difficulty != LevelDifficulty.Normal;
}
