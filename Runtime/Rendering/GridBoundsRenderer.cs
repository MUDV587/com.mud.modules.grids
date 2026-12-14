using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Draws the outline of an optional <see cref="GridBounds"/> as thin world-space strips.
    /// Uses a dedicated unlit vertex-color material and a scratch mesh assigned in the Inspector.
    /// The outline mesh is rebuilt only when the grid, bounds, camera scale or style changes.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GridBoundsRenderer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Grid grid;
        [SerializeField] private GridBounds bounds;
        [SerializeField] private Camera targetCamera;
        [Tooltip("Material using the MUD.Modules.Grids/GridBounds shader.")]
        [SerializeField] private Material material;
        [Tooltip("Scratch mesh for the outline. It is rewritten when the outline changes.")]
        [SerializeField] private Mesh mesh;

        [Header("Plane")]
        [Tooltip("Cell Z layer that is drawn.")]
        [SerializeField] private int cellZ;

        [Header("Rendering")]
        [Tooltip("Unity GameObject layer (0-31) used by Graphics.DrawMesh. Not Sorting Layer.")]
        [SerializeField, Range(0, 31)] private int renderLayer;
        [SerializeField] private Color color = new Color(0.82f, 0.84f, 0.88f, 0.9f);
        [Min(0f)] [SerializeField] private float lineWidth = 2f;

        private readonly List<Vector3> vertices = new List<Vector3>(256);
        private readonly List<Color> colors = new List<Color>(256);
        private readonly List<int> triangles = new List<int>(384);

        private bool hasCache;
        private float cachedPixelsPerWorld;
        private float cachedLineWidth;
        private Color cachedColor;
        private int cachedCellZ;
        private Matrix4x4 cachedGridToWorld;
        private Vector3 cachedCellSize;
        private Vector3 cachedCellGap;
        private GridLayout.CellLayout cachedLayout;
        private GridLayout.CellSwizzle cachedSwizzle;
        private Vector2Int cachedMinCell;
        private Vector2Int cachedSizeInCells;

        private static readonly Vector2Int[] EvenRowNeighbors =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1),
            new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1)
        };

        private static readonly Vector2Int[] OddRowNeighbors =
        {
            new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1),
            new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(0, 1)
        };

        public GridBounds Bounds => bounds;

        public Color Color
        {
            get => color;
            set => color = value;
        }

        public float LineWidth
        {
            get => lineWidth;
            set => lineWidth = Mathf.Max(0f, value);
        }

        private void OnValidate()
        {
            lineWidth = Mathf.Max(0f, lineWidth);
        }

        private void LateUpdate()
        {
            // Bounds are optional by design (an infinite grid has none).
            if (bounds == null || !bounds.isActiveAndEnabled)
                return;

            GridSpace space = GridSpace.From(grid, cellZ);
            if (!space.IsValid)
                return;

            float pixelsPerWorld = GetPixelsPerWorld(space);
            if (NeedsRebuild(pixelsPerWorld))
            {
                BuildMesh(space, pixelsPerWorld);
                UploadMesh();
                CaptureCache(pixelsPerWorld);
            }

            Graphics.DrawMesh(
                mesh,
                Matrix4x4.identity,
                material,
                Mathf.Clamp(renderLayer, 0, 31),
                targetCamera,
                0,
                null,
                ShadowCastingMode.Off,
                false,
                null,
                LightProbeUsage.Off);
        }

        private bool NeedsRebuild(float pixelsPerWorld)
        {
            return !hasCache
                || !Mathf.Approximately(pixelsPerWorld, cachedPixelsPerWorld)
                || !Mathf.Approximately(lineWidth, cachedLineWidth)
                || color != cachedColor
                || cellZ != cachedCellZ
                || grid.transform.localToWorldMatrix != cachedGridToWorld
                || grid.cellSize != cachedCellSize
                || grid.cellGap != cachedCellGap
                || grid.cellLayout != cachedLayout
                || grid.cellSwizzle != cachedSwizzle
                || bounds.MinCell != cachedMinCell
                || bounds.SizeInCells != cachedSizeInCells;
        }

        private void CaptureCache(float pixelsPerWorld)
        {
            hasCache = true;
            cachedPixelsPerWorld = pixelsPerWorld;
            cachedLineWidth = lineWidth;
            cachedColor = color;
            cachedCellZ = cellZ;
            cachedGridToWorld = grid.transform.localToWorldMatrix;
            cachedCellSize = grid.cellSize;
            cachedCellGap = grid.cellGap;
            cachedLayout = grid.cellLayout;
            cachedSwizzle = grid.cellSwizzle;
            cachedMinCell = bounds.MinCell;
            cachedSizeInCells = bounds.SizeInCells;
        }

        private void UploadMesh()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private float GetPixelsPerWorld(GridSpace space)
        {
            if (targetCamera.orthographic)
                return targetCamera.pixelHeight / (targetCamera.orthographicSize * 2f);

            float distance = Mathf.Max(0.01f,
                Mathf.Abs(Vector3.Dot(targetCamera.transform.position - space.Origin, space.Normal)));
            return targetCamera.pixelHeight
                / (2f * distance * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad));
        }

        private void BuildMesh(GridSpace space, float pixelsPerWorld)
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();

            float halfWidth = lineWidth * 0.5f / Mathf.Max(0.0001f, pixelsPerWorld);
            if (grid.cellLayout == GridLayout.CellLayout.Hexagon)
                BuildHexOutline(space, halfWidth);
            else
                BuildRectangleOutline(space, halfWidth);
        }

        private void BuildRectangleOutline(GridSpace space, float halfWidth)
        {
            Vector3 corner0 = space.GridToWorld(bounds.MinCell);
            Vector3 corner1 = corner0 + space.AxisU * bounds.SizeInCells.x;
            Vector3 corner2 = corner0 + space.AxisU * bounds.SizeInCells.x + space.AxisV * bounds.SizeInCells.y;
            Vector3 corner3 = corner0 + space.AxisV * bounds.SizeInCells.y;

            AddStrip(corner0, corner1, space.Normal, halfWidth);
            AddStrip(corner1, corner2, space.Normal, halfWidth);
            AddStrip(corner2, corner3, space.Normal, halfWidth);
            AddStrip(corner3, corner0, space.Normal, halfWidth);
        }

        private void BuildHexOutline(GridSpace space, float halfWidth)
        {
            Vector3 localOrigin = grid.CellToLocal(new Vector3Int(0, 0, cellZ));
            Vector3 localU = grid.CellToLocal(new Vector3Int(1, 0, cellZ)) - localOrigin;
            Vector3 localV = grid.CellToLocal(new Vector3Int(0, 1, cellZ)) - localOrigin;
            Vector3 e1 = localU.normalized;
            Vector3 e2 = (localV - e1 * Vector3.Dot(localV, e1)).normalized;
            Vector2 hexCenter = space.WorldToGrid(grid.GetCellCenterWorld(new Vector3Int(0, 0, cellZ)));
            Vector3 centerLocal = hexCenter.x * localU + hexCenter.y * localV;

            float a = Mathf.Max(0.0001f, (grid.cellSize.x - grid.cellGap.x) * 0.5f);
            float b = Mathf.Max(0.0001f, (grid.cellSize.y - grid.cellGap.y) * 0.5f);
            Vector2[] cornerOffsets =
            {
                new Vector2(0f, b), new Vector2(a, b * 0.5f), new Vector2(a, -b * 0.5f),
                new Vector2(0f, -b), new Vector2(-a, -b * 0.5f), new Vector2(-a, b * 0.5f)
            };

            Matrix4x4 localToWorld = grid.transform.localToWorldMatrix;
            Vector2Int min = bounds.MinCell;
            Vector2Int max = bounds.MaxCellExclusive;

            void AddCell(Vector2Int cell)
            {
                Vector2Int[] neighbors = (cell.y & 1) == 0 ? EvenRowNeighbors : OddRowNeighbors;
                Vector3 cellLocal = grid.CellToLocal(new Vector3Int(cell.x, cell.y, cellZ)) + centerLocal;
                for (int edge = 0; edge < 6; edge++)
                {
                    if (bounds.Contains(cell + neighbors[edge]))
                        continue;
                    Vector2 c0 = cornerOffsets[edge];
                    Vector2 c1 = cornerOffsets[(edge + 1) % 6];
                    Vector3 from = localToWorld.MultiplyPoint3x4(cellLocal + c0.x * e1 + c0.y * e2);
                    Vector3 to = localToWorld.MultiplyPoint3x4(cellLocal + c1.x * e1 + c1.y * e2);
                    AddStrip(from, to, space.Normal, halfWidth);
                }
            }

            for (int x = min.x; x < max.x; x++)
            {
                AddCell(new Vector2Int(x, min.y));
                if (max.y - 1 != min.y)
                    AddCell(new Vector2Int(x, max.y - 1));
            }
            for (int y = min.y + 1; y < max.y - 1; y++)
            {
                AddCell(new Vector2Int(min.x, y));
                if (max.x - 1 != min.x)
                    AddCell(new Vector2Int(max.x - 1, y));
            }
        }

        private void AddStrip(Vector3 from, Vector3 to, Vector3 planeNormal, float halfWidth)
        {
            Vector3 direction = to - from;
            if (direction.sqrMagnitude < 0.0000001f)
                return;

            Vector3 side = Vector3.Cross(planeNormal, direction.normalized).normalized * halfWidth;
            int baseIndex = vertices.Count;

            vertices.Add(from - side);
            vertices.Add(from + side);
            vertices.Add(to + side);
            vertices.Add(to - side);
            for (int i = 0; i < 4; i++)
                colors.Add(color);

            triangles.Add(baseIndex);
            triangles.Add(baseIndex + 2);
            triangles.Add(baseIndex + 1);
            triangles.Add(baseIndex);
            triangles.Add(baseIndex + 3);
            triangles.Add(baseIndex + 2);
        }
    }
}
