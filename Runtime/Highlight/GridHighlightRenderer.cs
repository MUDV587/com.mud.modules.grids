using System;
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

            public Mesh OutlineMesh;
            public Material OutlineMaterial;
            public MaterialPropertyBlock OutlineProps;
            public bool OutlineDirty = true;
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
        [SerializeField] private Shader highlightArcLengthShader;
        [SerializeField] private Shader highlightSdfShader;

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
            if (grid == null)
                grid = GetComponent<GridRenderer>();
            if (grid == null)
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': Required GridRenderer reference is missing.");
            if (highlightShader == null)
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': Required shader 'MUD.Modules.Grids/GridHighlightMask' not found.");
            if (highlightSdfShader == null)
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': Required shader 'MUD.Modules.Grids/GridHighlightSdf' not found.");
            if (highlightArcLengthShader == null)
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': Required shader 'MUD.Modules.Grids/GridHighlightArcLength' not found.");
        }

        private void LateUpdate()
        {
            if (highlightShader == null || highlightSdfShader == null || highlightArcLengthShader == null)
            {
                enabled = false;
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': Required highlight shader(s) not found.");
            }
            if (grid == null)
            {
                enabled = false;
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': Required GridRenderer reference is missing.");
            }
            if (grid.Settings == null)
            {
                enabled = false;
                throw new InvalidOperationException($"GridHighlightRenderer on '{name}': GridRenderer.Settings is null.");
            }
            if (!highlightsVisible)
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

                GridHighlightStyle style = data.Layer.Style;
                if (data.StyleDirty)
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
                    if (data.OutlineDirty || data.OutlineMesh == null || arcMode)
                        RebuildOutlineMesh(data);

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
            bool changed = false;
            foreach (Vector2Int cell in cells)
            {
                if (grid != null && !grid.Coordinates.IsInsideBounds(cell))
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
                foreach (Vector2Int cell in cells)
                {
                    if (grid != null && !grid.Coordinates.IsInsideBounds(cell))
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

        private void EnsureLayerRuntime(LayerRenderData data)
        {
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
            data.Mask = null;
            data.MaskBackBuffer = null;
            data.MaskWidth = 0;
            data.MaskHeight = 0;
            data.OutlineDirty = true;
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

        private void RebuildOutlineMesh(LayerRenderData data)
        {
            data.OutlineDirty = false;
            if (data.Layer == null || data.Layer.CellCount == 0)
            {
                if (data.OutlineMesh != null) data.OutlineMesh.Clear();
                return;
            }

            var contours = new List<GridHighlightContourBuilder.Contour>();
            Vector2 origin = grid.Settings.origin;
            Vector2 cellSize = grid.Settings.CellSize;
            Camera cam = grid.TargetCamera;
            float pixelsPerWorld = 1f;
            if (cam != null)
            {
                if (cam.orthographic)
                    pixelsPerWorld = cam.pixelHeight / (cam.orthographicSize * 2f);
                else
                    pixelsPerWorld = cam.pixelHeight / (2f * Mathf.Max(0.01f, Mathf.Abs(cam.transform.position.z - planeZ)) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            }
            if (pixelsPerWorld <= 0.0001f) pixelsPerWorld = 1f;
            float halfWidthWorld = Mathf.Max(0f, data.Layer.Style.outlineWidth) * 0.5f / pixelsPerWorld;
            GridHighlightContourBuilder.Build(data.Layer.Cells, origin, cellSize, contours);
            if (contours.Count == 0)
            {
                if (data.OutlineMesh != null) data.OutlineMesh.Clear();
                return;
            }

            var style = data.Layer.Style;
            var vertsList = new List<Vector3>(256);
            var normalsList = new List<Vector3>(256);
            var uvsList = new List<Vector2>(256);
            var trisList = new List<int>(384);

            if (!style.outlineDashEnabled)
            {
                BuildSolidOutlineMesh(contours, halfWidthWorld, vertsList, normalsList, uvsList, trisList);
            }
            else
            {
                float dashLenPx = Mathf.Max(0.1f, style.outlineDashLength);
                float gapLenPx = Mathf.Max(0.1f, style.outlineDashGap);
                float dashLenWorld = dashLenPx / pixelsPerWorld;
                float gapLenWorld = gapLenPx / pixelsPerWorld;
                float periodWorld = dashLenWorld + gapLenWorld;
                float offsetWorld = style.outlineDashOffset / pixelsPerWorld;
                if (style.outlineDashAnimate)
                {
                    float dirSign = style.outlineDashClockwise ? -1f : 1f;
                    offsetWorld += Time.time * style.outlineDashSpeed * dirSign / pixelsPerWorld;
                }
                BuildDashedOutlineMesh(contours, halfWidthWorld, dashLenWorld, gapLenWorld, periodWorld, offsetWorld, vertsList, normalsList, uvsList, trisList);
            }

            if (vertsList.Count == 0)
            {
                if (data.OutlineMesh != null) data.OutlineMesh.Clear();
                return;
            }

            if (data.OutlineMesh == null)
            {
                data.OutlineMesh = new Mesh { name = "Grid Highlight Arc Outline" };
                data.OutlineMesh.MarkDynamic();
            }
            data.OutlineMesh.Clear();
            data.OutlineMesh.SetVertices(vertsList);
            data.OutlineMesh.SetNormals(normalsList);
            data.OutlineMesh.SetUVs(0, uvsList);
            data.OutlineMesh.SetTriangles(trisList, 0);
            data.OutlineMesh.RecalculateBounds();
        }

        private struct ContourSample
        {
            public Vector2 Position;
            public Vector2 Direction;
            public Vector2 Normal;
        }

        private static int GetContourEdgeIndex(GridHighlightContourBuilder.Contour contour, float arc)
        {
            int n = contour.Points.Count;
            for (int i = 0; i < n; i++)
            {
                float a0 = contour.Points[i].ArcLength;
                float a1 = (i == n - 1) ? contour.TotalLength : contour.Points[i + 1].ArcLength;
                if (arc < a1 || i == n - 1)
                    return i;
            }
            return n - 1;
        }

        private static void SampleContour(GridHighlightContourBuilder.Contour contour, float arc, out Vector2 pos, out Vector2 dir)
        {
            int n = contour.Points.Count;
            arc = Mathf.Clamp(arc, 0f, contour.TotalLength);
            int i = GetContourEdgeIndex(contour, arc);
            int j = (i + 1) % n;
            Vector2 p0 = contour.Points[i].Position;
            Vector2 p1 = contour.Points[j].Position;
            float a0 = contour.Points[i].ArcLength;
            float a1 = (i == n - 1) ? contour.TotalLength : contour.Points[j].ArcLength;
            float len = Mathf.Max(a1 - a0, 0.0001f);
            float t = Mathf.Clamp01((arc - a0) / len);
            pos = Vector2.Lerp(p0, p1, t);
            dir = (p1 - p0);
            if (dir.sqrMagnitude > 0.000001f) dir.Normalize();
            else dir = Vector2.right;
        }

        private static Vector2 ComputeMiter(Vector2 d0, Vector2 d1)
        {
            Vector2 n0 = new Vector2(-d0.y, d0.x);
            Vector2 n1 = new Vector2(-d1.y, d1.x);
            Vector2 miter = n0 + n1;
            float denom = 1f + Vector2.Dot(n0, n1);
            if (Mathf.Abs(denom) < 0.001f)
                miter = n0;
            else
                miter /= denom;
            float miterLenSq = miter.sqrMagnitude;
            if (miterLenSq > 4f) miter = miter.normalized * 2f;
            return miter;
        }

        private static Vector2 ContourDirAtVertex(GridHighlightContourBuilder.Contour contour, int vertexIndex, bool outgoing)
        {
            int n = contour.Points.Count;
            int i = vertexIndex % n;
            int prev = (i - 1 + n) % n;
            int next = (i + 1) % n;
            Vector2 p = contour.Points[i].Position;
            if (outgoing)
            {
                Vector2 pNext = contour.Points[next].Position;
                Vector2 d = pNext - p;
                if (d.sqrMagnitude > 0.000001f) d.Normalize();
                return d;
            }
            else
            {
                Vector2 pPrev = contour.Points[prev].Position;
                Vector2 d = p - pPrev;
                if (d.sqrMagnitude > 0.000001f) d.Normalize();
                return d;
            }
        }

        private static Vector2 ContourMiterAtVertex(GridHighlightContourBuilder.Contour contour, int vertexIndex)
        {
            Vector2 d0 = ContourDirAtVertex(contour, vertexIndex, false);
            Vector2 d1 = ContourDirAtVertex(contour, vertexIndex, true);
            return ComputeMiter(d0, d1);
        }

        private void AddStripVertex(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, Vector2 pos, Vector2 miter)
        {
            Vector3 p = new Vector3(pos.x, pos.y, planeZ);
            Vector3 n = new Vector3(miter.x, miter.y, 0f);
            verts.Add(p); normals.Add(n); uvs.Add(new Vector2(0f, 1f));
            verts.Add(p); normals.Add(n); uvs.Add(new Vector2(0f, -1f));
        }

        private static void AddStripQuad(List<int> tris, int baseVi)
        {
            int i0 = baseVi;
            int i1 = baseVi + 1;
            int i2 = baseVi + 2;
            int i3 = baseVi + 3;
            tris.Add(i0); tris.Add(i2); tris.Add(i1);
            tris.Add(i1); tris.Add(i2); tris.Add(i3);
        }

        private void EmitContourStrip(GridHighlightContourBuilder.Contour contour, float s0, float s1, float halfWidthWorld,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            if (s1 <= s0) return;
            int n = contour.Points.Count;
            float L = contour.TotalLength;
            s0 = Mathf.Clamp(s0, 0f, L);
            s1 = Mathf.Clamp(s1, 0f, L);
            if (s1 - s0 < 0.0001f) return;

            // Collect points along [s0,s1]: start, any contour vertices strictly inside, end
            var points = new List<(Vector2 pos, Vector2 miter)>(8);

            SampleContour(contour, s0, out Vector2 p0, out Vector2 d0s);
            // miter at s0: if it's exactly at a vertex, use vertex miter; else use edge normal
            points.Add((p0, MiterAtArc(contour, s0, d0s)));

            for (int i = 0; i < n; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (a > s0 + 0.0001f && a < s1 - 0.0001f)
                {
                    points.Add((contour.Points[i].Position, ContourMiterAtVertex(contour, i)));
                }
            }

            SampleContour(contour, s1, out Vector2 p1, out Vector2 d1s);
            points.Add((p1, MiterAtArc(contour, s1, d1s)));

            if (points.Count < 2) return;
            int baseVi = verts.Count;
            for (int i = 0; i < points.Count; i++)
            {
                AddStripVertex(verts, normals, uvs, points[i].pos, points[i].miter);
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                AddStripQuad(tris, baseVi + i * 2);
            }
        }

        private static Vector2 MiterAtArc(GridHighlightContourBuilder.Contour contour, float arc, Vector2 dirAtArc)
        {
            int n = contour.Points.Count;
            float L = contour.TotalLength;
            // If very close to a vertex, use vertex miter
            for (int i = 0; i < n; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (Mathf.Abs(arc - a) < 0.0001f || (i == 0 && Mathf.Abs(arc - L) < 0.0001f))
                    return ContourMiterAtVertex(contour, i);
            }
            Vector2 nrm = new Vector2(-dirAtArc.y, dirAtArc.x);
            return nrm;
        }

        private void BuildSolidOutlineMesh(List<GridHighlightContourBuilder.Contour> contours, float halfWidthWorld,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            for (int c = 0; c < contours.Count; c++)
            {
                BuildSolidOutlineMeshSingle(contours[c], verts, normals, uvs, tris);
            }
        }

        private void BuildSolidOutlineMeshSingle(GridHighlightContourBuilder.Contour contour,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            int n = contour.Points.Count;
            if (n < 3) return;
            int baseVi = verts.Count;
            for (int i = 0; i <= n; i++)
            {
                int idx = i % n;
                Vector2 p = contour.Points[idx].Position;
                Vector2 miter = ContourMiterAtVertex(contour, idx);
                AddStripVertex(verts, normals, uvs, p, miter);
            }
            for (int i = 0; i < n; i++)
            {
                AddStripQuad(tris, baseVi + i * 2);
            }
        }

        private void EmitContourStripWrapped(GridHighlightContourBuilder.Contour contour, float s0, float s1, float L,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            // emit [s0, L] then [0, s1]
            var points = new List<(Vector2 pos, Vector2 miter)>(8);
            // from s0 to L
            SampleContour(contour, s0, out Vector2 p0, out Vector2 d0s);
            points.Add((p0, MiterAtArc(contour, s0, d0s)));
            for (int i = 0; i < contour.Points.Count; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (a > s0 + 0.0001f && a < L - 0.0001f)
                    points.Add((contour.Points[i].Position, ContourMiterAtVertex(contour, i)));
            }
            points.Add((contour.Points[0].Position, ContourMiterAtVertex(contour, 0))); // L point
            // from 0 to s1 (skip 0 point if same as L)
            for (int i = 1; i < contour.Points.Count; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (a > 0.0001f && a < s1 - 0.0001f)
                    points.Add((contour.Points[i].Position, ContourMiterAtVertex(contour, i)));
            }
            if (s1 > 0.0001f)
            {
                SampleContour(contour, s1, out Vector2 p1, out Vector2 d1s);
                points.Add((p1, MiterAtArc(contour, s1, d1s)));
            }
            if (points.Count < 2) return;
            int baseVi = verts.Count;
            for (int i = 0; i < points.Count; i++)
            {
                AddStripVertex(verts, normals, uvs, points[i].pos, points[i].miter);
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                AddStripQuad(tris, baseVi + i * 2);
            }
        }

        private void BuildDashedOutlineMesh(List<GridHighlightContourBuilder.Contour> contours, float halfWidthWorld,
            float dashLenWorld, float gapLenWorld, float periodWorld, float offsetWorld,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            for (int c = 0; c < contours.Count; c++)
            {
                var contour = contours[c];
                int n = contour.Points.Count;
                if (n < 3) continue;
                float L = contour.TotalLength;
                if (L <= 0.0001f) continue;

                // Normalize offset into [0, period)
                float off = offsetWorld % periodWorld;
                if (off < 0f) off += periodWorld;

                // Find first dash start
                float dashStart = -off;
                while (dashStart + dashLenWorld < 0f) dashStart += periodWorld;
                while (dashStart > 0f) dashStart -= periodWorld;

                for (float s = dashStart; s < L; s += periodWorld)
                {
                    float ds0 = s;
                    float ds1 = s + dashLenWorld;
                    if (ds1 <= 0f) continue;
                    if (ds0 >= L) break;

                    if (ds0 < 0f && ds1 > L)
                    {
                        BuildSolidOutlineMeshSingle(contour, verts, normals, uvs, tris);
                        break;
                    }

                    if (ds0 < 0f)
                    {
                        // Wraps across 0: [L+ds0, L] + [0, ds1]
                        EmitContourStripWrapped(contour, L + ds0, ds1, L, verts, normals, uvs, tris);
                    }
                    else if (ds1 > L)
                    {
                        // Wraps across L: [ds0, L] + [0, ds1-L]
                        EmitContourStripWrapped(contour, ds0, ds1 - L, L, verts, normals, uvs, tris);
                    }
                    else
                    {
                        EmitContourStrip(contour, ds0, ds1, halfWidthWorld, verts, normals, uvs, tris);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            ClearAllLayers();
        }
    }
}
