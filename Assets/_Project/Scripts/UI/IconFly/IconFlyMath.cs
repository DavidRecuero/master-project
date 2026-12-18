using UnityEngine;

/// <summary>
/// The numbers behind IconFlyEffect, apart so they are tested in EditMode: how many icons fly, how much each one
/// carries and where it is along its arc.
/// </summary>
public static class IconFlyMath
{
    /// <summary>
    /// Icons for an amount: one per perIcon, between min and max, and never more than the amount itself
    /// (3 coins fly as 3 icons). 0 or less: none.
    /// </summary>
    public static int IconCount(int amount, int perIcon, int min, int max)
    {
        if (amount <= 0) return 0;
        max = Mathf.Max(1, max);
        min = Mathf.Clamp(min, 1, max);
        int byAmount = perIcon > 0 ? amount / perIcon : max;
        return Mathf.Min(amount, Mathf.Clamp(byAmount, min, max));
    }

    /// <summary>
    /// What icon "index" (0-based) of "parts" carries, so that all of them add up to exactly "total"
    /// (1000 in 15 icons: 66 or 67 each). Never negative.
    /// </summary>
    public static int Share(int total, int parts, int index)
    {
        if (total <= 0 || parts <= 0 || index < 0 || index >= parts) return 0;
        long upTo = (long)total * (index + 1) / parts;
        long before = (long)total * index / parts;
        return (int)(upTo - before);
    }

    /// <summary>Quadratic Bezier: from a to b, pulled towards control.</summary>
    public static Vector2 Arc(Vector2 a, Vector2 control, Vector2 b, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * control + t * t * b;
    }

    /// <summary>
    /// Control point of the arc: the middle of the path, pushed sideways by "bend" (signed, in the same units)
    /// and up by "lift", so the icons don't all fly the same straight line.
    /// </summary>
    public static Vector2 ArcControl(Vector2 a, Vector2 b, float bend, float lift)
    {
        Vector2 mid = (a + b) * 0.5f;
        Vector2 dir = b - a;
        Vector2 side = dir.sqrMagnitude > 0.0001f ? new Vector2(-dir.y, dir.x).normalized : Vector2.right;
        return mid + side * bend + Vector2.up * lift;
    }

    /// <summary>Slow start, fast arrival: the icons are "sucked" into the target.</summary>
    public static float EaseIn(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * t;
    }

    /// <summary>Fast start, soft stop: the burst out of the button.</summary>
    public static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }
}
