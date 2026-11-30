# Behavior

## Coordinate System

- `WorldToCell` performs pure coordinate conversion (no bounds restriction).
- `TryWorldToCell` converts and checks optional bounds.
- `GridBounds` uses a half-open interval `[Min, MaxExclusive)`.
- `GridCoordinates` can be constructed from raw params or from `GridSettings`.

## Grid Rendering

- Minor/major/boundary lines are rendered by `GridURP.shader`.
- Boundary visibility is controlled by `GridRenderer.ShowBoundary`.
- LOD fade uses `GridSettings.minimumCellPixelSize`: minor lines fade first, then major lines.

## Highlight Rendering

- Highlights are rendered by mask shader (`GridHighlightMaskURP.shader`), not mesh outlines.
- Adjacent selected cells merge into a single outline.
- `GridHighlightStyle.outlineWidth` is in **screen pixels**.
- Fill and outline can be enabled/disabled independently per layer style.

## Dashed Outline Animation

- Dash/gap/offset use screen-pixel units.
- Animation flows around the outline in CW or CCW direction (Scheme A edge mapping).
- Complex merged concave corners may show minor phase jumps.

## Infinite Mode

- Grid can be infinite (`GridBoundsMode.Infinite`).
- Highlight rendering in infinite mode uses a visible-window mask; selected cells outside the window remain in layer data but are not drawn.
