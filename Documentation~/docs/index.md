# MUD Grids

`MUD.Modules.Grids` draws the grid of a Unity `Grid` component at runtime in Unity URP: Rectangle, Isometric, Isometric Z as Y and Hexagon layouts on any plane or axis, with an optional finite range and bounds outline.

## Highlights

- Unity `Grid` driven: `cellSize`, `cellGap`, `cellLayout`, `cellSwizzle` and the transform are read directly
- Any plane / axis, orthographic or perspective camera
- Optional finite range (`GridBounds`) and outline (`GridBoundsRenderer`)
- Pixel-based fade-out, no LOD layer switching
- Configurable line and axis styles, optional depth test

## Package

- **Name**: `com.mud.modules.grids`
- **Unity**: 2022.3 LTS+
- **Dependency**: `com.unity.render-pipelines.universal`
