# MUD Grids

**English** | [简体中文](./README.zh-CN.md)

Runtime grid rendering for Unity's `Grid` component in URP. Draws the grid of any `GridLayout` - Rectangle, Isometric, Isometric Z as Y and Hexagon - on any plane or axis, with an optional finite range.

## Features

- **Unity Grid driven** - reads `cellSize`, `cellGap`, `cellLayout`, `cellSwizzle` and the Grid transform directly; no parallel configuration to keep in sync.
- **Any plane / axis** - the grid is drawn on the plane spanned by the Grid's cell axes, so XY, XZ, YZ, rotated or skewed grids all work.
- **Orthographic and perspective cameras** - the drawn quad is built by intersecting the camera view with the grid plane.
- **Optional finite range** - add `GridBounds` to draw only a half-open cell rectangle; without it the grid is infinite.
- **Optional bounds outline** - `GridBoundsRenderer` draws the bounds outline with a dedicated unlit shader.
- **Pixel-based fade** - cells shrink with zoom and fade out smoothly by their screen-pixel size; there is no LOD layer switching.
- **Style control** - separate colors and pixel widths for grid lines, axes and boundary, optional depth testing.

## Requirements

- Unity **2022.3 LTS** or newer.
- **Universal Render Pipeline (URP)**. The shaders target `UniversalPipeline` (`com.unity.render-pipelines.universal` 14.0.0+).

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

No code required:

1. Create a GameObject with Unity's `Grid` component and configure `cellSize`, `cellGap`, `cellLayout` and `cellSwizzle`.
2. Add `GridRenderer` (same GameObject or any other).
3. In the Inspector assign **Grid**, **Target Camera** and **Grid Shader** (`MUD.Modules.Grids/Grid`).
4. Optional: add `GridBounds` and reference it from `GridRenderer` to limit the drawn range.
5. Enter Play Mode.

### GridRenderer fields

| Field | Meaning |
|---|---|
| Grid / Bounds / Target Camera / Grid Shader | Required references (Bounds optional) |
| Cell Z | Which cell layer is drawn |
| Render Layer | GameObject layer used by `Graphics.DrawMesh` |
| Depth Mode | `Always` (overlay) or `LessEqual` (occluded by scene geometry) |
| Grid Visible / Show Boundary / Show Axis X/Y | Element toggles |
| Line / Axis X / Axis Y / Boundary Color + Width | Colors and widths in screen pixels |
| Minimum Cell Pixel Size, Fade Start/End Multiplier | Fade-out thresholds |

### Reading grid coordinates

```csharp
using UnityEngine;
using MUD.Modules.Grids;

public sealed class GridProbe : MonoBehaviour
{
    [SerializeField] private Grid grid;

    private void Update()
    {
        GridSpace space = GridSpace.From(grid);
        Vector2 cell = space.WorldToGrid(transform.position); // continuous cell index
        Vector3 world = space.GridToWorld(cell);               // back to the plane
    }
}
```

## Behavior Notes

- **Bounds**: `GridBounds` uses a half-open rectangle `[MinCell, MaxCellExclusive)` in Unity cell coordinates. Without the component the grid is infinite.
- **Hexagon layout**: Unity's hex cells are pointy-top hexagons whose bounding box is `cellSize`; rows are offset every other row. The renderer uses Unity's own offset cell coordinates for bounds, verified against `GridLayout.WorldToCell`.
- **cellGap**: for Rectangle/Isometric the cell pitch is `cellSize + cellGap` and the drawn cell is `cellSize`; for Hexagon the drawn hex is shrunk by `cellGap`.
- **Fade**: lines fade with `smoothstep(minimumCellPixelSize * fadeStart, minimumCellPixelSize * fadeEnd, cellPixels)`. Axes are not faded.
- **Boundary line**: drawn for parallelogram layouts (Rectangle/Isometric); Hexagon edges are cut cleanly by the range test itself.

## Known Limitations

- **Large world coordinates**: mesh vertices are absolute world positions. Beyond roughly 1e5 units, `float32` precision (about 0.01 at 1e5) makes grid lines jitter. Fix if needed: since the quad is rebuilt every frame, build it relative to the camera and pass the camera position as a `_ViewOrigin` uniform that the shader adds back; alternatively keep the edited map near the world origin.
- **Perspective camera crossing the grid plane**: when some view corners point away from the plane, a padded fallback quad is used; without a distance fade its edge can be visible on screen.
- **Hexagon outline width** in the shader is an approximation at sharp corners.
- Highlight layers are not part of the current runtime; the highlight module is kept aside (`Runtime/Legacy~`) for a rebuild on the new grid model.

## Documentation

- **English documentation**: [https://mudv587.github.io/com.mud.modules.grids/](https://mudv587.github.io/com.mud.modules.grids/)
- **中文文档**: [https://mudv587.github.io/com.mud.modules.grids/zh/](https://mudv587.github.io/com.mud.modules.grids/zh/)
- **Changelog**: [CHANGELOG.md](./CHANGELOG.md)

## License

MIT. See [LICENSE](./LICENSE).
