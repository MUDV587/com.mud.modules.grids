using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Draws the grid of a Unity <see cref="Grid"/> component on its cell plane.
    /// Rectangle, Isometric and Hexagon layouts are supported, with optional finite bounds.
    /// Material and mesh are assigned in the Inspector; nothing is created at runtime.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GridRenderer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Grid grid;
        [SerializeField] private GridBounds bounds;
        [SerializeField] private Camera targetCamera;
        [Tooltip("Material using the MUD.Modules.Grids/Grid shader. Depth test is configured on the material.")]
        [SerializeField] private Material gridMaterial;
        [Tooltip("Scratch mesh for the camera quad. It is rewritten every frame.")]
        [SerializeField] private Mesh gridMesh;

        [Header("Plane")]
        [Tooltip("Cell Z layer that is drawn.")]
        [SerializeField] private int cellZ;

        [Header("Rendering")]
        [Tooltip("Unity GameObject layer (0-31) used by Graphics.DrawMesh. Not Sorting Layer.")]
        [SerializeField, Range(0, 31)] private int renderLayer;
        [SerializeField] private bool gridVisible = true;
        [SerializeField] private bool showAxisX = true;
        [SerializeField] private bool showAxisY = true;

        [Header("Lines")]
        [SerializeField] private Color lineColor = new Color(0.45f, 0.47f, 0.50f, 0.45f);
        [Min(0f)] [SerializeField] private float lineWidth = 1f;
        [SerializeField] private Color axisXColor = new Color(0.84f, 0.28f, 0.28f, 0.95f);
        [SerializeField] private Color axisYColor = new Color(0.36f, 0.74f, 0.38f, 0.95f);
        [SerializeField] private Color axisZColor = new Color(0.20f, 0.45f, 0.85f, 0.95f);
        [FormerlySerializedAs("axisWidth")]
        [Min(0f)] [SerializeField] private float axisXWidth = 2f;
        [Min(0f)] [SerializeField] private float axisYWidth = 2f;

        [Header("Fade")]
        [Tooltip("Cells smaller than this many screen pixels start to fade out.")]
        [Min(0.1f)] [SerializeField] private float minimumCellPixelSize = 4f;
        [Min(0f)] [SerializeField] private float fadeStartMultiplier = 1f;
        [Min(0f)] [SerializeField] private float fadeEndMultiplier = 2f;

        private readonly Vector3[] quadVertices = new Vector3[4];
        private MaterialPropertyBlock properties;

        public Grid Grid => grid;
        public GridBounds Bounds => bounds;
        public Camera TargetCamera => targetCamera;

        public bool GridVisible
        {
            get => gridVisible;
            set => gridVisible = value;
        }

        public int CellZ
        {
            get => cellZ;
            set => cellZ = value;
        }

        public float LineWidth
        {
            get => lineWidth;
            set => lineWidth = Mathf.Max(0f, value);
        }

        public float MinimumCellPixelSize
        {
            get => minimumCellPixelSize;
            set => minimumCellPixelSize = Mathf.Max(0.1f, value);
        }

        public bool ShowAxisX
        {
            get => showAxisX;
            set => showAxisX = value;
        }

        public bool ShowAxisY
        {
            get => showAxisY;
            set => showAxisY = value;
        }

        public Color LineColor
        {
            get => lineColor;
            set => lineColor = value;
        }

        public Color AxisXColor
        {
            get => axisXColor;
            set => axisXColor = value;
        }

        public Color AxisYColor
        {
            get => axisYColor;
            set => axisYColor = value;
        }

        public Color AxisZColor
        {
            get => axisZColor;
            set => axisZColor = value;
        }

        public float AxisXWidth
        {
            get => axisXWidth;
            set => axisXWidth = Mathf.Max(0f, value);
        }

        public float AxisYWidth
        {
            get => axisYWidth;
            set => axisYWidth = Mathf.Max(0f, value);
        }

        public float FadeStartMultiplier
        {
            get => fadeStartMultiplier;
            set => fadeStartMultiplier = Mathf.Max(0f, value);
        }

        public float FadeEndMultiplier
        {
            get => fadeEndMultiplier;
            set => fadeEndMultiplier = Mathf.Max(fadeStartMultiplier + 0.001f, value);
        }

        // =========================================================
        // Shader property ids
        // =========================================================

        private static readonly int GridOriginID = Shader.PropertyToID("_GridOrigin");
        private static readonly int DualUID = Shader.PropertyToID("_DualU");
        private static readonly int DualVID = Shader.PropertyToID("_DualV");
        private static readonly int LocalAxisUID = Shader.PropertyToID("_LocalAxisU");
        private static readonly int LocalAxisVID = Shader.PropertyToID("_LocalAxisV");
        private static readonly int LocalE1ID = Shader.PropertyToID("_LocalE1");
        private static readonly int LocalE2ID = Shader.PropertyToID("_LocalE2");
        private static readonly int HexCenterID = Shader.PropertyToID("_HexCenter");
        private static readonly int LayoutID = Shader.PropertyToID("_Layout");
        private static readonly int CellSizeID = Shader.PropertyToID("_CellSize");
        private static readonly int CellGapID = Shader.PropertyToID("_CellGap");
        private static readonly int BoundsModeID = Shader.PropertyToID("_BoundsMode");
        private static readonly int BoundsMinID = Shader.PropertyToID("_BoundsMin");
        private static readonly int BoundsMaxID = Shader.PropertyToID("_BoundsMax");
        private static readonly int LineColorID = Shader.PropertyToID("_LineColor");
        private static readonly int LineWidthID = Shader.PropertyToID("_LineWidth");
        private static readonly int AxisUColorID = Shader.PropertyToID("_AxisUColor");
        private static readonly int AxisVColorID = Shader.PropertyToID("_AxisVColor");
        private static readonly int AxisXWidthID = Shader.PropertyToID("_AxisXWidth");
        private static readonly int AxisYWidthID = Shader.PropertyToID("_AxisYWidth");
        private static readonly int ShowAxisXID = Shader.PropertyToID("_ShowAxisX");
        private static readonly int ShowAxisYID = Shader.PropertyToID("_ShowAxisY");
        private static readonly int MinCellPixelSizeID = Shader.PropertyToID("_MinCellPixelSize");
        private static readonly int FadeStartMultiplierID = Shader.PropertyToID("_FadeStartMultiplier");
        private static readonly int FadeEndMultiplierID = Shader.PropertyToID("_FadeEndMultiplier");

        // =========================================================
        // Authoring validation
        // =========================================================

        // Axis colors follow the world axis each grid axis points at (X red, Y green, Z blue).
        private Color ColorForDirection(Vector3 direction)
        {
            Vector3 a = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
            if (a.x >= a.y && a.x >= a.z)
                return axisXColor;
            if (a.y >= a.z)
                return axisYColor;
            return axisZColor;
        }

        private void OnValidate()
        {
            lineWidth = Mathf.Max(0f, lineWidth);
            axisXWidth = Mathf.Max(0f, axisXWidth);
            axisYWidth = Mathf.Max(0f, axisYWidth);
            minimumCellPixelSize = Mathf.Max(0.1f, minimumCellPixelSize);
            fadeStartMultiplier = Mathf.Max(0f, fadeStartMultiplier);
            fadeEndMultiplier = Mathf.Max(fadeStartMultiplier + 0.001f, fadeEndMultiplier);
        }

        // =========================================================
        // Drawing
        // =========================================================

        private void LateUpdate()
        {
            if (!gridVisible)
                return;

            GridSpace space = GridSpace.From(grid, cellZ);
            if (!space.IsValid)
                return;

            if (!BuildQuad(space))
                return;
            gridMesh.vertices = quadVertices;
            gridMesh.RecalculateBounds();

            UpdateProperties(space);

            Graphics.DrawMesh(
                gridMesh,
                Matrix4x4.identity,
                gridMaterial,
                Mathf.Clamp(renderLayer, 0, 31),
                targetCamera,
                0,
                properties,
                ShadowCastingMode.Off,
                false,
                null,
                LightProbeUsage.Off);
        }

        // Builds a plane quad that covers the exact view frustum footprint on the grid plane.
        // Returns false when the plane is not in front of the camera at all.
        private bool BuildQuad(GridSpace space)
        {
            float near = targetCamera.nearClipPlane;
            float far = targetCamera.farClipPlane;
            Vector3[] nearCorners = new Vector3[4];
            Vector3[] farCorners = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i == 1 || i == 2) ? 1f : 0f;
                float y = (i >= 2) ? 1f : 0f;
                nearCorners[i] = targetCamera.ViewportToWorldPoint(new Vector3(x, y, near));
                farCorners[i] = targetCamera.ViewportToWorldPoint(new Vector3(x, y, far));
            }

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            bool any = false;
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                AddFrustumEdge(space, nearCorners[i], nearCorners[next], ref min, ref max, ref any);
                AddFrustumEdge(space, farCorners[i], farCorners[next], ref min, ref max, ref any);
                AddFrustumEdge(space, nearCorners[i], farCorners[i], ref min, ref max, ref any);
            }

            if (!any)
                return false;

            // Clamp huge extents (plane almost parallel to the view) to keep float precision sane.
            Vector2 size = max - min;
            if (size.x < 0.01f)
            {
                min.x -= 0.5f;
                max.x += 0.5f;
            }
            if (size.y < 0.01f)
            {
                min.y -= 0.5f;
                max.y += 0.5f;
            }
            const float maxExtent = 100000f;
            min = Vector2.Max(min, new Vector2(-maxExtent, -maxExtent));
            max = Vector2.Min(max, new Vector2(maxExtent, maxExtent));

            quadVertices[0] = space.GridToWorld(new Vector2(min.x, min.y));
            quadVertices[1] = space.GridToWorld(new Vector2(max.x, min.y));
            quadVertices[2] = space.GridToWorld(new Vector2(max.x, max.y));
            quadVertices[3] = space.GridToWorld(new Vector2(min.x, max.y));
            return true;
        }

        private static void AddFrustumEdge(GridSpace space, Vector3 from, Vector3 to, ref Vector2 min, ref Vector2 max, ref bool any)
        {
            Vector3 direction = to - from;
            float denominator = Vector3.Dot(direction, space.Normal);
            if (Mathf.Abs(denominator) < 1e-8f)
                return;

            float t = Vector3.Dot(space.Origin - from, space.Normal) / denominator;
            if (t < 0f || t > 1f)
                return;

            Vector2 point = space.WorldToGrid(from + direction * t);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
            any = true;
        }

        private void UpdateProperties(GridSpace space)
        {
            Vector3 localOrigin = grid.CellToLocal(new Vector3Int(0, 0, cellZ));
            Vector3 localU = grid.CellToLocal(new Vector3Int(1, 0, cellZ)) - localOrigin;
            Vector3 localV = grid.CellToLocal(new Vector3Int(0, 1, cellZ)) - localOrigin;

            // Unity clears MaterialPropertyBlock field initializers when it creates the component.
            properties ??= new MaterialPropertyBlock();
            properties.Clear();
            properties.SetVector(GridOriginID, space.Origin);
            properties.SetVector(DualUID, space.DualU);
            properties.SetVector(DualVID, space.DualV);

            properties.SetVector(LocalAxisUID, localU);
            properties.SetVector(LocalAxisVID, localV);

            Vector3 e1 = localU.normalized;
            Vector3 e2 = (localV - e1 * Vector3.Dot(localV, e1)).normalized;
            properties.SetVector(LocalE1ID, e1);
            properties.SetVector(LocalE2ID, e2);

            Vector2 hexCenter = space.WorldToGrid(grid.GetCellCenterWorld(new Vector3Int(0, 0, cellZ)));
            properties.SetVector(HexCenterID, new Vector4(hexCenter.x, hexCenter.y, 0f, 0f));

            properties.SetFloat(LayoutID, grid.cellLayout == GridLayout.CellLayout.Hexagon ? 1f : 0f);
            properties.SetVector(CellSizeID, new Vector4(grid.cellSize.x, grid.cellSize.y, 0f, 0f));
            properties.SetVector(CellGapID, new Vector4(grid.cellGap.x, grid.cellGap.y, 0f, 0f));

            bool hasBounds = bounds != null && bounds.isActiveAndEnabled;
            Vector2Int boundsMin = hasBounds ? bounds.MinCell : Vector2Int.zero;
            Vector2Int boundsMax = hasBounds ? bounds.MaxCellExclusive : Vector2Int.zero;
            properties.SetFloat(BoundsModeID, hasBounds ? 1f : 0f);
            properties.SetVector(BoundsMinID, new Vector4(boundsMin.x, boundsMin.y, 0f, 0f));
            properties.SetVector(BoundsMaxID, new Vector4(boundsMax.x, boundsMax.y, 0f, 0f));

            properties.SetColor(LineColorID, lineColor);
            properties.SetFloat(LineWidthID, lineWidth);
            properties.SetColor(AxisUColorID, ColorForDirection(grid.transform.TransformDirection(e1)));
            properties.SetColor(AxisVColorID, ColorForDirection(grid.transform.TransformDirection(e2)));
            properties.SetFloat(AxisXWidthID, axisXWidth);
            properties.SetFloat(AxisYWidthID, axisYWidth);
            properties.SetFloat(ShowAxisXID, showAxisX ? 1f : 0f);
            properties.SetFloat(ShowAxisYID, showAxisY ? 1f : 0f);

            properties.SetFloat(MinCellPixelSizeID, minimumCellPixelSize);
            properties.SetFloat(FadeStartMultiplierID, fadeStartMultiplier);
            properties.SetFloat(FadeEndMultiplierID, fadeEndMultiplier);
        }
    }
}
