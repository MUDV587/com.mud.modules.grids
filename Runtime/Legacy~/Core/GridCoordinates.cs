using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Unified coordinate conversion system for an orthogonal XY grid.
    /// Handles World/Cell conversion and optional bounds constraints.
    /// </summary>
    public class GridCoordinates
    {
        private Vector2 origin;
        private Vector2 cellSize;
        private bool hasBounds;
        private GridBounds bounds;

        public Vector2 Origin
        {
            get => origin;
            private set => origin = value;
        }

        public Vector2 CellSize
        {
            get => cellSize;
            private set => cellSize = SanitizeCellSize(value);
        }

        public bool HasBounds
        {
            get => hasBounds;
            private set => hasBounds = value;
        }

        public GridBounds Bounds
        {
            get => bounds;
            private set => bounds = value;
        }

        public GridCoordinates(Vector2 origin, Vector2 cellSize, bool hasBounds = false, GridBounds bounds = default)
        {
            this.origin = origin;
            this.cellSize = SanitizeCellSize(cellSize);
            this.hasBounds = hasBounds;
            this.bounds = bounds;
        }

        public GridCoordinates(GridSettings settings)
        {
            if (settings == null)
                throw new System.ArgumentNullException(nameof(settings));

            settings.Validate();
            ApplySettings(settings);
        }

        public void ApplySettings(GridSettings settings)
        {
            if (settings == null)
                throw new System.ArgumentNullException(nameof(settings));

            settings.Validate();
            origin = settings.origin;
            cellSize = SanitizeCellSize(settings.CellSize);
            hasBounds = settings.boundsMode == GridBoundsMode.Finite;
            bounds = hasBounds
                ? GridBounds.FromMinSize(settings.minCell, settings.sizeInCells)
                : default;
        }

        // =========================================================
        // World <-> Cell
        // =========================================================

        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector2 local = new Vector2(worldPosition.x, worldPosition.y) - origin;
            return new Vector2Int(
                Mathf.FloorToInt(local.x / cellSize.x),
                Mathf.FloorToInt(local.y / cellSize.y));
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return new Vector3(
                origin.x + cell.x * cellSize.x,
                origin.y + cell.y * cellSize.y,
                0f);
        }

        public Vector3 GetCellCenterWorld(Vector2Int cell)
        {
            return new Vector3(
                origin.x + (cell.x + 0.5f) * cellSize.x,
                origin.y + (cell.y + 0.5f) * cellSize.y,
                0f);
        }

        public Vector3 CellToWorldCenter(Vector2Int cell) => GetCellCenterWorld(cell);

        public Bounds CellToWorldBounds(Vector2Int cell)
        {
            return new Bounds(GetCellCenterWorld(cell), new Vector3(cellSize.x, cellSize.y, 0f));
        }

        public Vector2 CellToWorldMin(Vector2Int cell)
        {
            Vector3 world = CellToWorld(cell);
            return new Vector2(world.x, world.y);
        }

        public Bounds CellsToWorldBounds(Vector2Int first, Vector2Int second)
        {
            int minX = Mathf.Min(first.x, second.x);
            int minY = Mathf.Min(first.y, second.y);
            int maxX = Mathf.Max(first.x, second.x);
            int maxY = Mathf.Max(first.y, second.y);

            Vector3 min = CellToWorld(new Vector2Int(minX, minY));
            Vector3 max = CellToWorld(new Vector2Int(maxX + 1, maxY + 1));
            Vector3 center = (min + max) * 0.5f;
            Vector3 size = new Vector3(max.x - min.x, max.y - min.y, 0f);
            return new Bounds(center, size);
        }

        // =========================================================
        // Bounds
        // =========================================================

        public bool IsWithinBounds(Vector2Int cell)
        {
            return !hasBounds || bounds.Contains(cell);
        }

        public bool IsInsideBounds(Vector2Int cell) => IsWithinBounds(cell);

        public Vector2Int ClampCell(Vector2Int cell)
        {
            return hasBounds ? bounds.Clamp(cell) : cell;
        }

        public Vector2Int WorldToCellClamped(Vector3 worldPosition)
        {
            Vector2Int cell = WorldToCell(worldPosition);
            return ClampCell(cell);
        }

        /// <summary>
        /// Converts and returns false when the cell is outside the optional bounds.
        /// Use the <see cref="GridCoordinateResult"/> overload to get the cell anyway.
        /// </summary>
        public bool TryWorldToCell(Vector3 worldPosition, out Vector2Int cell)
        {
            cell = WorldToCell(worldPosition);
            return IsWithinBounds(cell);
        }

        /// <summary>
        /// Converts and always returns a result with <see cref="GridCoordinateResult.HasCell"/>,
        /// flagging <see cref="GridCoordinateResult.IsWithinBounds"/> separately.
        /// The out-parameter overload instead returns false when outside bounds.
        /// </summary>
        public GridCoordinateResult TryWorldToCell(Vector3 worldPosition)
        {
            Vector2Int cell = WorldToCell(worldPosition);
            bool within = IsWithinBounds(cell);
            return GridCoordinateResult.Valid(cell, worldPosition, within);
        }

        // =========================================================
        // Screen <-> World <-> Cell
        // =========================================================

        public bool TryScreenToWorld(Camera camera, Vector2 screenPosition, float worldZ, out Vector3 worldPosition)
        {
            worldPosition = default;
            if (camera == null)
                return false;

            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, worldZ));
            if (!plane.Raycast(ray, out float distance))
                return false;

            worldPosition = ray.GetPoint(distance);
            return true;
        }

        public bool TryScreenToCell(Camera camera, Vector2 screenPosition, float worldZ, out Vector2Int cell)
        {
            cell = default;
            if (!TryScreenToWorld(camera, screenPosition, worldZ, out Vector3 worldPosition))
                return false;

            cell = WorldToCell(worldPosition);
            return IsWithinBounds(cell);
        }

        public GridCoordinateResult TryScreenToCell(Camera camera, Vector2 screenPosition, float worldZ)
        {
            if (!TryScreenToWorld(camera, screenPosition, worldZ, out Vector3 worldPosition))
                return GridCoordinateResult.Invalid();

            Vector2Int cell = WorldToCell(worldPosition);
            return GridCoordinateResult.Valid(cell, worldPosition, IsWithinBounds(cell));
        }

        private static Vector2 SanitizeCellSize(Vector2 size)
        {
            size.x = Mathf.Max(0.0001f, size.x);
            size.y = Mathf.Max(0.0001f, size.y);
            return size;
        }
    }
}