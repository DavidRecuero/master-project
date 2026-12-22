/// <summary>
/// Demo build, for recording the defence video of the TFM.
/// <para>
/// Only active when the scripting define PIPEMESS_DEMO is set, which is done in the "Android Demo" build profile
/// alone. Normal builds don't define it: Enabled is false and the game plays as always.
/// </para>
/// <para>
/// In the demo build the level number keeps advancing as usual (it is saved, synced and shown: 63, 64, 65...),
/// but the board alternates between two designed levels, one for each demo of the video:
///   - Odd levels: SimpleBoard, for demo 1 (pipes, crossings, tray and trios, no obstacles).
///   - Even levels: AdvancedBoard, for demo 2 (fog, hidden elements and boxes; boosters; losing a level).
///     It is a "very hard" level from the "Levels Remote" group, so it also comes from Cloud Content Delivery.
/// Replaying a level (after losing it) plays the same board again.
/// </para>
/// </summary>
public static class DemoBuild
{
#if PIPEMESS_DEMO
    private const bool Defined = true;
#else
    private const bool Defined = false;
#endif

    /// <summary>Board of the odd levels (demo 1): 4 pipes with crossings, 4 colours, 33 elements, no obstacles.</summary>
    public const int SimpleBoard = 8;

    /// <summary>Board of the even levels (demo 2): a challenge with fog, hidden elements and boxes, downloaded from CCD.</summary>
    public const int AdvancedBoard = 80;

    /// <summary>True only in the demo build (scripting define PIPEMESS_DEMO).</summary>
    public static bool Enabled => Defined;

    /// <summary>Level file (level_XXX.json) to play for this player level in the demo build.</summary>
    public static int BoardFor(int playerLevel) => playerLevel % 2 != 0 ? SimpleBoard : AdvancedBoard;
}
