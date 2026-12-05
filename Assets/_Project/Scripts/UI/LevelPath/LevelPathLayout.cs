using UnityEngine;

/// <summary>
/// Pure maths of the level path: which levels it shows and where the nodes go, so it fits any screen height.
/// </summary>
public static class LevelPathLayout
{
    /// <summary>Levels shown, bottom (the current one, the one Play starts) to top.</summary>
    public static int[] Levels(int currentLevel, int count)
    {
        currentLevel = Mathf.Max(1, currentLevel);
        var levels = new int[Mathf.Max(0, count)];
        for (int i = 0; i < levels.Length; i++) levels[i] = currentLevel + i;
        return levels;
    }

    /// <summary>
    /// Gap between node centres: the preferred one, or less on short screens so the top node still keeps
    /// topMargin below the top of the area. Never below minSpacing (it then overflows rather than overlaps).
    /// </summary>
    public static float Spacing(float areaHeight, float firstNodeY, float topMargin, int nodeCount,
        float preferredSpacing, float minSpacing)
    {
        if (nodeCount < 2) return preferredSpacing;
        float room = (areaHeight - topMargin - firstNodeY) / (nodeCount - 1);
        return Mathf.Max(minSpacing, Mathf.Min(preferredSpacing, room));
    }

    /// <summary>Y of a node centre from the bottom of the area.</summary>
    public static float NodeY(int index, float firstNodeY, float spacing) => firstNodeY + index * spacing;

    /// <summary>Breathing of the current node: 0..1..0 every period seconds, smooth (starts and ends at rest).</summary>
    public static float Pulse(float time, float period)
    {
        if (period <= 0f) return 0f;
        return 0.5f - 0.5f * Mathf.Cos(time / period * Mathf.PI * 2f);
    }
}
