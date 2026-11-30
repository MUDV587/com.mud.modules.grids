# 快速开始

## 渲染网格

1. 在正交相机上添加 `GridRenderer`。
2. 配置 `GridSettings`（cell size、origin、bounds、major interval）。
3. 进入 Play Mode，基于 Shader 的网格会自动渲染。

## 添加高亮

1. 在同一个相机上添加 `GridHighlightRenderer`。
2. 使用 `GridHighlightStyle` 创建一个 layer。
3. 为该 layer 设置 cells。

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

## 独立使用坐标系统

`GridCoordinates` 可以不依赖渲染组件单独使用：

```csharp
var coords = new GridCoordinates(
    origin: Vector2.zero,
    cellSize: new Vector2(1f, 1f),
    hasBounds: true,
    bounds: GridBounds.FromMinSize(Vector2Int.zero, new Vector2Int(10, 10)));

Vector2Int cell = coords.WorldToCell(worldPosition);
bool inside = coords.TryWorldToCell(worldPosition, out Vector2Int hitCell);
```
