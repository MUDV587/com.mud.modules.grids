using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// World-space plane and lattice basis of a Unity <see cref="GridLayout"/> at one cell Z.
    /// Grid coordinates are continuous cell indices; integer coordinates are cell corners.
    /// Works for Rectangle, Isometric and Hexagon layouts, including rotated or skewed grids.
    /// </summary>
    public readonly struct GridSpace
    {
        /// <summary>World position of the origin corner of cell (0, 0) at the sampled Z.</summary>
        public readonly Vector3 Origin;
        /// <summary>World vector of one step along cell X.</summary>
        public readonly Vector3 AxisU;
        /// <summary>World vector of one step along cell Y.</summary>
        public readonly Vector3 AxisV;
        /// <summary>Unit normal of the grid plane; zero when the basis is degenerate.</summary>
        public readonly Vector3 Normal;

        private readonly Vector3 dualU;
        private readonly Vector3 dualV;

        public bool IsValid => Normal != Vector3.zero;

        public Vector3 DualU => dualU;
        public Vector3 DualV => dualV;

        public GridSpace(Vector3 origin, Vector3 axisU, Vector3 axisV)
        {
            Origin = origin;
            AxisU = axisU;
            AxisV = axisV;

            Vector3 normal = Vector3.Cross(axisU, axisV);
            Normal = normal.sqrMagnitude > 1e-12f ? normal.normalized : Vector3.zero;

            float uu = Vector3.Dot(axisU, axisU);
            float vv = Vector3.Dot(axisV, axisV);
            float uv = Vector3.Dot(axisU, axisV);
            float det = uu * vv - uv * uv;
            if (Mathf.Abs(det) < 1e-10f)
            {
                dualU = Vector3.zero;
                dualV = Vector3.zero;
            }
            else
            {
                dualU = (vv * axisU - uv * axisV) / det;
                dualV = (uu * axisV - uv * axisU) / det;
            }
        }

        public static GridSpace From(GridLayout grid, int cellZ = 0)
        {
            Vector3Int originCell = new Vector3Int(0, 0, cellZ);
            Vector3 origin = grid.CellToWorld(originCell);
            Vector3 u = grid.CellToWorld(originCell + Vector3Int.right) - origin;
            Vector3 v = grid.CellToWorld(originCell + Vector3Int.up) - origin;
            return new GridSpace(origin, u, v);
        }

        /// <summary>Projects a world position into continuous grid coordinates.</summary>
        public Vector2 WorldToGrid(Vector3 worldPosition)
        {
            Vector3 delta = worldPosition - Origin;
            return new Vector2(Vector3.Dot(delta, dualU), Vector3.Dot(delta, dualV));
        }

        /// <summary>Maps continuous grid coordinates to the world plane.</summary>
        public Vector3 GridToWorld(Vector2 gridPosition)
        {
            return Origin + gridPosition.x * AxisU + gridPosition.y * AxisV;
        }

        /// <summary>Projects a world position onto the plane (drops the out-of-plane component).</summary>
        public Vector3 ProjectPoint(Vector3 worldPosition)
        {
            return GridToWorld(WorldToGrid(worldPosition));
        }

        /// <summary>Intersects a ray with the grid plane.</summary>
        public bool TryIntersectRay(Ray ray, out Vector3 point)
        {
            point = default;
            if (!IsValid)
                return false;

            float denominator = Vector3.Dot(ray.direction, Normal);
            if (Mathf.Abs(denominator) < 1e-6f)
                return false;

            float distance = Vector3.Dot(Origin - ray.origin, Normal) / denominator;
            if (distance < 0f)
                return false;

            point = ray.origin + ray.direction * distance;
            return true;
        }
    }
}
