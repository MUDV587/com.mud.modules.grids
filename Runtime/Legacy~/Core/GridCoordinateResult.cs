using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Result of a coordinate conversion that may be constrained by bounds.
    /// <see cref="HasCell"/> means the conversion succeeded; <see cref="IsWithinBounds"/>
    /// says whether the converted cell is inside the configured bounds.
    /// </summary>
    public struct GridCoordinateResult
    {
        public Vector2Int Cell;
        public Vector3 WorldPosition;
        public bool IsWithinBounds;

        /// <summary>True when a cell was computed (the ray hit the grid plane for screen conversions).</summary>
        public bool HasCell;

        public static GridCoordinateResult Invalid(Vector3 worldPosition = default)
        {
            return new GridCoordinateResult
            {
                Cell = default,
                WorldPosition = worldPosition,
                IsWithinBounds = false,
                HasCell = false
            };
        }

        public static GridCoordinateResult Valid(Vector2Int cell, Vector3 worldPosition, bool isWithinBounds)
        {
            return new GridCoordinateResult
            {
                Cell = cell,
                WorldPosition = worldPosition,
                IsWithinBounds = isWithinBounds,
                HasCell = true
            };
        }
    }
}
