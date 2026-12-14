# Grid Demo

Single-scene, grid-only demo for `MUD.Modules.Grids`: a Unity `Grid` drawn by `GridRenderer`, with an optional finite range, a bounds outline and a page-based UI.

## Import & Play

1. Import the **Grid Demos** sample from Unity Package Manager.
2. Open the imported `Scenes/GridDemo.unity`.
3. Press Play and use the left navigation with the right parameter panel.

Uses the legacy Input API (`Input`), so keep the old Input Manager enabled in Player Settings.

## Pages

- **Overview** - what the module draws.
- **Grid** - cell size, layout and swizzle (gap is Inspector-only: Unity ignores it from script).
- **Bounds** - `GridBounds` on/off, outline toggle, width and color.
- **Lines** - grid/axis toggles, widths, colors and the zoom fade.
- **Coordinates** - mouse cell and world coordinates.

## Camera

- **Middle mouse drag** - pan, **wheel** - zoom, **R** - reset view.

## Scene Contents

- **Main Camera** with `SimpleGridCameraController`
- **Grid** with `GridRenderer`, `GridBounds` and `GridBoundsRenderer`
- **GridDemo** controller and a `GridDemoUI` canvas (prefab instance)
- Grid and bounds materials with scratch meshes assigned to the renderers
