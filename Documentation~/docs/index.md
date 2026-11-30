# MUD Grids

`MUD.Modules.Grids` is a runtime grid rendering, coordinate conversion, and highlight module for orthogonal XY grids in Unity URP.

It provides shader-based grid rendering, a standalone coordinate system with optional bounds, and a mask-based highlight renderer with per-layer styles.

![Grid Rendering](images/demo-rendering.png)

## Highlights

- Shader-based minor/major/boundary grid lines
- Finite/Infinite bounds with half-open `GridBounds`
- Standalone `GridCoordinates` for world/cell/screen conversion
- Mask-based highlights with merged outlines, fill/outline toggles, dashed/animated outlines
- LOD fade based on cell screen-pixel size
- Playable demo scenes

## Package

- **Name**: `com.mud.modules.grids`
- **Unity**: 2022.3 LTS+
- **Dependency**: `com.unity.render-pipelines.universal`
