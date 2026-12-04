# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `GridHighlightOutlineRenderMode` with switchable outline rendering modes: `MaskLocal`, `Sdf`, and `GeometryArcLength`.
- `GridHighlightSdfURP.shader` for smooth-edge mask highlight rendering.
- `GridHighlightArcLengthURP.shader` and `GridHighlightContourBuilder` for arc-length dashed outline rendering.
- Unified `GridDemo` sample scene with feature pages, parameter panel, and `Outline Modes` comparison.
- `Bounds Edit` demo page with 4-edge/4-corner draggable bounds handles, UGUI markers, and cursor feedback.

### Changed

- Consolidated Grid Demos from 7 separate scenes into a single `GridDemo` scene with page-based navigation.
- Fixed convex outer-corner gap in highlight mask outline rendering (wide outlines).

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
