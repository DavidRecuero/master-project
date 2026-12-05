using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

/// <summary>
/// One level of the level path: its number and, for hard levels, the difficulty label under it.
/// Dumb view: LevelPathView tells it what to show. Its look (current or next level) lives in the prefab.
/// </summary>
public class LevelPathNodeView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI numberText;
    [Tooltip("Label root, hidden on Normal levels")]
    [SerializeField] private GameObject labelRoot;
    [Tooltip("Coloured face of the label")]
    [SerializeField] private Image tagFace;
    [Tooltip("LocalizeStringEvent on the label text. Leave its String Reference empty: the path sets it.")]
    [SerializeField] private LocalizeStringEvent tagLabel;

    public int Level { get; private set; }
    public LevelDifficulty Difficulty { get; private set; }

    public RectTransform Rect => (RectTransform)transform;

    /// <param name="labelText">Text of the label (ignored for Normal).</param>
    public void Show(int level, LevelDifficulty difficulty, LocalizedString labelText, Color labelColor)
    {
        Level = level;
        Difficulty = difficulty;

        if (numberText != null) numberText.text = level.ToString();

        bool hasLabel = LevelDifficulties.HasLabel(difficulty);
        if (labelRoot != null) labelRoot.SetActive(hasLabel);
        if (!hasLabel) return;

        if (tagFace != null) tagFace.color = labelColor;
        if (tagLabel != null && labelText != null && !labelText.IsEmpty && !ReferenceEquals(tagLabel.StringReference, labelText))
            tagLabel.StringReference = labelText;
    }
}
