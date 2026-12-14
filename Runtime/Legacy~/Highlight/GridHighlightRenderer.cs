using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace MUD.Modules.Grids
{
    [DefaultExecutionOrder(1001)]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GridHighlightRenderer : MonoBehaviour
    {
        internal sealed class LayerRenderData
        {
            public GridHighlightLayer Layer;
            public Texture2D MaskTexture;
            public byte[] Mask;
            public byte[] MaskBackBuffer;
            public int MaskWidth;
            public int MaskHeight;
            public int MaskBytesPerPixel = 1;
            public Vector2Int MaskOriginCell;
            public bool MaskDirty = true;
            public bool StyleDirty = true;
            public Mesh QuadMesh;
            public Material Material;
            public MaterialPropertyBlock Props;

            public Mesh OutlineMesh;
            public Material OutlineMaterial;
            public MaterialPropertyBlock OutlineProps;
            public bool OutlineDirty = true;
        }

        internal struct MaskWindow
        {
            public Vector2Int OriginCell;
            public int Width;
            public int Height;
            public bool UseBounds;
            public Vector2 BoundsMin;
            public Vector2 BoundsMax;
            public bool Clamped;
            public bool Valid;
        }

        [Header("References")]
        [SerializeField] private GridRenderer grid;
        [SerializeField] private Shader highlightShader;
        [SerializeField] private Shader highlightArcLengthShader;
        [SerializeField] private Shader highlightSdfShader;

        [Header("Rendering")]
        [Tooltip("Unity GameObject layer (0-31) used by Graphics.DrawMesh. Not Sorting Layer.")]
        [SerializeField, Range(0, 31)] private int renderLayer;
        [Tooltip("Offset from GridRenderer.PlaneZ.")]
        [FormerlySerializedAs("planeZ")]
        [SerializeField] private float planeZOffset = -0.1f;
        [SerializeField] private bool highlightsVisible = true;
        [SerializeField, Min(16)] private int maxMaskSize = 1024;
        [SerializeField, Min(0)] private int visibleWindowPadding = 3;

        [Header("Default Style")]
        [SerializeField] private GridHighlightStyle defaultStyle = new GridHighlightStyle();

        private readonly Dictionary<string, LayerRenderData> layers = new Dictionary<string, LayerRenderData>();
        private readonly List<string> layerOrder = new List<string>();

        private bool hasGridSnapshot;
        private Vector2 lastOrigin;
        private Vector2 lastCellSize;
        private GridBoundsMode lastBoundsMode;
        private Vector2Int lastMinCell;
        private Vector2Int lastSizeInCells;
        private float lastPixelsPerWorld = float.NaN;
        private bool warnedClamp;

        private float PlaneZ => grid != null ? grid.PlaneZ + planeZOffset : planeZOffset;

        private static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthPixelsId = Shader.PropertyToID("_OutlineWidthPixels");
        private static readonly int OutlineCornerStyleId = Shader.PropertyToID("_OutlineCornerStyle");
        private static readonly int OutlineCornerRadiusId = Shader.PropertyToID("_OutlineCornerRadius");
        private static readonly int FillEnabledId = Shader.PropertyToID("_FillEnabled");
        private static readonly int OutlineEnabledId = Shader.PropertyToID("_OutlineEnabled");
        private static readonly int OutlineDashEnabledId = Shader.PropertyToID("_OutlineDashEnabled");
        private static readonly int OutlineDashLengthId = Shader.PropertyToID("_OutlineDashLength");
        private static readonly int OutlineDashGapId = Shader.PropertyToID("_OutlineDashGap");
        private static readonly int OutlineDashOffsetId = Shader.PropertyToID("_OutlineDashOffset");
        private static readonly int OutlineDashAnimateId = Shader.PropertyToID("_OutlineDashAnimate");
        private static readonly int OutlineDashSpeedId = Shader.PropertyToID("_OutlineDashSpeed");
        private static readonly int OutlineDashClockwiseId = Shader.PropertyToID("_OutlineDashClockwise");
        private static readonly int GridOriginId = Shader.PropertyToID("_GridOrigin");
        private static readonly int CellSizeId = Shader.PropertyToID("_CellSize");
        private static readonly int MaskOriginCellId = Shader.PropertyToID("_MaskOriginCell");
        private static readonly int MaskSizeId = Shader.PropertyToID("_MaskSize");
        private static readonly int BoundsMinId = Shader.PropertyToID("_BoundsMin");
        private static readonly int BoundsMaxId = Shader.PropertyToID("_BoundsMax");
        private static readonly int UseBoundsId = Shader.PropertyToID("_UseBounds");

        private TextureFormat maskTextureFormat;
        private bool maskTextureFormatResolved;

        public bool HighlightsVisible
        {
            get => highlightsVisible;
            set => highlightsVisible = value;
        }

        private void Awake()
        {
            ValidateReferences();
        }

        private bool ValidateReferences()
        {
            if (highlightShader == null || highlightSdfShader == null || highlightArcLengthShader == null)
            {
                Debug.LogError($"GridHighlightRenderer on '{name}': Required highlight shader(s) not found.", this);
                enabled = false;
                return false;
            }
            if (grid == null)
            {
                Debug.LogError($"GridHighlightRenderer on '{name}': Required GridRenderer reference is missing.", this);
                enabled = false;
                return false;
            }
            if (grid.Settings == null)
            {
                Debug.LogError($"GridHighlightRenderer on '{name}': GridRenderer.Settings is null.", this);
                enabled = false;
                return false;
            }
            return true;
        }

        private void LateUpdate()
        {
            if (!ValidateReferences())
                return;
            if (!highlightsVisible)
                return;

            bool gridChanged = SyncGridSnapshot();
            bool pixelScaleChanged = HasPixelScaleChanged();
            MaskWindow window = default;
            bool windowComputed = false;

            for (int i = 0; i < layerOrder.Count; i++)
            {
                string id = layerOrder[i];
                if (!layers.TryGetValue(id, out LayerRenderData data))
                    continue;
                if (!data.Layer.Visible || data.Layer.CellCount == 0)
                {
                    ReleaseLayerRuntime(data);
                    continue;
                }

                if (!windowComputed)
                {
                    window = GridHighlightMaskWindowCalculator.GetMaskWindow(grid, maxMaskSize, visibleWindowPadding);
                    if (window.Clamped)
                    {
                        if (!warnedClamp)
                        {
                            warnedClamp = true;
                            Debug.LogWarning($"GridHighlightRenderer on '{name}': Highlight mask clamped to {Mathf.Max(16, maxMaskSize)}x{Mathf.Max(16, maxMaskSize)}. Some cells may be culled.", this);
                        }
                    }
                    else
                    {
                        warnedClamp = false;
                    }
                    windowComputed = true;
                }

                EnsureLayerRuntime(data);
                if (data.MaskDirty || gridChanged || GridHighlightMaskBuffer.NeedsMaskWindowUpdate(data, window))
                    GridHighlightMaskBuffer.RebuildMask(grid, data, window, PlaneZ, ref maskTextureFormat, ref maskTextureFormatResolved);

                GridHighlightStyle style = data.Layer.Style;
                if (data.StyleDirty || gridChanged)
                    ApplyStyle(data);

                bool arcMode = style.outlineRenderMode == GridHighlightOutlineRenderMode.GeometryArcLength;
                // Fill/mask pass
                if (data.QuadMesh != null && data.Material != null && data.MaskTexture != null)
                {
                    bool drawMask = style.fillEnabled || (style.outlineEnabled && !arcMode);
                    if (drawMask)
                    {
                        Graphics.DrawMesh(
                            data.QuadMesh,
                            Matrix4x4.identity,
                            data.Material,
                            Mathf.Clamp(renderLayer, 0, 31),
                            grid.TargetCamera,
                            0,
                            data.Props,
                            ShadowCastingMode.Off,
                            false,
                            null,
                            LightProbeUsage.Off
                        );
                    }
                }

                // Arc-length outline pass
                if (arcMode && style.outlineEnabled)
                {
                    bool animateDash = style.outlineDashEnabled && style.outlineDashAnimate;
                    if (data.OutlineDirty || gridChanged || pixelScaleChanged || data.OutlineMesh == null || animateDash)
                        GridHighlightOutlineMeshBuilder.RebuildOutlineMesh(grid, data, PlaneZ);

                    if (data.OutlineMesh != null && data.OutlineMaterial != null)
                    {
                        Graphics.DrawMesh(
                            data.OutlineMesh,
                            Matrix4x4.identity,
                            data.OutlineMaterial,
                            Mathf.Clamp(renderLayer, 0, 31),
                            grid.TargetCamera,
                            0,
                            data.OutlineProps,
                            ShadowCastingMode.Off,
                            false,
                            null,
                            LightProbeUsage.Off
                        );
                    }
                }
            }
        }

        private bool HasPixelScaleChanged()
        {
            if (grid == null || grid.TargetCamera == null)
                return false;
            float pixelsPerWorld = GridHighlightOutlineMeshBuilder.GetPixelsPerWorld(grid.TargetCamera, PlaneZ);
            if (!float.IsNaN(lastPixelsPerWorld) && Mathf.Approximately(pixelsPerWorld, lastPixelsPerWorld))
                return false;
            lastPixelsPerWorld = pixelsPerWorld;
            return true;
        }

        public void CreateLayer(string id, GridHighlightStyle style = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning("GridHighlightRenderer: Layer ID cannot be empty.", this);
                return;
            }

            if (layers.ContainsKey(id))
                RemoveLayer(id);

            GridHighlightStyle finalStyle = style != null ? style : defaultStyle;
            LayerRenderData data = new LayerRenderData
            {
                Layer = new GridHighlightLayer(id, finalStyle),
                Props = new MaterialPropertyBlock(),
                MaskDirty = true,
                StyleDirty = true
            };

            layers.Add(id, data);
            layerOrder.Add(id);
        }

        public bool RemoveLayer(string id)
        {
            if (!layers.TryGetValue(id, out LayerRenderData data))
                return false;

            ReleaseLayerRuntime(data);
            layers.Remove(id);
            layerOrder.Remove(id);
            return true;
        }

        public bool HasLayer(string id) => layers.ContainsKey(id);

        public int GetLayerCellCount(string layerId)
        {
            return layers.TryGetValue(layerId, out LayerRenderData data) ? data.Layer.CellCount : 0;
        }

        public bool ContainsCell(string layerId, Vector2Int cell)
        {
            return layers.TryGetValue(layerId, out LayerRenderData data) && data.Layer.Contains(cell);
        }

        public void CopyLayerCells(string layerId, List<Vector2Int> results)
        {
            if (results == null)
                return;
            results.Clear();
            if (!layers.TryGetValue(layerId, out LayerRenderData data))
                return;
            foreach (Vector2Int cell in data.Layer.Cells)
                results.Add(cell);
        }

        public void GetLayerIds(List<string> results)
        {
            if (results == null)
                return;
            results.Clear();
            results.AddRange(layerOrder);
        }

        public bool TryGetLayerStyle(string layerId, out GridHighlightStyle style)
        {
            style = null;
            if (!layers.TryGetValue(layerId, out LayerRenderData data))
                return false;
            style = data.Layer.Style.Clone();
            return true;
        }

        public bool TryGetLayerVisible(string layerId, out bool visible)
        {
            visible = false;
            if (!layers.TryGetValue(layerId, out LayerRenderData data))
                return false;
            visible = data.Layer.Visible;
            return true;
        }

        public bool HasAnyCell(string layerId)
        {
            return layers.TryGetValue(layerId, out LayerRenderData data) && data.Layer.CellCount > 0;
        }

        public void ClearAllLayers()
        {
            for (int i = layerOrder.Count - 1; i >= 0; i--)
                RemoveLayer(layerOrder[i]);
        }

        public void AddCell(string layerId, Vector2Int cell)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            if (grid != null && !grid.Coordinates.IsInsideBounds(cell))
                return;
            if (data.Layer.AddCell(cell))
            {
                data.MaskDirty = true;
                data.OutlineDirty = true;
            }
        }

        public void AddCells(string layerId, IEnumerable<Vector2Int> cells)
        {
            if (cells == null || !TryGetLayer(layerId, out LayerRenderData data))
                return;
            GridCoordinates coordinates = grid != null ? grid.Coordinates : null;
            bool changed = false;
            foreach (Vector2Int cell in cells)
            {
                if (coordinates != null && !coordinates.IsInsideBounds(cell))
                    continue;
                changed |= data.Layer.AddCell(cell);
            }
            if (changed)
            {
                data.MaskDirty = true;
                data.OutlineDirty = true;
            }
        }

        public void RemoveCell(string layerId, Vector2Int cell)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            if (data.Layer.RemoveCell(cell))
            {
                data.MaskDirty = true;
                data.OutlineDirty = true;
            }
        }

        public void SetCells(string layerId, IEnumerable<Vector2Int> cells)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;

            data.Layer.Clear();
            if (cells != null)
            {
                GridCoordinates coordinates = grid != null ? grid.Coordinates : null;
                foreach (Vector2Int cell in cells)
                {
                    if (coordinates != null && !coordinates.IsInsideBounds(cell))
                        continue;
                    data.Layer.AddCell(cell);
                }
            }
            data.MaskDirty = true;
            data.OutlineDirty = true;
        }

        public void ClearLayer(string layerId)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            data.Layer.Clear();
            data.MaskDirty = true;
            data.OutlineDirty = true;
            ReleaseLayerRuntime(data);
        }

        public void PruneOutsideBounds(string layerId)
        {
            if (grid == null || grid.Settings == null || !grid.Settings.HasBounds)
                return;
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;

            bool removed = false;
            List<Vector2Int> toRemove = null;
            foreach (Vector2Int cell in data.Layer.Cells)
            {
                if (grid.Settings.IsInsideBounds(cell))
                    continue;
                if (toRemove == null)
                    toRemove = new List<Vector2Int>();
                toRemove.Add(cell);
            }

            if (toRemove == null)
                return;

            for (int i = 0; i < toRemove.Count; i++)
                removed |= data.Layer.RemoveCell(toRemove[i]);

            if (removed)
            {
                data.MaskDirty = true;
                data.OutlineDirty = true;
            }
        }

        public void PruneAllOutsideBounds()
        {
            for (int i = 0; i < layerOrder.Count; i++)
                PruneOutsideBounds(layerOrder[i]);
        }

        public void SetLayerVisible(string layerId, bool visible)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            data.Layer.SetVisible(visible);
            if (!visible)
                ReleaseLayerRuntime(data);
            else
            {
                data.MaskDirty = true;
                data.OutlineDirty = true;
            }
        }

        public void SetLayerStyle(string layerId, GridHighlightStyle style)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data) || style == null)
                return;
            data.Layer.SetStyle(style);
            data.StyleDirty = true;
            data.OutlineDirty = true;
        }

        public void SetSingleCell(string layerId, Vector2Int cell)
        {
            SetCells(layerId, new[] { cell });
        }

        public void SetRectangle(string layerId, Vector2Int min, Vector2Int maxExclusive)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            int minX = Mathf.Min(min.x, maxExclusive.x);
            int minY = Mathf.Min(min.y, maxExclusive.y);
            int maxX = Mathf.Max(min.x, maxExclusive.x);
            int maxY = Mathf.Max(min.y, maxExclusive.y);

            for (int y = minY; y < maxY; y++)
            {
                for (int x = minX; x < maxX; x++)
                    cells.Add(new Vector2Int(x, y));
            }
            SetCells(layerId, cells);
        }

        // Convenience: one styled region = one layer.
        public void SetStyledRegion(string layerId, IEnumerable<Vector2Int> cells, GridHighlightStyle style)
        {
            if (string.IsNullOrWhiteSpace(layerId)) return;
            if (!HasLayer(layerId))
                CreateLayer(layerId, style);
            else if (style != null)
                SetLayerStyle(layerId, style);
            SetCells(layerId, cells);
        }

        public void SetStyledRectangle(string layerId, Vector2Int min, Vector2Int maxExclusive, GridHighlightStyle style)
        {
            if (string.IsNullOrWhiteSpace(layerId)) return;
            if (!HasLayer(layerId))
                CreateLayer(layerId, style);
            else if (style != null)
                SetLayerStyle(layerId, style);
            SetRectangle(layerId, min, maxExclusive);
        }

        private bool TryGetLayer(string id, out LayerRenderData data)
        {
            return layers.TryGetValue(id, out data);
        }

        private bool SyncGridSnapshot()
        {
            GridSettings s = grid.Settings;
            bool changed = !hasGridSnapshot
                || lastOrigin != s.origin
                || lastCellSize != s.CellSize
                || lastBoundsMode != s.boundsMode
                || lastMinCell != s.minCell
                || lastSizeInCells != s.sizeInCells;
            if (!changed)
                return false;

            hasGridSnapshot = true;
            lastOrigin = s.origin;
            lastCellSize = s.CellSize;
            lastBoundsMode = s.boundsMode;
            lastMinCell = s.minCell;
            lastSizeInCells = s.sizeInCells;
            return true;
        }

        private void EnsureLayerRuntime(LayerRenderData data)
        {
            if (data.QuadMesh == null)
            {
                data.QuadMesh = new Mesh { name = "Grid Highlight Mask Quad" };
                data.QuadMesh.MarkDynamic();
                data.MaskDirty = true;
            }
        }

        internal static void ReleaseLayerRuntime(LayerRenderData data)
        {
            if (data.MaskTexture != null)
            {
                data.MaskTexture.SmartDestroy();
                data.MaskTexture = null;
            }
            if (data.QuadMesh != null)
            {
                data.QuadMesh.SmartDestroy();
                data.QuadMesh = null;
            }
            if (data.OutlineMesh != null)
            {
                data.OutlineMesh.SmartDestroy();
                data.OutlineMesh = null;
            }
            if (data.OutlineMaterial != null)
            {
                data.OutlineMaterial.SmartDestroy();
                data.OutlineMaterial = null;
            }
            if (data.Material != null)
            {
                data.Material.SmartDestroy();
                data.Material = null;
            }
            data.Mask = null;
            data.MaskBackBuffer = null;
            data.MaskWidth = 0;
            data.MaskHeight = 0;
            data.StyleDirty = true;
            data.OutlineDirty = true;
        }

        private void ApplyStyle(LayerRenderData data)
        {
            if (data.Layer == null)
                return;

            GridHighlightStyle style = data.Layer.Style;
            style.Validate();

            GridSettings s = grid.Settings;
            Vector2 boundsMin = s.WorldMin;
            Vector2 boundsMax = s.WorldMax;
            bool useBounds = s.boundsMode != GridBoundsMode.Infinite;

            bool arcMode = style.outlineRenderMode == GridHighlightOutlineRenderMode.GeometryArcLength;
            Shader maskShader = style.outlineRenderMode == GridHighlightOutlineRenderMode.Sdf && highlightSdfShader != null
                ? highlightSdfShader
                : highlightShader;

            if (data.Material == null || data.Material.shader != maskShader)
            {
                if (data.Material != null) data.Material.SmartDestroy();
                data.Material = maskShader != null ? new Material(maskShader)
                {
                    name = "Grid Highlight Material",
                    renderQueue = (int)RenderQueue.Transparent
                } : null;
            }

            bool maskOutlineEnabled = style.outlineEnabled && !arcMode;
            if (data.Material != null)
            {
                data.Props.Clear();
                data.Props.SetTexture(MaskTexId, data.MaskTexture);
                data.Props.SetColor(FillColorId, style.GetFillColor());
                data.Props.SetColor(OutlineColorId, style.GetOutlineColor());
                data.Props.SetFloat(OutlineWidthPixelsId, Mathf.Max(0f, style.outlineWidth));
                data.Props.SetFloat(OutlineCornerStyleId, (float)style.outlineCornerStyle);
                data.Props.SetFloat(OutlineCornerRadiusId, Mathf.Max(0f, style.outlineCornerRadius));
                data.Props.SetFloat(FillEnabledId, style.fillEnabled ? 1f : 0f);
                data.Props.SetFloat(OutlineEnabledId, maskOutlineEnabled ? 1f : 0f);
                data.Props.SetFloat(OutlineDashEnabledId, style.outlineDashEnabled ? 1f : 0f);
                data.Props.SetFloat(OutlineDashLengthId, Mathf.Max(0.1f, style.outlineDashLength));
                data.Props.SetFloat(OutlineDashGapId, Mathf.Max(0.1f, style.outlineDashGap));
                data.Props.SetFloat(OutlineDashOffsetId, style.outlineDashOffset);
                data.Props.SetFloat(OutlineDashAnimateId, style.outlineDashAnimate ? 1f : 0f);
                data.Props.SetFloat(OutlineDashSpeedId, style.outlineDashSpeed);
                data.Props.SetFloat(OutlineDashClockwiseId, style.outlineDashClockwise ? 1f : 0f);
                data.Props.SetVector(GridOriginId, s.origin);
                data.Props.SetVector(CellSizeId, s.CellSize);
                data.Props.SetVector(MaskOriginCellId, new Vector4(data.MaskOriginCell.x, data.MaskOriginCell.y, 0, 0));
                data.Props.SetVector(MaskSizeId, new Vector4(data.MaskWidth, data.MaskHeight, data.MaskWidth > 0 ? 1f / data.MaskWidth : 1f, data.MaskHeight > 0 ? 1f / data.MaskHeight : 1f));
                data.Props.SetVector(BoundsMinId, boundsMin);
                data.Props.SetVector(BoundsMaxId, boundsMax);
                data.Props.SetFloat(UseBoundsId, useBounds ? 1f : 0f);
            }

            if (arcMode && style.outlineEnabled && highlightArcLengthShader != null)
            {
                if (data.OutlineMaterial == null || data.OutlineMaterial.shader != highlightArcLengthShader)
                {
                    if (data.OutlineMaterial != null) data.OutlineMaterial.SmartDestroy();
                    data.OutlineMaterial = new Material(highlightArcLengthShader)
                    {
                        name = "Grid Highlight Arc Outline Material",
                        renderQueue = (int)RenderQueue.Transparent
                    };
                }
                if (data.OutlineProps == null) data.OutlineProps = new MaterialPropertyBlock();
                data.OutlineProps.Clear();
                data.OutlineProps.SetColor(OutlineColorId, style.GetOutlineColor());
                data.OutlineProps.SetFloat(OutlineWidthPixelsId, Mathf.Max(0f, style.outlineWidth));
                // Dash is tessellated on CPU for Arc mode.
                data.OutlineProps.SetFloat(OutlineDashEnabledId, 0f);
                data.OutlineProps.SetFloat(OutlineDashLengthId, 1f);
                data.OutlineProps.SetFloat(OutlineDashGapId, 1f);
                data.OutlineProps.SetFloat(OutlineDashOffsetId, 0f);
                data.OutlineProps.SetFloat(OutlineDashAnimateId, 0f);
                data.OutlineProps.SetFloat(OutlineDashSpeedId, 0f);
                data.OutlineProps.SetFloat(OutlineDashClockwiseId, 1f);
            }

            data.StyleDirty = false;
        }
        private void OnDisable()
        {
            for (int i = 0; i < layerOrder.Count; i++)
            {
                if (layers.TryGetValue(layerOrder[i], out LayerRenderData data))
                    ReleaseLayerRuntime(data);
            }
        }

        private void OnDestroy()
        {
            ClearAllLayers();
        }
    }
}
