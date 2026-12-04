# MUD Grids

**English** | [简体中文](./README.zh-CN.md)

Runtime grid rendering, coordinate conversion, and highlight module for orthogonal XY grids in Unity URP.

## Features

- **Grid Rendering** - Shader-based minor/major/boundary grid lines for orthogonal XY grids, with finite/infinite bounds and runtime visibility/origin/cell-size controls.
- **Coordinate Conversion** - `GridCoordinates` for world/cell/screen conversion, optional `GridBounds` constraints, clamped cells, and cell/world bounds.
- **Highlight Layers** - Mask-based `GridHighlightRenderer` with merged adjacent cells, per-layer styles, screen-pixel outlines, and layer query/management APIs.
- **Style Control** - Independent fill/outline toggles, outline width, opacity, dashed outlines, dash offset/gap/length, and animated CW/CCW flow.
- **LOD Fade** - Minor/major grid lines fade smoothly by cell screen-pixel size using `GridSettings.minimumCellPixelSize`.
- **Samples** - Single-scene demo with feature pages, parameter panel, and a simple 2D camera controller.

## Preview

### Grid Rendering

![Grid Rendering](Documentation~/docs/images/demo-rendering.png)

### Highlights

![Highlights](Documentation~/docs/images/demo-highlights.png)

### Dash Outline

![Dash Outline](Documentation~/docs/images/demo-dash-outline.png)

## Requirements

- Unity **2022.3 LTS** or newer.
- **Universal Render Pipeline (URP)**. The package shaders target `UniversalPipeline` (`com.unity.render-pipelines.universal` 14.0.0+).

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.grids.git#v0.1.0
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.grids": "https://github.com/MUDV587/com.mud.modules.grids.git#v0.1.0"
```

## Quick Start

Add a `GridRenderer` and `GridHighlightRenderer` to an orthographic camera:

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
        gridRenderer.ShowBoundary = true;

        highlightRenderer.CreateLayer("Selection", new GridHighlightStyle
        {
            fillEnabled = true,
            fillColor = new Color(0.2f, 0.65f, 1f, 0.25f),
            outlineEnabled = true,
            outlineColor = new Color(0.2f, 0.65f, 1f, 1f),
            outlineWidth = 2f, // screen pixels
            outlineDashEnabled = true,
            outlineDashLength = 6f,
            outlineDashGap = 4f,
            outlineDashAnimate = true,
            outlineDashSpeed = 12f,
            outlineDashClockwise = true
        });
        highlightRenderer.SetCells("Selection", new[]
        {
            new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1)
        });
    }
}
```

## Standalone Coordinate System

`GridCoordinates` can be used independently (no renderer required):

```csharp
var coords = new GridCoordinates(
    origin: Vector2.zero,
    cellSize: new Vector2(1f, 1f),
    hasBounds: true,
    bounds: GridBounds.FromMinSize(Vector2Int.zero, new Vector2Int(10, 10)));

Vector2Int cell = coords.WorldToCell(worldPosition);
Vector3 center = coords.GetCellCenterWorld(cell);
bool inside = coords.TryWorldToCell(worldPosition, out Vector2Int hitCell);
```

`GridCoordinateSystem` is kept as an obsolete compatibility alias; prefer `GridCoordinates`.

## Behavior Notes

- **Shader boundary**: Grid boundary is rendered by the grid shader. Control it with `GridRenderer.ShowBoundary` and `GridSettings.boundaryColor/boundaryLineWidth`.
- **Highlight outline width**: `GridHighlightStyle.outlineWidth` is in **screen pixels**. Old serialized small world-unit values may appear very thin.
- **LOD fade**: `minimumCellPixelSize` controls when minor/major lines fade out as cells become small. `maximumCellPixelSize` is currently reserved.
- **Bounds**: `GridBounds` uses a half-open interval `[Min, MaxExclusive)`. `GridSettings.GetBounds()` and `CreateCoordinates()` provide convenient bridges.
- **Infinite highlights**: Infinite mode uses a visible-window mask with padding; selected cells outside the window remain in layer data but are not drawn.
- **Dashed animation**: Dashed outline animation uses edge-direction mapping (Scheme A). CW/CCW direction is correct, but complex merged concave outlines may show minor phase jumps.

## Samples

Import **Grid Demos** from Package Manager and open `GridDemo.unity`. The single-scene demo includes pages:

- **Quick Start** - Minimal GridRenderer + highlight setup.
- **Grid Rendering** - Minor/major/boundary lines, bounds modes, cell size, origin, boundary toggle.
- **Bounds & Coordinates** - Screen-to-cell hover, bounds checks, world center/bounds display.
- **Bounds Edit** - Drag 4 edges / 4 corners to resize finite bounds, with UGUI handles and cursor feedback.
- **Highlights** - Hover/selection/static layers, range selection, layer query APIs, finite/infinite toggle.
- **LOD Fade** - Zoom LOD/fade with `minimumCellPixelSize` presets.
- **Style Showcase** - Fill/outline toggles, outline width, opacity, color presets.
- **Dash Outline** - Dashed/animated outlines, dash/gap/offset/speed/CW-CCW controls.
- **Outline Modes** - `MaskLocal / Sdf / GeometryArcLength` rendering mode comparison.

## Documentation

- **English documentation**: [https://mudv587.github.io/com.mud.modules.grids/](https://mudv587.github.io/com.mud.modules.grids/)
- **中文文档**: [https://mudv587.github.io/com.mud.modules.grids/zh/](https://mudv587.github.io/com.mud.modules.grids/zh/)
- **Changelog**: [CHANGELOG.md](./CHANGELOG.md)

## License

MIT. See [LICENSE](./LICENSE).
