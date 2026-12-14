# Quick Start

## Draw a Grid

1. Create a GameObject with Unity's `Grid` component and configure cell size, gap, layout and swizzle.
2. Add `GridRenderer` (same GameObject or any other).
3. In the Inspector assign **Grid**, **Target Camera**, **Grid Material** (a Material using the `MUD.Modules.Grids/Grid` shader) and a scratch **Mesh**.
4. Optional: add `GridBounds` to the Grid and reference it from `GridRenderer` to limit the drawn range.
5. Optional: add `GridBoundsRenderer` with a Material using `MUD.Modules.Grids/GridBounds` and a scratch Mesh to outline the range.
6. Enter Play Mode.

Nothing is created at runtime: materials and meshes are your own assets.

## GridRenderer Fields

| Field | Meaning |
|---|---|
| Grid / Bounds / Target Camera / Grid Material / Grid Mesh | References (Bounds optional) |
| Cell Z | Which cell layer is drawn |
| Render Layer | GameObject layer used by `Graphics.DrawMesh` |
| Grid Visible / Show Axis X/Y | Element toggles |
| Line / Axis X / Axis Y Color + Width | Colors and widths in screen pixels |
| Minimum Cell Pixel Size, Fade Start/End Multiplier | Fade-out thresholds |

Depth testing is configured on the Material (`_ZTest`): `Always` for an overlay, `LessEqual` to be occluded by scene geometry.

## GridBounds

- `MinCell` and `SizeInCells` define a half-open rectangle `[MinCell, MaxCellExclusive)` in Unity cell coordinates.
- Disable the component (or remove it) to get an infinite grid.
- Hexagon cells use Unity's offset cell coordinates.

## Read Grid Coordinates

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
