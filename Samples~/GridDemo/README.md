# Grid Demo

Single-scene demo for `MUD.Modules.Grids`, covering all major features with a left feature list, center GameView, and right parameter panel.

## Import & Play

1. Import the **Grid Demos** sample from Unity Package Manager.
2. Open `Samples/GridDemo/Scenes/GridDemo.unity`.
3. Press Play.

## Pages

- **Quick Start** - Minimal `GridRenderer` + `GridHighlightRenderer` setup.
- **Grid Rendering** - Minor/major/boundary lines, bounds mode, cell size, major interval, origin, boundary/grid visibility.
- **Bounds & Coordinates** - Hover cell, world/cell/screen conversion, bounds checks.
- **Bounds Edit** - Drag 4 edges / 4 corners to resize finite bounds, with UGUI handles and cursor feedback.
- **Highlights** - Hover/selection/static layers, click selection, Shift+drag range selection, layer visibility.
- **LOD Fade** - `minimumCellPixelSize` presets and zoom fade behavior.
- **Style Showcase** - Fill/outline toggles, outline width, opacity, color presets.
- **Dash Outline** - Dash/gap/offset, animation, speed, CW/CCW.
- **Outline Modes** - `MaskLocal / Sdf / GeometryArcLength` comparison for edge quality and dashed outlines.

## Controls

- **Camera**: MMB drag pan, Mouse Wheel zoom, `R` reset.
- **Highlights page**: Left Click toggle cell, Shift + Left Drag range select.
- Use the right panel to adjust parameters for the current page.
