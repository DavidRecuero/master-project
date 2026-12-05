using UnityEngine;

/// <summary>
/// Paints the scene background: a seamless tile (Background_Tile) that always fills the camera view,
/// whatever the level size or screen ratio. Also sets the camera clear colour to the same base tone,
/// so nothing dark can flash at the edges.
/// Optionally the pattern drifts in a loop (main menu): it moves less than one tile and wraps, so it never jumps.
/// Put it on an empty GameObject at the root of the scene.
/// </summary>
[ExecuteAlways]
public class BackgroundView : MonoBehaviour
{
    public Sprite tileSprite;
    public Color baseColor = new Color32(0xE3, 0xEE, 0xF6, 0xFF);
    [Tooltip("Behind everything, the board panel is -50")]
    public int sortingOrder = -100;
    [Tooltip("Extra world units drawn around the view")]
    public float overscan = 1f;
    public Camera targetCamera;
    [Tooltip("Drift of the pattern in tiles per second (0 = still). Only while playing, in unscaled time.")]
    public Vector2 scrollSpeed = Vector2.zero;

    private SpriteRenderer _renderer;

    /// <summary>Size the tiled sprite needs to cover an orthographic view, plus overscan on every side.</summary>
    public static Vector2 CoverSize(float orthographicSize, float aspect, float overscan)
    {
        float height = orthographicSize * 2f + overscan * 2f;
        float width = orthographicSize * 2f * aspect + overscan * 2f;
        return new Vector2(width, height);
    }

    /// <summary>
    /// How far the pattern has drifted at that time, always within one tile (it wraps every tile, which looks the
    /// same because the tile is seamless).
    /// </summary>
    public static Vector2 ScrollOffset(Vector2 tilesPerSecond, float time, Vector2 tileSize)
    {
        return new Vector2(
            Mathf.Repeat(tilesPerSecond.x * time, 1f) * tileSize.x,
            Mathf.Repeat(tilesPerSecond.y * time, 1f) * tileSize.y);
    }

    private void OnEnable()
    {
        EnsureRenderer();
        Fit();
    }

    private void LateUpdate()
    {
        Fit();
    }

    private void EnsureRenderer()
    {
        if (_renderer != null) return;

        Transform found = transform.Find("BackgroundTiles");
        if (found == null)
        {
            var go = new GameObject("BackgroundTiles");
            go.transform.SetParent(transform, false);
            found = go.transform;
        }

        _renderer = found.GetComponent<SpriteRenderer>();
        if (_renderer == null) _renderer = found.gameObject.AddComponent<SpriteRenderer>();
    }

    private void Fit()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = baseColor;

        EnsureRenderer();
        _renderer.sprite = tileSprite;
        _renderer.enabled = tileSprite != null;
        _renderer.drawMode = SpriteDrawMode.Tiled;
        _renderer.tileMode = SpriteTileMode.Continuous;
        _renderer.sortingOrder = sortingOrder;
        _renderer.size = CoverSize(cam.orthographicSize, cam.aspect, overscan);

        // Follow the camera, snapped to the tile so the pattern stays put between levels
        Vector3 c = cam.transform.position;
        Vector2 tile = tileSprite != null ? (Vector2)tileSprite.bounds.size : Vector2.one;
        float x = Mathf.Round(c.x / tile.x) * tile.x;
        float y = Mathf.Round(c.y / tile.y) * tile.y;

        // Drift, centred on the snapped spot (-half a tile to +half a tile). With the snapping (another half tile at
        // most) it never moves more than the extra tile drawn around the view below, so no edge shows
        Vector2 drift = Application.isPlaying && scrollSpeed != Vector2.zero
            ? ScrollOffset(scrollSpeed, Time.unscaledTime, tile) - tile * 0.5f
            : Vector2.zero;

        _renderer.transform.position = new Vector3(x + drift.x, y + drift.y, 0f);
        _renderer.size += tile * 2f;   // Covers the snapping offset and the drift
    }
}
