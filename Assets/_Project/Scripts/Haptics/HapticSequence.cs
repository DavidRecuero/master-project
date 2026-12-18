using System;
using System.Collections;
using UnityEngine;

/// <summary>One vibration of a HapticSequence: which one and when (seconds from the start).</summary>
[Serializable]
public struct HapticStep
{
    public HapticType type;
    [Min(0f)] public float delay;

    public HapticStep(HapticType type, float delay)
    {
        this.type = type;
        this.delay = delay;
    }
}

/// <summary>
/// Several vibrations in a row, for moments that deserve more than one pulse (buying "Remove ads").
/// Runs on its own hidden object, so it keeps going if the screen that started it closes, and in unscaled time.
/// Goes through HapticsManager: the player's Vibration switch and the cooldowns still apply (two steps of the
/// same type need at least HapticsService.DefaultCooldown between them).
/// </summary>
public class HapticSequence : MonoBehaviour
{
    /// <summary>Plays the steps. Nothing if there are none or the game isn't running.</summary>
    public static void Play(HapticStep[] steps)
    {
        if (steps == null || steps.Length == 0 || !Application.isPlaying) return;

        var go = new GameObject("HapticSequence") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go);
        var runner = go.AddComponent<HapticSequence>();
        runner.StartCoroutine(runner.Run(InOrder(steps)));
    }

    /// <summary>A copy of the steps sorted by delay (the original is left as it is). Public for tests.</summary>
    public static HapticStep[] InOrder(HapticStep[] steps)
    {
        if (steps == null) return Array.Empty<HapticStep>();
        var copy = (HapticStep[])steps.Clone();
        Array.Sort(copy, (a, b) => a.delay.CompareTo(b.delay));
        return copy;
    }

    private IEnumerator Run(HapticStep[] steps)
    {
        float start = Time.unscaledTime;
        foreach (HapticStep step in steps)
        {
            while (Time.unscaledTime - start < step.delay) yield return null;
            if (step.type != HapticType.None && HapticsManager.Instance != null) HapticsManager.Instance.Play(step.type);
        }

        Destroy(gameObject);
    }
}
