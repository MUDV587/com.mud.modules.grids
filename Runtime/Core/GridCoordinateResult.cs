using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Result of a coordinate conversion that may be constrained by bounds.
    /// </summary>
    public struct GridCoordinateResult
    {
        public Vector2Int Cell;
        public Vector3 WorldPosition;
        public bool IsWithinBounds;
        public bool IsValid;

        public static GridCoordinateResult Invalid(Vector3 worldPosition = default)
        {
            return new GridCoordinateResult
            {
                Cell = default,
                WorldPosition = worldPosition,
                IsWithinBounds = false,
                IsValid = false
            };
        }

        public static GridCoordinateResult Valid(Vector2Int cell, Vector3 worldPosition, bool isWithinBounds)
        {
            return new GridCoordinateResult
            {
                Cell = cell,
                WorldPosition = worldPosition,
                IsWithinBounds = isWithinBounds,
                IsValid = true
            };
        }
    }
}