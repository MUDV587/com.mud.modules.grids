# Grid Demos

Playable demo scenes for `MUD.Modules.Grids`, with a fresh/natural indie-style palette and a shared 2D camera controller.

## Import & Play

1. Import the **Grid Demos** sample from Unity Package Manager.
2. Open any scene under `Samples/GridDemo/Scenes/`.
3. Press Play.

## Scenes

### 00_QuickStart
Minimal integration example:
- Add `GridRenderer` + `GridHighlightRenderer` on an orthographic camera
- Configure `GridSettings`
- Create one styled highlight layer

**Keys**: none (camera controls only)

### 01_GridRendering
Demonstrates `GridRenderer` capabilities:
- Minor / major / boundary grid lines (shader-based)
- `GridVisible` toggle
- `boundsMode` switching: `Infinite / Finite`
- Cell size presets, major line interval, origin offset
- Shader boundary visibility toggle

**Keys**: `G` grid visible, `B` bounds mode, `C` cell size, `M` major interval, `O` origin offset, `N` boundary

### 02_BoundsAndCoordinates
Demonstrates bounds and coordinate conversion:
- Finite/Infinite bounds with shader boundary
- Mouse hover cell detection via `TryScreenToCell`
- Displays cell, inside-bounds state, world center, cell bounds size
- Static center-cell marker highlight

**Keys**: `B` bounds mode (Finite/Infinite), `C` center marker

### 03_Highlights
Demonstrates `GridHighlightRenderer` layers and styles:
- Hover layer (single cell)
- Selection layer (left click toggle)
- Shift + left drag rectangle range selection (GUI range info)
- Static style layer (preconfigured styled cells)
- Layer visibility toggles
- Finite / Infinite bounds toggle (infinite grid selection example)

**Keys**: Left click select, `Shift+Left Drag` range select, `B` bounds mode (Finite/Infinite), `C` clear selection, `X` clear range info, `T` static layer, `1/2` toggle Hover/Selection

**Notes**: Shows layer query APIs (`GetLayerIds/GetLayerCellCount/HasAnyCell/ContainsCell/TryGetLayerStyle`) and Infinite visible-window mask behavior.

### 04_LodFade
Demonstrates grid LOD/fade based on cell pixel size:
- Minor lines fade out when cells become small
- Major lines fade out later
- Adjust `minimumCellPixelSize` preset at runtime

**Keys**: `L` min cell pixel size preset, `M` major interval, `G` grid visible

### 05_StyleShowcase
Demonstrates highlight style extensions:
- `fillEnabled` / `outlineEnabled` independent toggles
- Outline width and opacity presets
- Merged outline on block/L-shape/single cell

**Keys**: `F` fill toggle, `O` outline toggle, `W` outline width, `A` opacity, `K` fill color preset, `J` outline color preset

### 06_DashOutline
Demonstrates dashed/animated highlight outlines:
- Solid, dashed-static, dashed-animated, outline-only regions
- Per-layer independent style control (thickness, dash/gap, color, fill, animation)
- Concave corner dash phase uses dominant edge (S2)

**Keys**: `Space` animate, `C` CW/CCW direction, `D` dash length, `G` gap length, `O` dash offset, `W` outline width, `S` speed

## Camera Controls (all scenes)

- **MMB drag**: pan
- **Mouse wheel**: zoom
- **R**: reset view

## Notes

- Demos use the old Input Manager APIs (`Input.mousePosition`, `Input.GetMouseButtonDown`, `Input.GetKeyDown`). If the project uses only New Input System, replace input calls.
- Scripts auto-configure required components at runtime for easy "import and play".
- The visual theme is defined in `Scripts/GridDemoTheme.cs`.
