# Behavior

## Coordinate Conventions

- `GridLayout.CellToWorld` returns the cell origin; hexagon cell centers are offset and available through `GridLayout.GetCellCenterWorld`.
- `GridSpace` exposes continuous cell coordinates: the integer lattice is the cell lattice, `WorldToGrid`/`GridToWorld` convert between world and cell space.
- Hexagon cells are pointy-top hexagons with bounding box `cellSize`; rows are shifted every other row. Bounds use Unity's offset cell coordinates, while the internal lattice is axial.
- `cellGap`: Rectangle/Isometric include the gap in the cell pitch; for Hexagon the positions do not include it and the drawn hexagon is shrunk by the gap.
- `Isometric Z as Y`: at a nonzero cell Z the plane is shifted; `GridSpace.From(grid, cellZ)` samples that layer.

## Rendering

- The grid is drawn by `GridURP.shader` on a quad built from the camera view.
- Rectangle/Isometric use a parallelogram lattice; Hexagon uses a hexagon SDF and takes the minimum distance over neighboring cells so edges stay continuous at vertices.
- Lines fade with the cell screen size (`minimumCellPixelSize` and its multipliers). Axes follow the Grid's own local axes, do not fade, and are colored by the world axis they align with (X red, Y green, Z blue).
- Bounds: parallelogram layouts are clipped in continuous coordinates, keeping half a line width so the edge line stays complete; Hexagon is clipped per cell.
- Depth testing is configured on the Material (`_ZTest`).

## Known Limitations

- Large world coordinates lose `float32` precision (about 0.01 at 1e5 units). Solution when needed: build the quad relative to the camera and pass the camera position as a `_ViewOrigin` uniform that the shader adds back, or keep the map near the world origin.
- Perspective cameras that cross the grid plane use a padded fallback quad with an edge fade.
- The Hexagon corner distance is an approximation of the exact hex distance.
