using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tuning of IconFlyEffect. Distances in UI units of the 1170-wide reference screen.</summary>
[Serializable]
public class IconFlySettings
{
    [Tooltip("Width of the reference screen the distances below are measured in")]
    public float referenceWidth = 1170f;

    [Header("How many")]
    [Tooltip("One icon per this many coins")]
    public int amountPerIcon = 50;
    public int minIcons = 8;
    public int maxIcons = 15;

    [Header("Burst out of the button")]
    [Tooltip("How far the icons spread around the button before flying")]
    public float burstRadius = 90f;
    public float burstSeconds = 0.18f;

    [Header("Flight")]
    [Tooltip("Seconds between one icon leaving and the next")]
    public float launchInterval = 0.06f;
    public float flySeconds = 0.5f;
    [Tooltip("Sideways bend of each arc (random between minus and plus this)")]
    public float arcBend = 160f;
    [Tooltip("Extra height of the arcs")]
    public float arcLift = 120f;
    [Tooltip("Icon size at the start, compared to the target icon")]
    public float startScale = 1.4f;
    [Tooltip("Icon size on arrival, compared to the target icon")]
    public float endScale = 0.9f;
    [Tooltip("Extra size of a copied visual (booster on its frame), on top of making its icon as big as the target's")]
    public float visualScale = 1f;

    [Header("Feedback")]
    [Tooltip("Vibration on every arrival (the haptics service keeps them apart)")]
    public HapticType arrivalHaptic = HapticType.LightImpact;
    [Tooltip("Vibration when the last one arrives")]
    public HapticType doneHaptic = HapticType.Success;
}

/// <summary>
/// Icons that burst out of one UI element and fly, one after the other, into another (coins into the wallet).
/// Only a picture: what was bought is already saved before it starts. It draws on its own overlay canvas above
/// everything (popups included), takes no taps and uses unscaled time (it also plays with the game paused).
/// Each arrival calls onArrive(index) and vibrates; after the last one, onDone. onDone also runs if the effect is
/// destroyed halfway (scene change), so whoever waits for it is never left waiting.
/// </summary>
public class IconFlyEffect : MonoBehaviour
{
    private const int SortingOrder = 32000;

    private readonly List<RectTransform> _icons = new List<RectTransform>();
    private Action _onDone;
    private bool _finished;

    /// <summary>
    /// Plays the effect. Null (and onDone runs at once) if there is nothing to fly or no place to fly from or to.
    /// </summary>
    /// <param name="sprite">Icon of what was bought.</param>
    /// <param name="from">Where the icons come out (the buy button).</param>
    /// <param name="to">Where they go (the wallet's coin). Its size sets the icons' size.</param>
    /// <param name="icons">How many icons.</param>
    /// <param name="onArrive">Each arrival, with the icon's index (0 to icons - 1).</param>
    /// <param name="onDone">After the last arrival.</param>
    /// <param name="visual">
    /// Optional: a piece of UI copied as the flying icon instead of the sprite (e.g. the booster on its blue frame).
    /// </param>
    /// <param name="visualIcon">
    /// The part of "visual" that must end as big as the target (the booster icon, not its frame, so it looks as
    /// big as a coin). Null: the whole visual.
    /// </param>
    public static IconFlyEffect Play(Sprite sprite, RectTransform from, RectTransform to, int icons,
                                     Action<int> onArrive, Action onDone, IconFlySettings settings = null,
                                     RectTransform visual = null, RectTransform visualIcon = null)
    {
        if ((sprite == null && visual == null) || from == null || to == null || icons <= 0 || !Application.isPlaying)
        {
            onDone?.Invoke();
            return null;
        }

        settings ??= new IconFlySettings();

        var go = new GameObject("IconFlyEffect", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortingOrder;

        var effect = go.AddComponent<IconFlyEffect>();
        effect._onDone = onDone;
        effect.StartCoroutine(effect.Run(sprite, visual, visualIcon, from, to, icons, onArrive, settings));
        return effect;
    }

    private IEnumerator Run(Sprite sprite, RectTransform visual, RectTransform visualIcon, RectTransform from,
                            RectTransform to, int count, Action<int> onArrive, IconFlySettings s)
    {
        var root = (RectTransform)transform;
        float unit = Screen.width / Mathf.Max(1f, s.referenceWidth);

        Vector2 start = LocalCenter(root, from);
        Vector2 target = LocalCenter(root, to);
        float size = Mathf.Max(24f * unit, ScreenSize(to));

        // Scale that makes one icon as big as the target: the sprite icon is created at that size; a copied visual
        // keeps its own size, so it is scaled until its icon (in the visual's units) is that size
        float baseScale = 1f;
        if (visual != null)
        {
            Vector2 measured = visualIcon != null && visualIcon.IsChildOf(visual)
                ? (Vector2)RectTransformUtility.CalculateRelativeRectTransformBounds(visual, visualIcon).size
                : (Vector2)RectTransformUtility.CalculateRelativeRectTransformBounds(visual).size;
            baseScale = size / Mathf.Max(1f, Mathf.Max(measured.x, measured.y)) * Mathf.Max(0.1f, s.visualScale);
        }

        // Burst: every icon pops out of the button to its own spot around it
        var spots = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float angle = (i + UnityEngine.Random.Range(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
            float radius = s.burstRadius * unit * UnityEngine.Random.Range(0.45f, 1f);
            spots[i] = start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            _icons.Add(visual != null ? CopyVisual(root, visual, start) : CreateIcon(root, sprite, size, start));
        }

        for (float t = 0f; t < s.burstSeconds; t += Time.unscaledDeltaTime)
        {
            float e = IconFlyMath.EaseOut(t / s.burstSeconds);
            for (int i = 0; i < count; i++)
            {
                Place(_icons[i], Vector2.LerpUnclamped(start, spots[i], e),
                      baseScale * Mathf.LerpUnclamped(0.3f, s.startScale, e));
            }
            yield return null;
        }

        // Flight: one after the other, each on its own arc
        var controls = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            Place(_icons[i], spots[i], baseScale * s.startScale);
            float bend = UnityEngine.Random.Range(-s.arcBend, s.arcBend) * unit;
            controls[i] = IconFlyMath.ArcControl(spots[i], target, bend, s.arcLift * unit);
        }

        float launchInterval = Mathf.Max(0f, s.launchInterval);
        float flySeconds = Mathf.Max(0.05f, s.flySeconds);
        int arrived = 0;
        var landed = new bool[count];

        for (float t = 0f; arrived < count; t += Time.unscaledDeltaTime)
        {
            if (to != null) target = LocalCenter(root, to);   // the wallet can move (layout, safe area)

            for (int i = 0; i < count; i++)
            {
                if (landed[i]) continue;

                float p = (t - i * launchInterval) / flySeconds;
                if (p <= 0f) continue;

                if (p >= 1f)
                {
                    landed[i] = true;
                    arrived++;
                    _icons[i].gameObject.SetActive(false);
                    Vibrate(s.arrivalHaptic);
                    onArrive?.Invoke(i);
                    continue;
                }

                float e = IconFlyMath.EaseIn(p);
                Place(_icons[i], IconFlyMath.Arc(spots[i], controls[i], target, e),
                      baseScale * Mathf.Lerp(s.startScale, s.endScale, e));
            }

            if (arrived < count) yield return null;
        }

        Vibrate(s.doneHaptic);
        Finish();
        Destroy(gameObject);
    }

    private void OnDestroy() => Finish();

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        Action done = _onDone;
        _onDone = null;
        done?.Invoke();
    }

    private static RectTransform CreateIcon(RectTransform parent, Sprite sprite, float size, Vector2 at)
    {
        var go = new GameObject("Icon", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = at;
        rt.localScale = Vector3.zero;

        var image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return rt;
    }

    // A copy of a piece of UI (frame + icon), centred on its own pivot and taking no taps
    private static RectTransform CopyVisual(RectTransform parent, RectTransform visual, Vector2 at)
    {
        GameObject copy = Instantiate(visual.gameObject, parent, false);
        copy.name = "Icon";
        copy.SetActive(true);

        var rt = (RectTransform)copy.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.localRotation = Quaternion.identity;
        rt.anchoredPosition = at;
        rt.localScale = Vector3.zero;

        foreach (Graphic graphic in copy.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        return rt;
    }

    private static void Place(RectTransform rt, Vector2 at, float scale)
    {
        rt.anchoredPosition = at;
        rt.localScale = new Vector3(scale, scale, 1f);
    }

    private static void Vibrate(HapticType type)
    {
        if (type != HapticType.None && HapticsManager.Instance != null) HapticsManager.Instance.Play(type);
    }

    // ---------- From any canvas to this overlay ----------

    private static Camera CameraOf(RectTransform rt)
    {
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        canvas = canvas.rootCanvas;
        return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }

    private static Vector2 ScreenCenter(RectTransform rt) =>
        RectTransformUtility.WorldToScreenPoint(CameraOf(rt), rt.TransformPoint(rt.rect.center));

    // This overlay fills the screen with its pivot in the middle and no scaler (1 unit = 1 pixel), so a point of
    // it is the screen point minus half the screen. Done by hand: the canvas only sizes itself at the end of the
    // frame, and the icons are placed in the same frame it is created.
    private static Vector2 LocalCenter(RectTransform root, RectTransform rt) =>
        ScreenCenter(rt) - new Vector2(Screen.width, Screen.height) * 0.5f;

    /// <summary>Size of the element on screen, in pixels (the shorter side). This overlay has no scaler: 1 unit = 1 pixel.</summary>
    private static float ScreenSize(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        Camera cam = CameraOf(rt);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
        return Mathf.Min(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
    }
}
