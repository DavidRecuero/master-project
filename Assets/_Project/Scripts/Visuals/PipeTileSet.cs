using TMPro;
using UnityEngine;

/// <summary>
/// Sprites and tuning for drawing pipes, exits, inlet counters and the board panel.
/// Designer-tunable, like ItemPalette and BoosterDefinition.
/// </summary>
[CreateAssetMenu(fileName = "PipeTileSet", menuName = "Game/Pipe Tile Set")]
public class PipeTileSet : ScriptableObject
{
    [Header("Tube pieces (1 cell, PPU 256)")]
    public Sprite straightVertical;
    public Sprite straightHorizontal;
    public Sprite cornerUpRight;
    public Sprite cornerUpLeft;
    public Sprite cornerDownRight;
    public Sprite cornerDownLeft;
    [Tooltip("Tiny overlap between neighbouring pieces to hide hairline seams")]
    public float pieceOverlapScale = 1.004f;

    [Header("Mouths (inlet and outlet)")]
    public Sprite mouthHorizontal;
    public Sprite mouthVertical;
    [Tooltip("Moves the outlet mouth back into the tube, in cells. 0.09 makes its lower edge touch the top of the exit platform.")]
    public float outletMouthInset = 0.09f;

    [Header("Glass (over the items inside the tube)")]
    [Tooltip("Thin glass drawn over each tube piece, above the items and below the mouths, so the items inside read as \"behind glass\" and only the one on the exit platform looks tappable. Same shape as the tube pieces. Empty: no glass.")]
    public Sprite glassStraightVertical;
    public Sprite glassStraightHorizontal;
    public Sprite glassCornerUpRight;
    public Sprite glassCornerUpLeft;
    public Sprite glassCornerDownRight;
    public Sprite glassCornerDownLeft;

    [Header("Exit platform")]
    public Sprite platformActive;
    public Sprite platformOff;
    [Tooltip("Active platform with the stripes moving, one stripe period (Platform_Active_Anim). Empty: platformActive stays still")]
    public Sprite[] platformActiveFrames;
    [Tooltip("Frames per second of the moving stripes. 16 frames at 20 fps = one stripe every 0.8 s")]
    public float platformFramesPerSecond = 20f;

    [Header("Inlet counter")]
    public Sprite counterPlate;
    public Sprite counterPost;
    [Tooltip("Distance from the inlet mouth to the centre of the post / plate, in cells")]
    public float counterPostDistance = 0.19f;
    public float counterPlateDistance = 0.48f;
    [Tooltip("Minimum gap between the counter plate and the board panel edge, in world units. A plate that would go past it is pushed inside.")]
    public float counterEdgeMargin = 0.05f;
    public TMP_FontAsset counterFont;
    public float counterFontSize = 2.6f;
    public Color counterTextColor = new Color32(0x22, 0x30, 0x4A, 0xFF);
    [Tooltip("Hide the counter when no items are waiting")]
    public bool hideCounterWhenEmpty = true;

    [Header("Selection flash")]
    [Tooltip("Colour the whole tube turns to when the player takes an item from the pipe. Alpha = strength (0 = no flash)")]
    public Color flashColor = new Color32(0xFA, 0xC7, 0x75, 0xFF);
    [Tooltip("Seconds the tube takes to fade back to its own colour")]
    public float flashDuration = 0.4f;

    [Header("Depth")]
    [Tooltip("Each layer below the top one is tinted this much darker")]
    [Range(0f, 0.2f)] public float depthTintStep = 0.05f;
    public Color shadowColor = new Color(0.13f, 0.19f, 0.29f, 0.35f);
    [Tooltip("Shadow offset in world units (right, down)")]
    public Vector2 shadowOffset = new Vector2(0.04f, -0.075f);

    [Header("Board panel (9-slice)")]
    public Sprite boardPanel;
    [Tooltip("Extra space around the cells, in cells")]
    public float panelSidePadding = 0.08f;
    public float panelTopPadding = 0.85f;    // Room for the inlet counters
    public float panelBottomPadding = 0.12f;
    [Tooltip("Height of the shadow baked under the panel sprite, in world units (28 px / 256)")]
    public float panelShadowHeight = 0.111f;

    public Sprite GetPiece(PipePieceType type)
    {
        switch (type)
        {
            case PipePieceType.StraightVertical: return straightVertical;
            case PipePieceType.StraightHorizontal: return straightHorizontal;
            case PipePieceType.CornerUpRight: return cornerUpRight;
            case PipePieceType.CornerUpLeft: return cornerUpLeft;
            case PipePieceType.CornerDownRight: return cornerDownRight;
            default: return cornerDownLeft;
        }
    }

    /// <summary>Glass sprite for that tube piece, or null if the tile set has no glass.</summary>
    public Sprite GetGlass(PipePieceType type)
    {
        switch (type)
        {
            case PipePieceType.StraightVertical: return glassStraightVertical;
            case PipePieceType.StraightHorizontal: return glassStraightHorizontal;
            case PipePieceType.CornerUpRight: return glassCornerUpRight;
            case PipePieceType.CornerUpLeft: return glassCornerUpLeft;
            case PipePieceType.CornerDownRight: return glassCornerDownRight;
            default: return glassCornerDownLeft;
        }
    }

    public Sprite GetMouth(bool horizontalBar) => horizontalBar ? mouthHorizontal : mouthVertical;

    /// <summary>Tint for a tube that sits `depth` layers below the top layer (0 = top, untinted).</summary>
    public Color DepthTint(int depth)
    {
        float b = Mathf.Clamp01(1f - depthTintStep * Mathf.Max(0, depth));
        return new Color(b, b, b, 1f);
    }
}
