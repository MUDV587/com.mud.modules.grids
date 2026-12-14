using System;
using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Compatibility alias. Prefer <see cref="GridCoordinates"/>.
    /// </summary>
    [Obsolete("Use GridCoordinates instead. GridCoordinateSystem is kept for compatibility.")]
    public class GridCoordinateSystem : GridCoordinates
    {
        public GridCoordinateSystem(Vector2 origin, Vector2 cellSize, bool hasBounds = false, GridBounds bounds = default)
            : base(origin, cellSize, hasBounds, bounds)
        {
        }

        public GridCoordinateSystem(GridSettings settings)
            : base(settings)
        {
        }
    }
}