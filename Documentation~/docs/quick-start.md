# Quick Start

## Render a Grid

1. Add `GridRenderer` to an orthographic camera.
2. Configure `GridSettings` (cell size, origin, bounds, major interval).
3. Enter Play Mode - the shader-based grid renders automatically.

## Add Highlights

1. Add `GridHighlightRenderer` to the same camera.
2. Create a layer with a `GridHighlightStyle`.
3. Set cells on that layer.

```csharp
using UnityEngine;
using MUD.Modules.Grids;

public sealed class GridExample : MonoBehaviour
{
    [SerializeField] private GridRenderer gridRenderer;
    [SerializeField] private GridHighlightRenderer highlightRenderer;

    private void Awake()
    {
        if (gridRenderer == null) gridRenderer = GetComponent<GridRenderer>();
        if (highlightRenderer == null) highlightRenderer = GetComponent<GridHighlightRenderer>();

        GridSettings s = gridRenderer.Settings;
        s.boundsMode = GridBoundsMode.Finite;
        s.minCell = new Vector2Int(-5, -4);
        s.sizeInCells = new Vector2Int(10, 8);
        s.cellSizeX = 1f;
        s.cellSizeY = 1f;
        s.origin = Vector2.zero;
        s.majorLineEvery = 5;
        s.minimumCellPixelSize = 4f;
        s.Validate();
        gridRenderer.SetSettings(s);

        highlightRenderer.CreateLayer("Selection", new GridHighlightStyle
        {
            fillColor = new Color(0.2f, 0.65f, 1f, 0.25f),
            outlineColor = new Color(0.2f, 0.65f, 1f, 1f),
            outlineWidth = 2f
        });
        highlightRenderer.SetCells("Selection", new[]
        {
            new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1)
        });
    }
}
```

## Use Coordinates Standalone

`GridCoordinates` can be used without rendering components:

```csharp
var coords = new GridCoordinates(
    origin: Vector2.zero,
    cellSize: new Vector2(1f, 1f),
    hasBounds: true,
    bounds: GridBounds.FromMinSize(Vector2Int.zero, new Vector2Int(10, 10)));

Vector2Int cell = coords.WorldToCell(worldPosition);
bool inside = coords.TryWorldToCell(worldPosition, out Vector2Int hitCell);
```
