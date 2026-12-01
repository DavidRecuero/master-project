using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Blue strip at the bottom of the screen where the boosters live (design: 101 pt + the bottom safe area,
/// with an 8 pt darker edge on top). The bottom inset is never smaller than minBottomInsetPt, so on screens
/// that report no bottom safe area (most Android phones) the boosters don't sit on the screen edge.
/// It sizes itself in real screen pixels, so it works with any Canvas Scaler,
/// and tells the camera how much of the screen it covers (IScreenInset).
/// Put it on a full-width UI Image anchored to the bottom of the Canvas, as the Canvas's first child.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(Image))]
[ExecuteAlways]
public class BottomBand : MonoBehaviour, IScreenInset
{
    [Header("Design (iPhone 13 mockup, points)")]
    [Tooltip("Width of the mockup the sizes come from")]
    public float designWidthPt = 390f;
    [Tooltip("Height of the mockup, used to cap the size on wide screens (tablets)")]
    public float designHeightPt = 844f;
    [Tooltip("Band height above the safe area (135 pt in the mockup minus the 34 pt home indicator)")]
    public float bandHeightPt = 101f;
    [Tooltip("Darker edge on top of the band")]
    public float edgeHeightPt = 8f;
    [Tooltip("Minimum space under the boosters (pt). Used when the device's bottom safe area is smaller "
           + "(Android usually reports 0). 34 = iPhone home indicator, as in the mockup")]
    public float minBottomInsetPt = 24f;
    [Tooltip("Space between the top of the ad banner and the boosters (pt), so a tap on a booster never lands on " +
             "the ad. Only used while the banner is on (gameplay with ads)")]
    public float bannerGapPt = 8f;

    [Header("Colors")]
    public Color bandColor = new Color32(0x3B, 0x5A, 0x8C, 0xFF);
    public Color edgeColor = new Color32(0x2C, 0x45, 0x70, 0xFF);

    private RectTransform _rect;
    private RectTransform _edge;
    private RectTransform _content;   // Area above the safe area and below the edge: the boosters live here
    private Image _image;
    private Canvas _canvas;

    /// <summary>Points to pixels: follows the width, but never grows past the height ratio (wide screens).</summary>
    public static float PixelsPerPoint(float screenWidth, float screenHeight, float designWidth, float designHeight)
    {
        return Mathf.Min(screenWidth / designWidth, screenHeight / designHeight);
    }

    /// <summary>Total band height in screen pixels, safe area included.</summary>
    public static float HeightPixels(float screenWidth, float screenHeight, float safeBottomPixels,
                                     float bandPt, float designWidth, float designHeight)
    {
        return bandPt * PixelsPerPoint(screenWidth, screenHeight, designWidth, designHeight) + safeBottomPixels;
    }

    /// <summary>Space under the boosters in screen pixels: the safe area, but never less than the minimum.</summary>
    public static float BottomInsetPixels(float safeBottomPixels, float minInsetPt, float pixelsPerPoint)
    {
        return Mathf.Max(safeBottomPixels, minInsetPt * pixelsPerPoint);
    }

    /// <summary>
    /// Space under the boosters with the ad banner on: the banner sits on the bottom of the safe area and the
    /// boosters go above it, plus a gap. Without a banner (0) it is the usual BottomInsetPixels.
    /// </summary>
    public static float BottomInsetPixels(float safeBottomPixels, float minInsetPt, float pixelsPerPoint,
                                          float bannerPixels, float bannerGapPixels)
    {
        if (bannerPixels <= 0f) return BottomInsetPixels(safeBottomPixels, minInsetPt, pixelsPerPoint);
        return safeBottomPixels + bannerPixels + Mathf.Max(0f, bannerGapPixels);
    }

    /// <summary>Space under the boosters in screen pixels for the current screen (ad banner included when it is on).</summary>
    public float BottomInsetPixelsNow
    {
        get
        {
            float ppp = PixelsPerPoint(Screen.width, Screen.height, designWidthPt, designHeightPt);
            float banner = Application.isPlaying ? AdsServices.Current.BannerReservedPixels : 0f;
            return BottomInsetPixels(Screen.safeArea.yMin, minBottomInsetPt, ppp, banner, bannerGapPt * ppp);
        }
    }

    /// <summary>Band height in screen pixels for the current screen.</summary>
    public float HeightPixelsNow =>
        HeightPixels(Screen.width, Screen.height, BottomInsetPixelsNow, bandHeightPt, designWidthPt, designHeightPt);

    /// <summary>Part of the screen height covered by the band (0..1).</summary>
    public float ScreenFraction => Screen.height > 0 ? Mathf.Clamp01(HeightPixelsNow / Screen.height) : 0f;

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        // Cheap; keeps up with rotation, editor resolution changes and safe area changes
        Refresh();
    }

    public void Refresh()
    {
        _rect ??= GetComponent<RectTransform>();
        _canvas ??= GetComponentInParent<Canvas>();
        float scale = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.rootCanvas.scaleFactor : 1f;

        // Full width, glued to the bottom
        _rect.anchorMin = new Vector2(0f, 0f);
        _rect.anchorMax = new Vector2(1f, 0f);
        _rect.pivot = new Vector2(0.5f, 0f);
        _rect.anchoredPosition = Vector2.zero;
        _rect.sizeDelta = new Vector2(0f, HeightPixelsNow / scale);

        // The band's own fill. It also catches taps, so they never reach the board
        _image ??= GetComponent<Image>();
        _image.color = bandColor;

        EnsureEdge();
        float ppp = PixelsPerPoint(Screen.width, Screen.height, designWidthPt, designHeightPt);
        _edge.sizeDelta = new Vector2(0f, edgeHeightPt * ppp / scale);

        EnsureContent();
        _content.offsetMin = new Vector2(0f, BottomInsetPixelsNow / scale);
        _content.offsetMax = new Vector2(0f, -edgeHeightPt * ppp / scale);
    }

    private void EnsureContent()
    {
        if (_content != null) return;

        Transform found = transform.Find("Content");
        if (found == null)
        {
            var go = new GameObject("Content", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            found = go.transform;
        }

        _content = (RectTransform)found;
        _content.anchorMin = Vector2.zero;
        _content.anchorMax = Vector2.one;
        _content.pivot = new Vector2(0.5f, 0.5f);
    }

    private void EnsureEdge()
    {
        if (_edge != null) return;

        Transform found = transform.Find("Edge");
        if (found == null)
        {
            var go = new GameObject("Edge", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            found = go.transform;
        }

        _edge = (RectTransform)found;
        _edge.anchorMin = new Vector2(0f, 1f);
        _edge.anchorMax = new Vector2(1f, 1f);
        _edge.pivot = new Vector2(0.5f, 1f);
        _edge.anchoredPosition = Vector2.zero;
        _edge.SetAsFirstSibling();

        Image edgeImage = _edge.GetComponent<Image>();
        edgeImage.color = edgeColor;
        edgeImage.raycastTarget = false;
    }
}
