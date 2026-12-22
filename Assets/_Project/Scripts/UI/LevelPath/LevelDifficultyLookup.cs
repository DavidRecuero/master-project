using System;

/// <summary>
/// Difficulty of a player level, for the level path of the main menu. Past the last designed level the level is
/// a board of the loop (LevelSequence), so it shows the difficulty of that board, the same one GameManager loads.
/// </summary>
public sealed class LevelDifficultyLookup
{
    private readonly ILevelLoader _loader;
    private LevelSequence _sequence;

    public LevelDifficultyLookup(ILevelLoader loader)
    {
        _loader = loader;
    }

    /// <summary>The lookup over the shared level catalog (what the game plays).</summary>
    public static Func<int, LevelDifficulty> FromCatalog() => new LevelDifficultyLookup(new LevelLoader()).DifficultyOf;

    /// <summary>Difficulty of that player level. Normal when there are no levels or the file can't be read.</summary>
    public LevelDifficulty DifficultyOf(int playerLevel)
    {
        if (_loader == null) return LevelDifficulty.Normal;

        // Demo build (PIPEMESS_DEMO): the path shows the difficulty of the demo board that GameManager loads
        if (DemoBuild.Enabled)
        {
            LevelData demoBoard = _loader.LoadLevel(DemoBuild.BoardFor(playerLevel));
            return demoBoard != null ? demoBoard.Difficulty : LevelDifficulty.Normal;
        }

        if (_sequence == null)
        {
            int designed = _loader.CountLevels();
            if (designed < 1) return LevelDifficulty.Normal;
            _sequence = new LevelSequence(designed);
        }

        LevelData data = _loader.LoadLevel(_sequence.ResolveLevelFile(playerLevel));
        return data != null ? data.Difficulty : LevelDifficulty.Normal;
    }
}
