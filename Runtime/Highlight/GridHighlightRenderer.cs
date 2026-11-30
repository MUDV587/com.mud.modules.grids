using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MUD.Modules.Grids
{
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class GridHighlightRenderer : MonoBehaviour
    {
        private sealed class LayerRenderData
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
        }

        private struct MaskWindow
        {
            public Vector2Int OriginCell;
            public int Width;
            public int Height;
            public bool UseBounds;
            public Vector2 BoundsMin;
            public Vector2 BoundsMax;
            public bool Valid;
        }

        [Header("References")]
        [SerializeField] private GridRenderer grid;
        [SerializeField] private Shader highlightShader;

        [Header("Rendering")]
        [Tooltip("Unity GameObject layer (0-31) used by Graphics.DrawMesh. Not Sorting Layer.")]
        [SerializeField, Range(0, 31)] private int renderLayer;
        [SerializeField] private float planeZ = -0.1f;
        [SerializeField] private bool highlightsVisible = true;
        [SerializeField, Min(16)] private int maxMaskSize = 1024;
        [SerializeField, Min(0)] private int visibleWindowPadding = 3;

        [Header("Default Style")]
        [SerializeField] private GridHighlightStyle defaultStyle = new GridHighlightStyle();

        private readonly Dictionary<string, LayerRenderData> layers = new Dictionary<string, LayerRenderData>();
        private readonly List<string> layerOrder = new List<string>();

        private static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthPixelsId = Shader.PropertyToID("_OutlineWidthPixels");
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
            if (grid == null)
                grid = GetComponent<GridRenderer>();

            if (highlightShader == null)
                highlightShader = Shader.Find("MUD.Modules.Grids/GridHighlightMask");

            if (highlightShader == null)
            {
                Debug.LogError("GridHighlightRenderer: Highlight mask shader not found.", this);
            }
        }

        private void LateUpdate()
        {
            if (!highlightsVisible || grid == null || grid.Settings == null || highlightShader == null)
                return;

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
                    window = GetMaskWindow();
                    windowComputed = true;
                }

                EnsureLayerRuntime(data);
                if (data.MaskDirty || NeedsMaskWindowUpdate(data, window))
                    RebuildMask(data, window);
                if (data.StyleDirty)
                    ApplyStyle(data);

                if (data.QuadMesh == null || data.Material == null || data.MaskTexture == null)
                    continue;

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
                data.MaskDirty = true;
        }

        public void AddCells(string layerId, IEnumerable<Vector2Int> cells)
        {
            if (cells == null || !TryGetLayer(layerId, out LayerRenderData data))
                return;
            bool changed = false;
            foreach (Vector2Int cell in cells)
            {
                if (grid != null && !grid.Coordinates.IsInsideBounds(cell))
                    continue;
                changed |= data.Layer.AddCell(cell);
            }
            if (changed)
                data.MaskDirty = true;
        }

        public void RemoveCell(string layerId, Vector2Int cell)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            if (data.Layer.RemoveCell(cell))
                data.MaskDirty = true;
        }

        public void SetCells(string layerId, IEnumerable<Vector2Int> cells)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;

            data.Layer.Clear();
            if (cells != null)
            {
                foreach (Vector2Int cell in cells)
                {
                    if (grid != null && !grid.Coordinates.IsInsideBounds(cell))
                        continue;
                    data.Layer.AddCell(cell);
                }
            }
            data.MaskDirty = true;
        }

        public void ClearLayer(string layerId)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            data.Layer.Clear();
            data.MaskDirty = true;
            ReleaseLayerRuntime(data);
        }

        public void SetLayerVisible(string layerId, bool visible)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data))
                return;
            data.Layer.SetVisible(visible);
            if (!visible)
                ReleaseLayerRuntime(data);
            else
                data.MaskDirty = true;
        }

        public void SetLayerStyle(string layerId, GridHighlightStyle style)
        {
            if (!TryGetLayer(layerId, out LayerRenderData data) || style == null)
                return;
            data.Layer.SetStyle(style);
            data.StyleDirty = true;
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

        private void EnsureLayerRuntime(LayerRenderData data)
        {
            if (data.Material == null && highlightShader != null)
            {
                data.Material = new Material(highlightShader)
                {
                    name = "Grid Highlight Mask Material",
                    renderQueue = (int)RenderQueue.Transparent
                };
                data.StyleDirty = true;
            }

            if (data.QuadMesh == null)
            {
                data.QuadMesh = new Mesh { name = "Grid Highlight Mask Quad" };
                data.QuadMesh.MarkDynamic();
                data.MaskDirty = true;
            }
        }

        private void ReleaseLayerRuntime(LayerRenderData data)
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
            data.Mask = null;
            data.MaskBackBuffer = null;
            data.MaskWidth = 0;
            data.MaskHeight = 0;
        }

        private void RebuildMask(LayerRenderData data, MaskWindow window)
        {
            if (!window.Valid)
            {
                ReleaseLayerRuntime(data);
                data.MaskDirty = false;
                return;
            }

            bool sameSize = data.MaskTexture != null && data.Mask != null && data.MaskWidth == window.Width && data.MaskHeight == window.Height;
            bool canRemap = sameSize && !data.MaskDirty && window.OriginCell != data.MaskOriginCell;

            if (canRemap)
            {
                RemapMask(data, window);
                return;
            }

            Vector2Int originCell = window.OriginCell;
            int width = window.Width;
            int height = window.Height;

            EnsureMaskTexture(data, width, height);
            if (data.MaskTexture == null || data.Mask == null)
            {
                data.MaskDirty = false;
                return;
            }

            System.Array.Clear(data.Mask, 0, data.Mask.Length);
            FillMaskCells(data, originCell, width, height, window.UseBounds);

            data.MaskTexture.SetPixelData(data.Mask, 0);
            data.MaskTexture.Apply(false);

            data.MaskOriginCell = originCell;
            data.MaskWidth = width;
            data.MaskHeight = height;
            UpdateQuadMesh(data, originCell, width, height, window.UseBounds, window.BoundsMin, window.BoundsMax);
            data.MaskDirty = false;
            data.StyleDirty = true;
        }

        private void FillMaskCells(LayerRenderData data, Vector2Int originCell, int width, int height, bool useBounds,
            bool skipOverlap = false, int overlapXMin = 0, int overlapYMin = 0, int overlapXMax = 0, int overlapYMax = 0)
        {
            int bpp = data.MaskBytesPerPixel;
            foreach (Vector2Int cell in data.Layer.Cells)
            {
                int px = cell.x - originCell.x;
                int py = cell.y - originCell.y;
                if (px < 0 || py < 0 || px >= width || py >= height)
                    continue;
                if (skipOverlap && px >= overlapXMin && px < overlapXMax && py >= overlapYMin && py < overlapYMax)
                    continue;
                if (useBounds && !grid.Coordinates.IsInsideBounds(cell))
                    continue;
                WriteMaskPixel(data.Mask, (py * width + px) * bpp, bpp);
            }
        }

        private static void WriteMaskPixel(byte[] mask, int idx, int bpp)
        {
            mask[idx] = 255;
            if (bpp == 4)
            {
                mask[idx + 1] = 255;
                mask[idx + 2] = 255;
                mask[idx + 3] = 255;
            }
        }

        private void RemapMask(LayerRenderData data, MaskWindow window)
        {
            int width = window.Width;
            int height = window.Height;
            int bpp = data.MaskBytesPerPixel;
            int dx = window.OriginCell.x - data.MaskOriginCell.x;
            int dy = window.OriginCell.y - data.MaskOriginCell.y;

            // If shift is larger than window, full rebuild is simpler.
            if (Mathf.Abs(dx) >= width || Mathf.Abs(dy) >= height)
            {
                data.MaskDirty = true;
                RebuildMask(data, window);
                return;
            }

            byte[] old = data.Mask;
            byte[] next = data.MaskBackBuffer;
            if (next == null || next.Length != old.Length)
                next = new byte[old.Length];
            System.Array.Clear(next, 0, next.Length);

            int srcXStart = Mathf.Max(0, -dx);
            int srcYStart = Mathf.Max(0, -dy);
            int srcXEnd = Mathf.Min(width, width - dx);
            int srcYEnd = Mathf.Min(height, height - dy);
            int copyWidth = srcXEnd - srcXStart;
            int rowBytes = copyWidth * bpp;

            if (copyWidth > 0)
            {
                for (int srcY = srcYStart; srcY < srcYEnd; srcY++)
                {
                    int dstY = srcY + dy;
                    int srcIndex = (srcY * width + srcXStart) * bpp;
                    int dstIndex = (dstY * width + (srcXStart + dx)) * bpp;
                    System.Buffer.BlockCopy(old, srcIndex, next, dstIndex, rowBytes);
                }
            }

            data.MaskBackBuffer = old;
            data.Mask = next;
            data.MaskOriginCell = window.OriginCell;
            data.MaskWidth = width;
            data.MaskHeight = height;
            int dstXMin = srcXStart + dx;
            int dstYMin = srcYStart + dy;
            FillMaskCells(data, window.OriginCell, width, height, window.UseBounds,
                copyWidth > 0, dstXMin, dstYMin, dstXMin + copyWidth, dstYMin + (srcYEnd - srcYStart));

            data.MaskTexture.SetPixelData(data.Mask, 0);
            data.MaskTexture.Apply(false);
            UpdateQuadMesh(data, window.OriginCell, width, height, window.UseBounds, window.BoundsMin, window.BoundsMax);
            data.MaskDirty = false;
            data.StyleDirty = true;
        }

        private static bool NeedsMaskWindowUpdate(LayerRenderData data, MaskWindow window)
        {
            if (!window.Valid)
                return true;
            if (data.MaskTexture == null || data.Mask == null)
                return true;
            return window.OriginCell != data.MaskOriginCell || window.Width != data.MaskWidth || window.Height != data.MaskHeight;
        }

        private MaskWindow GetMaskWindow()
        {
            MaskWindow window = default;
            GridSettings s = grid.Settings;
            if (s.boundsMode != GridBoundsMode.Infinite)
            {
                window.OriginCell = s.minCell;
                window.Width = Mathf.Max(1, s.sizeInCells.x);
                window.Height = Mathf.Max(1, s.sizeInCells.y);
                window.UseBounds = true;
                window.BoundsMin = s.WorldMin;
                window.BoundsMax = s.WorldMax;
                window.Valid = ClampMaskSize(ref window.OriginCell, ref window.Width, ref window.Height);
                return window;
            }

            if (!TryGetVisibleCellRange(out Vector2Int minCell, out Vector2Int maxCell))
                return window;

            window.OriginCell = new Vector2Int(minCell.x - visibleWindowPadding, minCell.y - visibleWindowPadding);
            Vector2Int maxInclusive = new Vector2Int(maxCell.x + visibleWindowPadding, maxCell.y + visibleWindowPadding);
            window.Width = Mathf.Max(1, maxInclusive.x - window.OriginCell.x + 1);
            window.Height = Mathf.Max(1, maxInclusive.y - window.OriginCell.y + 1);
            window.Valid = ClampMaskSize(ref window.OriginCell, ref window.Width, ref window.Height);
            return window;
        }

        private bool ClampMaskSize(ref Vector2Int originCell, ref int width, ref int height)
        {
            int max = Mathf.Max(16, maxMaskSize);
            if (width > max || height > max)
            {
                int newWidth = Mathf.Min(width, max);
                int newHeight = Mathf.Min(height, max);
                int offsetX = (width - newWidth) / 2;
                int offsetY = (height - newHeight) / 2;
                originCell += new Vector2Int(offsetX, offsetY);
                width = newWidth;
                height = newHeight;
                Debug.LogWarning($"GridHighlightRenderer: Highlight mask clamped to {max}x{max}. Some cells may be culled.", this);
            }
            return width > 0 && height > 0;
        }

        private bool TryGetVisibleCellRange(out Vector2Int minCell, out Vector2Int maxCell)
        {
            minCell = default;
            maxCell = default;
            Camera cam = grid.TargetCamera;
            if (cam == null)
                return false;

            Vector2Int c0, c1, c2, c3;
            bool h0 = grid.Coordinates.TryScreenToCell(cam, new Vector2(0, 0), 0f, out c0);
            bool h1 = grid.Coordinates.TryScreenToCell(cam, new Vector2(Screen.width, 0), 0f, out c1);
            bool h2 = grid.Coordinates.TryScreenToCell(cam, new Vector2(0, Screen.height), 0f, out c2);
            bool h3 = grid.Coordinates.TryScreenToCell(cam, new Vector2(Screen.width, Screen.height), 0f, out c3);

            if (h0 || h1 || h2 || h3)
            {
                bool has = false;
                minCell = new Vector2Int(int.MaxValue, int.MaxValue);
                maxCell = new Vector2Int(int.MinValue, int.MinValue);
                Acc(c0, h0, ref minCell, ref maxCell, ref has);
                Acc(c1, h1, ref minCell, ref maxCell, ref has);
                Acc(c2, h2, ref minCell, ref maxCell, ref has);
                Acc(c3, h3, ref minCell, ref maxCell, ref has);
                if (has) return true;
            }

            // Fallback: estimate from orthographic camera bounds
            if (cam.orthographic)
            {
                float h = cam.orthographicSize;
                float w = h * cam.aspect;
                Vector3 p = cam.transform.position;
                Vector2Int a = grid.Coordinates.WorldToCell(new Vector3(p.x - w, p.y - h, 0f));
                Vector2Int b = grid.Coordinates.WorldToCell(new Vector3(p.x + w, p.y + h, 0f));
                minCell = new Vector2Int(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
                maxCell = new Vector2Int(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                return true;
            }

            return false;
        }

        private static void Acc(Vector2Int c, bool ok, ref Vector2Int min, ref Vector2Int max, ref bool has)
        {
            if (!ok) return;
            if (!has)
            {
                min = c; max = c; has = true; return;
            }
            min = new Vector2Int(Mathf.Min(min.x, c.x), Mathf.Min(min.y, c.y));
            max = new Vector2Int(Mathf.Max(max.x, c.x), Mathf.Max(max.y, c.y));
        }

        private void EnsureMaskTexture(LayerRenderData data, int width, int height)
        {
            if (data.MaskTexture != null && data.MaskWidth == width && data.MaskHeight == height && data.Mask != null)
                return;

            if (data.MaskTexture != null)
                data.MaskTexture.SmartDestroy();

            TextureFormat format = GetMaskTextureFormat();
            int bpp = format == TextureFormat.RGBA32 ? 4 : 1;
            data.MaskTexture = new Texture2D(width, height, format, false, true)
            {
                name = "GridHighlightMask",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            int len = width * height * bpp;
            data.Mask = new byte[len];
            data.MaskBackBuffer = new byte[len];
            data.MaskBytesPerPixel = bpp;
            data.MaskWidth = width;
            data.MaskHeight = height;
            data.MaskDirty = true;
        }

        private TextureFormat GetMaskTextureFormat()
        {
            if (maskTextureFormatResolved)
                return maskTextureFormat;

            if (SystemInfo.SupportsTextureFormat(TextureFormat.R8))
                maskTextureFormat = TextureFormat.R8;
            else if (SystemInfo.SupportsTextureFormat(TextureFormat.Alpha8))
                maskTextureFormat = TextureFormat.Alpha8;
            else
                maskTextureFormat = TextureFormat.RGBA32;

            maskTextureFormatResolved = true;
            return maskTextureFormat;
        }

        private void UpdateQuadMesh(LayerRenderData data, Vector2Int originCell, int width, int height, bool useBounds, Vector2 boundsMin, Vector2 boundsMax)
        {
            Vector2 min = grid.Coordinates.CellToWorld(originCell);
            Vector2 max = grid.Coordinates.CellToWorld(new Vector2Int(originCell.x + width, originCell.y + height));

            Vector3[] verts = new Vector3[4]
            {
                new Vector3(min.x, min.y, planeZ),
                new Vector3(max.x, min.y, planeZ),
                new Vector3(max.x, max.y, planeZ),
                new Vector3(min.x, max.y, planeZ)
            };

            int[] tris = { 0, 2, 1, 0, 3, 2 };
            data.QuadMesh.Clear();
            data.QuadMesh.vertices = verts;
            data.QuadMesh.triangles = tris;
            data.QuadMesh.RecalculateBounds();
        }

        private void ApplyStyle(LayerRenderData data)
        {
            if (data.Material == null || data.Layer == null)
                return;

            GridHighlightStyle style = data.Layer.Style;
            style.Validate();

            GridSettings s = grid.Settings;
            Vector2 boundsMin = s.WorldMin;
            Vector2 boundsMax = s.WorldMax;
            bool useBounds = s.boundsMode != GridBoundsMode.Infinite;

            data.Props.Clear();
            data.Props.SetTexture(MaskTexId, data.MaskTexture);
            data.Props.SetColor(FillColorId, style.GetFillColor());
            data.Props.SetColor(OutlineColorId, style.GetOutlineColor());
            data.Props.SetFloat(OutlineWidthPixelsId, Mathf.Max(0f, style.outlineWidth));
            data.Props.SetFloat(FillEnabledId, style.fillEnabled ? 1f : 0f);
            data.Props.SetFloat(OutlineEnabledId, style.outlineEnabled ? 1f : 0f);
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

            data.StyleDirty = false;
        }

        private void OnDestroy()
        {
            ClearAllLayers();
        }
    }
}
