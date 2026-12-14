# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-14

### Added

- `GridSpace` for world/cell conversion on any grid plane.
- `GridBounds` component and `GridBoundsRenderer` with the dedicated `GridBoundsURP.shader`.
- EditMode coverage for `GridSpace`, `GridBounds` and the Unity layout conventions (hex offset coordinates, swizzle, scale, cell Z).

### Changed

- `GridRenderer` is now driven by Unity's `Grid` component (`cellSize`, `cellGap`, `cellLayout`, `cellSwizzle`, transform); Material and scratch Mesh are assigned in the Inspector and updated through a `MaterialPropertyBlock`.
- Grid rendering supports any plane/axis and both orthographic and perspective cameras; Rectangle/Isometric share the parallelogram lattice, Hexagon uses an SDF.
- The grid shader fades lines by screen-pixel cell size, clips bounds in continuous coordinates and draws axes along the Grid's local axes.
- Axis lines are colored by the world axis they align with (X red, Y green, Z blue); axis X and axis Y widths are separate settings.
- The grid quad is the exact view-frustum footprint on the plane; the padded fallback quad and its edge fade were removed.
- The `GridDemo` sample was rebuilt as a grid-only demo.

### Removed

- Removed the reserved `GridSettings.maximumCellPixelSize` field.
- Removed `GridSettings`, `GridCoordinates`, `GridCoordinateResult`, `GridCoordinateSystem`, `GridBoundsMode`, the separate boundary line and the highlight module from the runtime; the highlight code is kept under `Runtime/Legacy~` for a rebuild.

### Fixed

- Hexagon lines no longer vanish or turn hollow at cell borders (the pixel footprint no longer derives from the kinked per-cell SDF).
- Hexagon edges stay continuous at vertices by taking the minimum distance over neighboring cells.

## [0.1.0] - 2026-11-30

### Added

- Initial release of `MUD.Modules.Grids`.
- `GridRenderer` for orthogonal XY grid rendering with shader-based minor/major/boundary lines, finite/infinite bounds, origin/cell size/major interval controls, and zoom LOD fade.
- `GridSettings`, `GridBounds`, `GridCoordinates`, and `GridCoordinateResult` for grid configuration, world/cell/screen conversion, optional bounds constraints, and cell/world bounds helpers. `GridCoordinateSystem` retained as a compatibility alias.
- `GridHighlightRenderer` mask-based highlight system with merged adjacent cells, per-layer styles, screen-pixel outline width, fill/outline toggles, dashed/animated outlines (CW/CCW), and layer query/management APIs.
- `Grid Demos` sample with Quick Start and playable scenes covering rendering, bounds/coordinates, highlights, LOD fade, style showcase, and dashed outline animation.
- EditMode tests for settings, coordinates, highlight layers, and styles.

### Changed

- Package renamed from `com.mud.modules.gridmodule` / `MUD.Modules.GridModule` to `com.mud.modules.grids` / `MUD.Modules.Grids`.
- Highlight outline width uses screen-pixel semantics (`GridHighlightStyle.outlineWidth`, default `2`).
- Grid boundary rendering moved from `LineRenderer` to shader boundary controlled by `GridRenderer.ShowBoundary`.

### Known Limitations

- `MaskLocal`/`Sdf` dashed outline animation uses edge-direction mapping (Scheme A): CW/CCW direction is correct, but complex merged concave outlines may show minor phase jumps at corners. `GeometryArcLength` provides continuous arc-length dashing, but assumes an axis-aligned 2D view and may show minor dash stretching at sharp corners.
- Infinite highlight rendering uses a visible-window mask (no mesh fallback); cells outside the window remain selected but are not drawn.
- `GridSettings.maximumCellPixelSize` is currently reserved and not used by the LOD shader.
