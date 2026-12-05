using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Draws one pipe: tube pieces (with their shadow and the glass over the items), inlet and outlet mouths, the exit platform and the
/// inlet counter with the number of elements still waiting in the queue, plus the flash of the whole tube when the
/// player takes an item from this pipe.
/// Dumb view: it only reads the Pipe it was built for; PipeBoardRenderer tells it when to refresh.
/// </summary>
public class PipeView : MonoBehaviour
{
    private Pipe pipe;
    private PipeTileSet tileSet;

    private SpriteRenderer platformRenderer;
    private PlatformStripesFx platformFx;
    private GameObject counterRoot;
    private TextMeshPro counterText;
    private PipeFlashFx flash;

    public Pipe Pipe => pipe;

    /// <summary>Elements waiting in the queue that are not on the board yet.</summary>
    public static int WaitingCount(Pipe pipe)
    {
        if (pipe == null || pipe.itemsQueue == null) return 0;
        int onBoard = pipe.activeItems != null ? pipe.activeItems.Count : 0;
        return Mathf.Max(0, pipe.itemsQueue.Count - onBoard);
    }

    /// <summary>The exit platform is lit while the pipe still has something on its path.</summary>
    public static bool IsPlatformActive(Pipe pipe)
    {
        return pipe != null && pipe.activeItems != null && pipe.activeItems.Count > 0;
    }

    /// <summary>
    /// Moves a rect of the given size the least possible so it fits inside bounds (shrunk by margin).
    /// On an axis where it can't fit, it is centred on the bounds.
    /// </summary>
    public static Vector3 KeepInside(Vector3 center, Vector2 size, Rect bounds, float margin)
    {
        return new Vector3(
            ClampAxis(center.x, size.x * 0.5f, bounds.xMin + margin, bounds.xMax - margin),
            ClampAxis(center.y, size.y * 0.5f, bounds.yMin + margin, bounds.yMax - margin),
            center.z);
    }

    private static float ClampAxis(float value, float halfSize, float min, float max)
    {
        float low = min + halfSize;
        float high = max - halfSize;
        return low > high ? (min + max) * 0.5f : Mathf.Clamp(value, low, high);
    }

    /// <summary>
    /// Where the counter post goes (cells from the mouth, outwards) when the plate ended up plateDistance from it:
    /// the post keeps its gap to the plate. Negative = it would be inside the tube, so it is not drawn.
    /// </summary>
    public static float PostDistance(float plateDistance, float defaultPlateDistance, float defaultPostDistance)
    {
        return plateDistance - (defaultPlateDistance - defaultPostDistance);
    }

    /// <param name="depth">How many layers this pipe is below the top layer (0 = top).</param>
    /// <param name="counterBounds">Area the inlet counter must stay inside (the board panel face). Null = no limit.</param>
    public void Build(Pipe targetPipe, PipeTileSet set, Func<Vector2Int, Vector3> gridToWorld, int depth, Rect? counterBounds = null)
    {
        pipe = targetPipe;
        tileSet = set;
        if (pipe == null || !pipe.HasPath || tileSet == null) return;

        List<Vector2Int> path = pipe.path;
        int layer = pipe.layer;

        if (PipePieceResolver.HasTube(path))
        {
            // Tube + its shadow (the shadow only shows over lower layers and the panel)
            Color tint = tileSet.DepthTint(depth);
            Vector3 shadowOffset = new Vector3(tileSet.shadowOffset.x, tileSet.shadowOffset.y, 0f);

            var tubes = new List<SpriteRenderer>();
            foreach (PipePiece piece in PipePieceResolver.ResolvePieces(path))
            {
                Sprite sprite = tileSet.GetPiece(piece.Type);
                Vector3 pos = gridToWorld(piece.Cell);

                CreateRenderer($"Shadow_{piece.Cell.x}_{piece.Cell.y}", sprite, pos + shadowOffset,
                    BoardSortingOrder.For(layer, BoardSortingOrder.Shadow), tileSet.shadowColor, tileSet.pieceOverlapScale);
                tubes.Add(CreateRenderer($"Tube_{piece.Cell.x}_{piece.Cell.y}", sprite, pos,
                    BoardSortingOrder.For(layer, BoardSortingOrder.Tube), tint, tileSet.pieceOverlapScale));

                // Glass over the items in this piece. Scale 1 (no overlap): the glass is see-through,
                // so overlapping pieces would draw a brighter line at every joint.
                Sprite glass = tileSet.GetGlass(piece.Type);
                if (glass != null)
                    CreateRenderer($"Glass_{piece.Cell.x}_{piece.Cell.y}", glass, pos,
                        BoardSortingOrder.For(layer, BoardSortingOrder.Glass), Color.white, 1f);
            }

            PipeMouth inlet = PipePieceResolver.InletMouth(path);
            PipeMouth outlet = PipePieceResolver.OutletMouth(path);
            CreateMouth(inlet, gridToWorld, layer, 0f);
            // The outlet mouth is pulled back into the last tube cell so it never overlaps the platform
            CreateMouth(outlet, gridToWorld, layer, tileSet.outletMouthInset);
            CreateCounter(inlet, gridToWorld, layer, counterBounds);

            flash = gameObject.AddComponent<PipeFlashFx>();
            flash.Initialize(tubes, tileSet.flashColor, tileSet.flashDuration);
        }

        // Exit platform
        platformRenderer = CreateRenderer("Platform", tileSet.platformActive, gridToWorld(pipe.ExitPosition),
            BoardSortingOrder.For(layer, BoardSortingOrder.Platform), Color.white, 1f);

        // Moving stripes while there is something to collect (only if the tile set has the frames)
        if (tileSet.platformActiveFrames != null && tileSet.platformActiveFrames.Length > 0)
        {
            platformFx = platformRenderer.gameObject.AddComponent<PlatformStripesFx>();
            platformFx.Initialize(platformRenderer, tileSet.platformActiveFrames, tileSet.platformFramesPerSecond);
        }

        Refresh();
    }

    /// <summary>Flashes the whole tube (restarts the flash if it was still fading).</summary>
    public void PlayFlash()
    {
        if (flash != null) flash.Play();
    }

    /// <summary>Updates the platform state and the counter from the pipe's current data.</summary>
    public void Refresh()
    {
        if (pipe == null || tileSet == null) return;

        if (platformRenderer != null)
        {
            bool active = IsPlatformActive(pipe);
            platformRenderer.sprite = active ? tileSet.platformActive : tileSet.platformOff;
            if (platformFx != null) platformFx.SetPlaying(active);
        }

        if (counterRoot != null)
        {
            int waiting = WaitingCount(pipe);
            counterRoot.SetActive(waiting > 0 || !tileSet.hideCounterWhenEmpty);
            if (counterText != null) counterText.text = "+" + waiting;
        }
    }

    /// <param name="inset">How far the mouth is moved from the shared edge towards the tube, in cells.</param>
    private void CreateMouth(PipeMouth mouth, Func<Vector2Int, Vector3> gridToWorld, int layer, float inset)
    {
        Vector3 inside = gridToWorld(mouth.Inside);
        Vector3 outside = gridToWorld(mouth.Outside);
        Vector3 pos = (inside + outside) * 0.5f + (inside - outside) * inset;
        CreateRenderer("Mouth", tileSet.GetMouth(mouth.IsHorizontalBar), pos,
            BoardSortingOrder.For(layer, BoardSortingOrder.Mouth), Color.white, 1f);
    }

    private void CreateCounter(PipeMouth inlet, Func<Vector2Int, Vector3> gridToWorld, int layer, Rect? bounds)
    {
        if (tileSet.counterPlate == null) return;

        Vector3 inside = gridToWorld(inlet.Inside);
        Vector3 outside = gridToWorld(inlet.Outside);
        Vector3 mouthPos = (inside + outside) * 0.5f;
        Vector3 outward = outside - inside; // One cell long, pointing away from the tube

        counterRoot = new GameObject("InletCounter");
        counterRoot.transform.SetParent(transform, false);
        counterRoot.transform.position = mouthPos;

        // The plate points out of the inlet. On a side inlet of a wide board that can leave the screen,
        // so it is pushed back inside the panel (over the start of the tube) just as much as needed.
        Vector3 platePos = mouthPos + outward * tileSet.counterPlateDistance;
        if (bounds.HasValue)
            platePos = KeepInside(platePos, tileSet.counterPlate.bounds.size, bounds.Value, tileSet.counterEdgeMargin);

        // The post slides back with the plate; once it would go into the tube it is dropped
        float postDistance = PostDistance(Vector3.Dot(platePos - mouthPos, outward) / outward.sqrMagnitude, tileSet.counterPlateDistance, tileSet.counterPostDistance);
        if (tileSet.counterPost != null && postDistance >= 0f)
        {
            SpriteRenderer post = CreateRenderer("Post", tileSet.counterPost, mouthPos + outward * postDistance,
                BoardSortingOrder.For(layer, BoardSortingOrder.Counter), Color.white, 1f, counterRoot.transform);
            if (!inlet.IsHorizontalBar) post.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // Horizontal flow
        }

        CreateRenderer("Plate", tileSet.counterPlate, platePos,
            BoardSortingOrder.For(layer, BoardSortingOrder.Counter), Color.white, 1f, counterRoot.transform);

        GameObject textObj = new GameObject("Count");
        textObj.transform.SetParent(counterRoot.transform, false);

        counterText = textObj.AddComponent<TextMeshPro>(); // Swaps the Transform for a RectTransform
        counterText.rectTransform.position = platePos;
        if (tileSet.counterFont != null) counterText.font = tileSet.counterFont;
        counterText.fontSize = tileSet.counterFontSize;
        counterText.fontStyle = FontStyles.Bold;
        counterText.color = tileSet.counterTextColor;
        counterText.alignment = TextAlignmentOptions.Center;
        counterText.rectTransform.sizeDelta = new Vector2(0.8f, 0.4f);

        Renderer textRenderer = textObj.GetComponent<Renderer>();
        if (textRenderer != null) textRenderer.sortingOrder = BoardSortingOrder.For(layer, BoardSortingOrder.CounterText);
    }

    private SpriteRenderer CreateRenderer(string objName, Sprite sprite, Vector3 position, int order, Color color, float scale, Transform parent = null)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent != null ? parent : transform, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }
}
