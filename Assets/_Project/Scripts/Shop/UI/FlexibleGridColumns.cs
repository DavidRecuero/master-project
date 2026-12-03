using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A GridLayoutGroup with a fixed number of columns that share the available width (Unity's grid only takes a
/// fixed cell size). The shop uses it for the coin packs: 3 per row, in the wide menu page and in the narrower popup.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(GridLayoutGroup))]
public class FlexibleGridColumns : MonoBehaviour
{
    [Min(1)]
    [SerializeField] private int columns = 3;
    [SerializeField] private float cellHeight = 360f;

    private GridLayoutGroup _grid;

    private void OnEnable() => Fit();

    private void OnRectTransformDimensionsChange() => Fit();

    private void Fit()
    {
        if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
        if (_grid == null) return;

        float width = ((RectTransform)transform).rect.width;
        float cell = (width - _grid.padding.horizontal - _grid.spacing.x * (columns - 1)) / columns;
        if (cell <= 0f) return;

        var size = new Vector2(cell, cellHeight);
        if (_grid.cellSize != size) _grid.cellSize = size;
        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = columns;
    }
}
