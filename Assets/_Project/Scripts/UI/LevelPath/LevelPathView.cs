using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

/// <summary>
/// Level path of the main menu: the current level (the one Play starts) at the bottom, gently breathing, and the
/// next levels above it, joined by a glass pipe that runs from the current level up to the top edge of the screen.
/// Hard and very hard levels carry a label; Normal ones show nothing. The game title takes the slot above the last
/// level, over the pipe.
/// It fills the space the menu gives it (LayoutElement) and spreads the nodes to fit any screen height.
/// </summary>
public class LevelPathView : MonoBehaviour
{
    [Header("Parts")]
    [Tooltip("Bottom to top. The first one is the current level and has its own look in the prefab.")]
    [SerializeField] private LevelPathNodeView[] nodes;
    [Tooltip("The pipe. It starts at the current level and goes past the top of this area (behind the top bar).")]
    [SerializeField] private RectTransform connector;
    [Tooltip("Soft glow behind the current level")]
    [SerializeField] private Image currentGlow;
    [Tooltip("Game title, placed one slot above the last level (optional)")]
    [SerializeField] private RectTransform title;

    [Header("Layout (canvas units)")]
    [Tooltip("Centre of the current level, from the bottom of the area")]
    public float firstNodeY = 230f;
    public float preferredSpacing = 450f;
    [Tooltip("Short screens bring the nodes closer, down to this")]
    public float minSpacing = 330f;
    [Tooltip("Room left between the top node and the top of the area")]
    public float topMargin = 200f;
    public float connectorWidth = 150f;
    [Tooltip("How far the pipe goes above the area, to reach the top edge of the screen")]
    public float connectorOverflow = 1500f;

    [Header("Current level")]
    [Tooltip("Seconds of one breath")]
    public float pulsePeriod = 1.6f;
    [Tooltip("Extra scale at the top of the breath")]
    public float pulseScale = 0.05f;
    [Tooltip("Glow alpha at rest and at the top of the breath")]
    public Vector2 glowAlpha = new Vector2(0.35f, 0.75f);

    [Header("Difficulty labels")]
    [SerializeField] private LocalizedString hardText = new LocalizedString();
    [SerializeField] private LocalizedString veryHardText = new LocalizedString();
    public Color hardColor = new Color32(0xE5, 0x48, 0x4D, 0xFF);
    public Color veryHardColor = new Color32(0x8E, 0x5B, 0xD9, 0xFF);

    private float _laidOutHeight = -1f;

    public int CurrentLevel { get; private set; }
    public int NodeCount => nodes != null ? nodes.Length : 0;

    /// <summary>Shows the path from this level. difficultyOf = difficulty of a player level (null = all Normal).</summary>
    public void Show(int currentLevel, Func<int, LevelDifficulty> difficultyOf)
    {
        int[] levels = LevelPathLayout.Levels(currentLevel, NodeCount);
        CurrentLevel = levels.Length > 0 ? levels[0] : Mathf.Max(1, currentLevel);

        for (int i = 0; i < levels.Length; i++)
        {
            if (nodes[i] == null) continue;
            LevelDifficulty difficulty = difficultyOf != null ? difficultyOf(levels[i]) : LevelDifficulty.Normal;
            nodes[i].Show(levels[i], difficulty, LabelOf(difficulty), ColorOf(difficulty));
        }

        Layout();
    }

    public LocalizedString LabelOf(LevelDifficulty difficulty)
    {
        switch (difficulty)
        {
            case LevelDifficulty.Hard: return hardText;
            case LevelDifficulty.VeryHard: return veryHardText;
            default: return null;
        }
    }

    public Color ColorOf(LevelDifficulty difficulty) => difficulty == LevelDifficulty.VeryHard ? veryHardColor : hardColor;

    private void OnEnable()
    {
        _laidOutHeight = -1f;
        Layout();
    }

    // The menu layout can change the height after Show (first frame, safe area)
    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled) Layout();
    }

    private void Update()
    {
        float height = ((RectTransform)transform).rect.height;
        if (!Mathf.Approximately(height, _laidOutHeight)) Layout();

        Breathe(LevelPathLayout.Pulse(Time.unscaledTime, pulsePeriod));
    }

    private void OnDisable() => Breathe(0f);

    /// <summary>Places the nodes and the pipe for the current height of the area.</summary>
    public void Layout()
    {
        float height = ((RectTransform)transform).rect.height;
        _laidOutHeight = height;
        if (nodes == null || nodes.Length == 0) return;

        int slots = nodes.Length + (title != null ? 1 : 0);
        float spacing = LevelPathLayout.Spacing(height, firstNodeY, topMargin, slots, preferredSpacing, minSpacing);
        for (int i = 0; i < nodes.Length; i++)
        {
            if (nodes[i] == null) continue;
            Place(nodes[i].Rect, LevelPathLayout.NodeY(i, firstNodeY, spacing));
        }
        if (title != null) Place(title, LevelPathLayout.NodeY(nodes.Length, firstNodeY, spacing));

        if (connector != null)
        {
            connector.anchorMin = new Vector2(0.5f, 0f);
            connector.anchorMax = new Vector2(0.5f, 1f);
            connector.offsetMin = new Vector2(-connectorWidth * 0.5f, firstNodeY);
            connector.offsetMax = new Vector2(connectorWidth * 0.5f, connectorOverflow);
        }
    }

    private static void Place(RectTransform rt, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, y);
    }

    // pulse = 0 at rest, 1 at the top of the breath
    private void Breathe(float pulse)
    {
        if (nodes != null && nodes.Length > 0 && nodes[0] != null)
        {
            float s = 1f + pulseScale * pulse;
            nodes[0].transform.localScale = new Vector3(s, s, 1f);
        }

        if (currentGlow != null)
        {
            Color c = currentGlow.color;
            c.a = Mathf.Lerp(glowAlpha.x, glowAlpha.y, pulse);
            currentGlow.color = c;
        }
    }
}
