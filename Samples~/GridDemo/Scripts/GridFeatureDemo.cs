using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class GridFeatureDemo : MonoBehaviour
    {
        [Serializable]
        private class DemoPage
        {
            public string id;
            public string title;
            [TextArea(3, 8)] public string description;
            public float cameraSize;
            public bool hover;
            public bool selection;
            public bool showCoordinates;
        }

        private const string HoverLayer = "Hover";
        private const string SelectionLayer = "Selection";
        private const string StaticLayer = "Static";
        private const string AreaLayer = "Area";

        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridHighlightRenderer highlightRenderer;

        [Header("Scene UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private RectTransform controlsContent;
        [SerializeField] private Button[] navButtons;

        private readonly HashSet<Vector2Int> selectedCells = new HashSet<Vector2Int>();
        private readonly List<string> layerIds = new List<string>();

        private int currentPage = -1;

        // Shared params
        private int boundsMode; // 0 finite, 1 infinite
        private float cellSize = 1f;
        private int majorEvery = 5;
        private bool showBoundary = true;
        private bool showGrid = true;
        private bool showMajor = true;
        private bool showAxisX = true;
        private bool showAxisY = true;
        private float majorWidth = 1.8f;
        private float originOffset;
        private float minCellPixel = 4f;

        // Highlight params
        private bool hoverVisible = true;
        private bool selectionVisible = true;
        private bool staticVisible = true;
        private bool hasHover;
        private Vector2Int hoverCell;
        private bool draggingArea;
        private Vector2Int dragStart;
        private Vector2Int dragCurrent;

        // Style params
        private bool fillEnabled = true;
        private bool outlineEnabled = true;
        private float outlineWidth = 2f;
        private float opacity = 1f;
        private int colorPreset;
        private int gridColorPreset;
        private bool dashEnabled;
        private float dashLength = 6f;
        private float dashGap = 4f;
        private float dashOffset;
        private bool dashAnimate;
        private float dashSpeed = 12f;
        private bool dashClockwise = true;
        private int outlineMode; // 0 MaskLocal, 1 Sdf, 2 GeometryArcLength
        private int outlineCornerStyle; // 0 Round, 1 Chamfer, 2 Square
        private float outlineCornerRadius = 0f;

        // Bounds edit
        private enum BoundsHandle { None, Left, Right, Bottom, Top, BottomLeft, BottomRight, TopLeft, TopRight }
        private BoundsHandle hoverBoundsHandle = BoundsHandle.None;
        private BoundsHandle dragBoundsHandle = BoundsHandle.None;
        private Vector2Int dragStartMinCell;
        private Vector2Int dragStartSize;
        private Vector3 dragStartWorld;
        private Texture2D cursorEW;
        private Texture2D cursorNS;
        private Texture2D cursorNESW;
        private Texture2D cursorNWSE;
        private bool cursorsLoaded;

        private static readonly Color[] PresetFills =
        {
            GridDemoTheme.SelectionFill, GridDemoTheme.AreaFill, GridDemoTheme.HoverFill,
            new Color(0.80f, 0.36f, 0.18f, 0.12f), new Color(0.27f, 0.65f, 0.35f, 0.12f)
        };
        private static readonly Color[] PresetOutlines =
        {
            GridDemoTheme.SelectionOutline, GridDemoTheme.AreaOutline, GridDemoTheme.HoverOutline,
            new Color(0.80f, 0.36f, 0.18f, 0.95f), new Color(0.16f, 0.49f, 0.23f, 0.95f)
        };
        private static readonly string[] PresetNames = { "Grass", "Sage", "Mint", "Amber", "DeepGrass" };
        private static readonly string[] GridColorNames = { "Theme", "DCC-Dark", "DCC-Light" };

        // UI theme aliases (single source: GridDemoTheme)
        private static Color BgPanel => GridDemoTheme.PanelBackground;
        private static Color BgPanel2 => GridDemoTheme.PanelSubtle;
        private static Color BgSelect => GridDemoTheme.Accent;
        private static Color BgHover => GridDemoTheme.BorderSubtle;
        private static Color BorderColor => GridDemoTheme.Border;
        private static Color TextMain => GridDemoTheme.Text;
        private static Color TextDim => GridDemoTheme.TextMuted;
        private static Color Accent => GridDemoTheme.AccentText;
        private static Color White => Color.white;

        private readonly DemoPage[] pages =
        {
            new DemoPage{ id="quickstart",   title="Quick Start",      description="Minimal setup.\n\n• Grid visible\n• Cell size\n• Major on/off + interval\n\nDefault: Infinite bounds.", cameraSize=9f },
            new DemoPage{ id="cell-offset",  title="Cell & Offset",    description="Grid layout.\n\n• Cell size\n• Origin offset\n• LOD min pixel size\n\nDefault: Infinite bounds.", cameraSize=9f },
            new DemoPage{ id="axes",         title="Axes",             description="Axis control.\n\n• X/Y show/hide\n• Axis width/color come from settings\n\nDefault: Infinite bounds.", cameraSize=9f },
            new DemoPage{ id="major",        title="Major Lines",      description="Major grid lines.\n\n• Major on/off\n• Major interval\n• Major width\n\nDefault: Infinite bounds.", cameraSize=9f },
            new DemoPage{ id="bounds",       title="Bounds",           description="Bounds and boundary.\n\n• Finite/Infinite\n• Boundary on/off\n• Drag edges/corners to resize in Finite\n\nDefault: Finite.", cameraSize=8.5f, showCoordinates=true },
            new DemoPage{ id="coords",       title="Coordinates",      description="Coordinate conversion.\n\n• Hover cell\n• World/cell conversion\n• In-bounds check\n\nDefault: Finite.", cameraSize=8.5f, hover=true, showCoordinates=true },
            new DemoPage{ id="highlights",   title="Highlights",       description="Highlight layers.\n\n• Hover / Selection / Static\n• Click select, Shift-drag area\n\nDefault: Finite.", cameraSize=10f, hover=true, selection=true },
            new DemoPage{ id="style-dash",   title="Style & Dash",     description="Highlight style.\n\n• Fill/Outline/Opacity/Color\n• Dash/animate/speed\n• Outline mode\n\nDefault: Finite.", cameraSize=7f, hover=true },
        };
        private void OnEnable()
        {
            EnsureSetup();
            BindNavButtons();
            if (currentPage < 0) SelectPage(0);
            else SelectPage(currentPage);
        }

        private void OnDisable()
        {
            ClearHighlightState();
        }

        private void Update()
        {
            UpdateInteraction();
            UpdateBoundsEditInteraction();
            UpdateStats();
        }

        private void EnsureSetup()
        {
            Camera cam = GetComponent<Camera>();
            cam.orthographic = true;
            if (cam.orthographicSize <= 0.01f) cam.orthographicSize = 8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GridDemoTheme.Background;
            if (cam.transform.position == Vector3.zero)
                cam.transform.position = new Vector3(0f, 0f, -10f);

            if (GetComponent<SimpleGridCameraController>() == null)
                gameObject.AddComponent<SimpleGridCameraController>();

            if (gridRenderer == null) gridRenderer = GetComponent<GridRenderer>();
            if (gridRenderer == null) gridRenderer = gameObject.AddComponent<GridRenderer>();
            if (highlightRenderer == null) highlightRenderer = GetComponent<GridHighlightRenderer>();
            if (highlightRenderer == null) highlightRenderer = gameObject.AddComponent<GridHighlightRenderer>();
        }



        private void BindNavButtons()
        {
            if (navButtons == null) return;
            for (int i = 0; i < navButtons.Length; i++)
            {
                int idx = i;
                var btn = navButtons[i];
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectPage(idx));
            }
        }

        private void SelectPage(int index)
        {
            if (index < 0 || index >= pages.Length) return;
            currentPage = index;
            if (navButtons != null)
            for (int i = 0; i < navButtons.Length; i++)
            {
                bool selected = i == index;
                var btn = navButtons[i];
                if (btn == null) continue;
                var img = btn.GetComponent<Image>();
                if (img != null) img.color = selected ? BgSelect : BgPanel2;
                var txt = btn.GetComponentInChildren<TMP_Text>();
                if (txt != null) txt.color = selected ? White : TextMain;
                var colors = btn.colors;
                colors.normalColor = selected ? BgSelect : BgPanel2;
                colors.highlightedColor = selected ? BgSelect : BgHover;
                colors.selectedColor = selected ? BgSelect : BgPanel2;
                colors.pressedColor = BgSelect;
                btn.colors = colors;
            }
            var p = pages[index];
            if (titleText != null) titleText.text = p.title;
            if (descText != null) descText.text = p.description;
            ApplyPageDefaults(p.id);
            BuildPage(p.id);
            BuildControls();
        }

        private void ApplyPageDefaults(string id)
        {
            ResetCommon();
            switch (id)
            {
                case "quickstart":
                    boundsMode = 1; break;
                case "cell-offset":
                    boundsMode = 1; originOffset = 0.25f; minCellPixel = 6f; break;
                case "axes":
                    boundsMode = 1; showAxisX = true; showAxisY = true; break;
                case "major":
                    boundsMode = 1; showMajor = true; majorEvery = 5; majorWidth = 1.8f; break;
                case "bounds":
                    boundsMode = 0; showBoundary = true; break;
                case "coords":
                    boundsMode = 0; break;
                case "highlights":
                    boundsMode = 0; break;
                case "style-dash":
                    boundsMode = 0; fillEnabled = true; outlineEnabled = true; outlineWidth = 4f; opacity = 1f; colorPreset = 0; dashEnabled = true; dashAnimate = true; dashLength = 8f; dashGap = 5f; dashSpeed = 18f; break;
            }
        }

        private void ResetCommon()
        {
            boundsMode = 1; cellSize = 1f; majorEvery = 5; showBoundary = true; showGrid = true; showMajor = true; showAxisX = true; showAxisY = true; majorWidth = 1.8f; originOffset = 0f; minCellPixel = 4f;
            hoverVisible = true; selectionVisible = true; staticVisible = true;
            hasHover = false; draggingArea = false;
            selectedCells.Clear();
            fillEnabled = true; outlineEnabled = true; outlineWidth = 2f; opacity = 1f; colorPreset = 0; gridColorPreset = 0;
            dashEnabled = false; dashLength = 6f; dashGap = 4f; dashOffset = 0f; dashAnimate = false; dashSpeed = 12f; dashClockwise = true;
            outlineMode = 0;
            outlineCornerStyle = 0; outlineCornerRadius = 0f;
        }

        private void BuildPage(string id)
        {
            ClearHighlightState();
            ConfigureCameraForPage();
            ApplyGridSettings();

            switch (id)
            {
                case "quickstart": BuildQuickStart(); break;
                case "cell-offset": /* grid only */ break;
                case "axes": /* grid only */ break;
                case "major": /* grid only */ break;
                case "bounds": BuildBoundsPage(); break;
                case "coords": BuildCoordsPage(); break;
                case "highlights": BuildHighlights(); break;
                case "style-dash": BuildStyleDashPage(); break;
            }
        }

        private void ConfigureCameraForPage()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = GridDemoTheme.Background;
            float targetSize = (currentPage >= 0 && currentPage < pages.Length) ? pages[currentPage].cameraSize : 8.5f;
            cam.orthographicSize = targetSize;
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void ApplyGridSettings()
        {
            if (gridRenderer == null) return;
            GridSettings s = gridRenderer.Settings;
            s.boundsMode = boundsMode == 0 ? GridBoundsMode.Finite : GridBoundsMode.Infinite;
            s.minCell = new Vector2Int(-8, -5);
            s.sizeInCells = new Vector2Int(16, 10);
            s.cellSizeX = cellSize;
            s.cellSizeY = cellSize;
            s.origin = new Vector2(originOffset, originOffset);
            s.majorLineEvery = Mathf.Max(1, majorEvery);
            s.showMajor = showMajor;
            s.showAxisX = showAxisX;
            s.showAxisY = showAxisY;
            s.minorLineWidth = 1.0f;
            s.majorLineWidth = Mathf.Max(0.001f, majorWidth);
            s.boundaryLineWidth = 2.2f;
            s.minimumCellPixelSize = Mathf.Max(0.1f, minCellPixel);
            ApplyGridColorPreset(s);
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.GridVisible = showGrid;
            gridRenderer.ShowBoundary = showBoundary && s.boundsMode != GridBoundsMode.Infinite;
        }

        private void ApplyGridColorPreset(GridSettings s)
        {
            switch (gridColorPreset)
            {
                case 1: // DCC-Dark
                    s.minorLineColor = new Color(0.45f, 0.47f, 0.50f, 0.22f);
                    s.majorLineColor = new Color(0.62f, 0.65f, 0.68f, 0.38f);
                    s.boundaryColor = new Color(0.82f, 0.84f, 0.88f, 0.90f);
                    s.axisXColor = new Color(0.84f, 0.28f, 0.28f, 0.95f);
                    s.axisYColor = new Color(0.36f, 0.74f, 0.38f, 0.95f);
                    break;
                case 2: // DCC-Light
                    s.minorLineColor = new Color(0.35f, 0.40f, 0.45f, 0.18f);
                    s.majorLineColor = new Color(0.25f, 0.32f, 0.38f, 0.32f);
                    s.boundaryColor = new Color(0.18f, 0.24f, 0.30f, 0.75f);
                    s.axisXColor = new Color(0.78f, 0.22f, 0.22f, 0.95f);
                    s.axisYColor = new Color(0.20f, 0.56f, 0.24f, 0.95f);
                    break;
                default: // Theme
                    s.minorLineColor = GridDemoTheme.MinorLine;
                    s.majorLineColor = GridDemoTheme.MajorLine;
                    s.boundaryColor = GridDemoTheme.Boundary;
                    s.axisXColor = new Color(0.84f, 0.28f, 0.28f, 0.95f);
                    s.axisYColor = new Color(0.36f, 0.74f, 0.38f, 0.95f);
                    break;
            }
        }

        private void ApplyGridParams()
        {
            ApplyGridSettings();
        }

        private void ClearHighlightState()
        {
            selectedCells.Clear();
            hasHover = false; draggingArea = false;
            if (highlightRenderer == null) return;
            highlightRenderer.ClearAllLayers();
        }

        private GridHighlightStyle MakeStyle(Color fill, Color outline, float width)
        {
            return new GridHighlightStyle
            {
                fillEnabled = fillEnabled,
                fillColor = fill,
                outlineEnabled = outlineEnabled,
                outlineColor = outline,
                outlineWidth = width,
                opacity = opacity,
                outlineDashEnabled = dashEnabled,
                outlineDashLength = dashLength,
                outlineDashGap = dashGap,
                outlineDashOffset = dashOffset,
                outlineDashAnimate = dashAnimate,
                outlineDashSpeed = dashSpeed,
                outlineDashClockwise = dashClockwise,
                outlineRenderMode = (GridHighlightOutlineRenderMode)outlineMode,
                outlineCornerStyle = (GridHighlightOutlineCornerStyle)outlineCornerStyle,
                outlineCornerRadius = outlineCornerRadius
            };
        }

        private void BuildQuickStart()
        {
            highlightRenderer.CreateLayer(SelectionLayer, MakeStyle(GridDemoTheme.SelectionFill, GridDemoTheme.SelectionOutline, 2f));
            highlightRenderer.SetCells(SelectionLayer, new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) });
        }

        private void BuildBoundsPage()
        {
            // Bounds edited by edge/corner drag in scene view.
        }

        private void BuildCoordsPage()
        {
            highlightRenderer.CreateLayer(HoverLayer, MakeStyle(GridDemoTheme.HoverFill, GridDemoTheme.HoverOutline, 2f));
        }

        private void BuildHighlights()
        {
            highlightRenderer.CreateLayer(HoverLayer, MakeStyle(GridDemoTheme.HoverFill, GridDemoTheme.HoverOutline, 2f));
            highlightRenderer.CreateLayer(SelectionLayer, MakeStyle(GridDemoTheme.SelectionFill, GridDemoTheme.SelectionOutline, 2f));
            highlightRenderer.CreateLayer(StaticLayer, MakeStyle(GridDemoTheme.StaticFill, GridDemoTheme.StaticOutline, 2f));
            var cells = new List<Vector2Int>();
            for (int x = -7; x <= -4; x++) for (int y = 2; y <= 3; y++) cells.Add(new Vector2Int(x, y));
            for (int x = 4; x <= 6; x++) cells.Add(new Vector2Int(x, -3));
            highlightRenderer.SetCells(StaticLayer, cells);
            highlightRenderer.SetLayerVisible(StaticLayer, staticVisible);
        }

        private void BuildStyleDashPage()
        {
            highlightRenderer.CreateLayer(HoverLayer, MakeStyle(GridDemoTheme.HoverFill, GridDemoTheme.HoverOutline, 2f));
            highlightRenderer.CreateLayer(SelectionLayer, MakeStyle(PresetFills[colorPreset], PresetOutlines[colorPreset], outlineWidth));
            highlightRenderer.SetCells(SelectionLayer, new[] {
                new Vector2Int(-2,-1), new Vector2Int(-1,-1), new Vector2Int(0,-1),
                new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0),
                new Vector2Int(0,1), new Vector2Int(1,1)
            });
            highlightRenderer.CreateLayer(AreaLayer, MakeStyle(GridDemoTheme.AreaFill, GridDemoTheme.AreaOutline, outlineWidth));
            highlightRenderer.SetCells(AreaLayer, new[] { new Vector2Int(-5, 2), new Vector2Int(-4, 2), new Vector2Int(-4, 3) });
            RefreshStyles();
        }
        // ========================= Controls =========================
        private void BuildControls()
        {
            if (controlsContent == null) return;
            if (currentPage < 0 || currentPage >= pages.Length) return;
            foreach (Transform c in controlsContent) DestroyObj(c.gameObject);
            var page = pages[currentPage];
            var id = page.id;

            bool infinitePage = id == "quickstart" || id == "cell-offset" || id == "axes" || id == "major";
            bool finitePage = id == "coords" || id == "highlights" || id == "style-dash";

            if (id == "bounds")
                CreateEnumControl("Bounds", new[] { "Finite", "Infinite" }, () => boundsMode, v => { boundsMode = v; ApplyGridParams(); BuildPage(id); BuildControls(); });
            else if (finitePage)
                CreateEnumControl("Bounds", new[] { "Finite" }, () => 0, _ => { });
            else if (infinitePage)
                CreateEnumControl("Bounds", new[] { "Infinite" }, () => 0, _ => { });

            CreateEnumControl("Grid", new[] { "Off", "On" }, () => showGrid ? 1 : 0, v => { showGrid = v == 1; ApplyGridParams(); });
            if (id == "quickstart" || id == "cell-offset" || id == "axes" || id == "major" || id == "bounds")
                CreateEnumControl("GColor", GridColorNames, () => gridColorPreset, v => { gridColorPreset = v; ApplyGridParams(); });

            if (id == "quickstart" || id == "cell-offset" || id == "axes" || id == "major" || id == "bounds")
                CreateFloatControl("CellSize", () => cellSize, v => { cellSize = Mathf.Clamp(v, 0.2f, 4f); ApplyGridParams(); }, 0.1f);

            if (id == "quickstart" || id == "major" || id == "bounds" || id == "cell-offset")
                CreateIntControl("MajorN", () => majorEvery, v => { majorEvery = Mathf.Clamp(v, 1, 20); ApplyGridParams(); }, 1);

            if (id == "quickstart" || id == "major" || id == "bounds")
                CreateEnumControl("Major", new[] { "Off", "On" }, () => showMajor ? 1 : 0, v => { showMajor = v == 1; ApplyGridParams(); });

            if (id == "major")
                CreateFloatControl("MajorW", () => majorWidth, v => { majorWidth = Mathf.Clamp(v, 0.5f, 6f); ApplyGridParams(); }, 0.1f);

            if (id == "axes")
            {
                CreateEnumControl("AxisX", new[] { "Off", "On" }, () => showAxisX ? 1 : 0, v => { showAxisX = v == 1; ApplyGridParams(); });
                CreateEnumControl("AxisY", new[] { "Off", "On" }, () => showAxisY ? 1 : 0, v => { showAxisY = v == 1; ApplyGridParams(); });
            }

            if (id == "cell-offset")
            {
                CreateFloatControl("Origin", () => originOffset, v => { originOffset = Mathf.Clamp(v, -2f, 2f); ApplyGridParams(); }, 0.1f);
                CreateFloatControl("MinPx", () => minCellPixel, v => { minCellPixel = Mathf.Clamp(v, 1f, 64f); ApplyGridParams(); }, 1f);
            }

            if (id == "bounds")
            {
                CreateEnumControl("Boundary", new[] { "Off", "On" }, () => showBoundary ? 1 : 0, v => { showBoundary = v == 1; ApplyGridParams(); });
                if (boundsMode == 0)
                {
                    var bRow = CreateRow("BReset");
                    CreateSmallButton(bRow, "Reset", () => { var s = gridRenderer.Settings; s.boundsMode = GridBoundsMode.Finite; s.minCell = new Vector2Int(-8, -5); s.sizeInCells = new Vector2Int(16, 10); s.Validate(); gridRenderer.SetSettings(s); });
                }
            }

            if (id == "coords" || id == "highlights")
            {
                CreateEnumControl("Hover", new[] { "Off", "On" }, () => hoverVisible ? 1 : 0, v => { hoverVisible = v == 1; if (!hoverVisible && highlightRenderer != null) highlightRenderer.ClearLayer(HoverLayer); });
            }
            if (id == "highlights")
            {
                CreateEnumControl("Select", new[] { "Off", "On" }, () => selectionVisible ? 1 : 0, v => { selectionVisible = v == 1; if (highlightRenderer != null) highlightRenderer.SetLayerVisible(SelectionLayer, selectionVisible); });
                CreateEnumControl("Static", new[] { "Off", "On" }, () => staticVisible ? 1 : 0, v => { staticVisible = v == 1; if (highlightRenderer != null) highlightRenderer.SetLayerVisible(StaticLayer, staticVisible); });
                CreateEnumControl("Sel", new[] { "Clear" }, () => -1, _ => { selectedCells.Clear(); highlightRenderer?.ClearLayer(SelectionLayer); });
                CreateEnumControl("Area", new[] { "Clear" }, () => -1, _ => { draggingArea = false; highlightRenderer?.ClearLayer(AreaLayer); });
            }

            if (id == "style-dash")
            {
                CreateEnumControl("Fill", new[] { "Off", "On" }, () => fillEnabled ? 1 : 0, v => { fillEnabled = v == 1; RefreshStyles(); });
                CreateEnumControl("Outline", new[] { "Off", "On" }, () => outlineEnabled ? 1 : 0, v => { outlineEnabled = v == 1; RefreshStyles(); });
                CreateFloatControl("OutW", () => outlineWidth, v => { outlineWidth = Mathf.Clamp(v, 0f, 20f); RefreshStyles(); }, 0.5f);
                CreateFloatControl("Opacity", () => opacity, v => { opacity = Mathf.Clamp01(v); RefreshStyles(); }, 0.05f);
                CreateEnumControl("Color", PresetNames, () => colorPreset, v => { colorPreset = v; RefreshStyles(); });
                CreateEnumControl("Dash", new[] { "Off", "On" }, () => dashEnabled ? 1 : 0, v => { dashEnabled = v == 1; RefreshStyles(); });
                CreateFloatControl("DashL", () => dashLength, v => { dashLength = Mathf.Clamp(v, 1f, 40f); RefreshStyles(); }, 1f);
                CreateFloatControl("DashG", () => dashGap, v => { dashGap = Mathf.Clamp(v, 1f, 40f); RefreshStyles(); }, 1f);
                CreateEnumControl("Anim", new[] { "Off", "On" }, () => dashAnimate ? 1 : 0, v => { dashAnimate = v == 1; RefreshStyles(); });
                CreateFloatControl("Speed", () => dashSpeed, v => { dashSpeed = Mathf.Clamp(v, 0f, 100f); RefreshStyles(); }, 1f);
                CreateEnumControl("Mode", new[] { "Mask", "Sdf", "Arc" }, () => outlineMode, v => { outlineMode = v; RefreshStyles(); BuildControls(); });
                if (outlineMode == 1)
                {
                    CreateEnumControl("Corner", new[] { "Round", "Chamfer", "Square" }, () => outlineCornerStyle, v => { outlineCornerStyle = v; RefreshStyles(); });
                    CreateFloatControl("CRadius", () => outlineCornerRadius, v => { outlineCornerRadius = Mathf.Clamp(v, 0f, 20f); RefreshStyles(); }, 0.5f);
                }
            }

            var resetRow = CreateRow("Reset");
            CreateSmallButton(resetRow, "Reset", () => SelectPage(currentPage));
        }

        private void RefreshStyles()
        {
            if (highlightRenderer == null) return;
            highlightRenderer.GetLayerIds(layerIds);
            Color presetFill = PresetFills[Mathf.Clamp(colorPreset, 0, PresetFills.Length - 1)];
            Color presetOutline = PresetOutlines[Mathf.Clamp(colorPreset, 0, PresetOutlines.Length - 1)];
            for (int i = 0; i < layerIds.Count; i++)
            {
                string lid = layerIds[i];
                if (!highlightRenderer.TryGetLayerStyle(lid, out var st)) continue;
                st.fillEnabled = fillEnabled;
                st.outlineEnabled = outlineEnabled;
                st.outlineWidth = outlineWidth;
                st.opacity = opacity;

                // Preserve layer identity colors. Preset applies to interactive/selection-style layers.
                if (lid == StaticLayer)
                {
                    st.fillColor = GridDemoTheme.StaticFill;
                    st.outlineColor = GridDemoTheme.StaticOutline;
                }
                else if (lid == AreaLayer)
                {
                    st.fillColor = GridDemoTheme.AreaFill;
                    st.outlineColor = GridDemoTheme.AreaOutline;
                }
                else
                {
                    st.fillColor = presetFill;
                    st.outlineColor = presetOutline;
                }

                st.outlineDashEnabled = dashEnabled;
                st.outlineDashLength = dashLength;
                st.outlineDashGap = dashGap;
                st.outlineDashOffset = dashOffset;
                st.outlineDashAnimate = dashAnimate;
                st.outlineDashSpeed = dashSpeed;
                st.outlineDashClockwise = dashClockwise;
                st.outlineRenderMode = (GridHighlightOutlineRenderMode)outlineMode;
                st.outlineCornerStyle = (GridHighlightOutlineCornerStyle)outlineCornerStyle;
                st.outlineCornerRadius = outlineCornerRadius;
                highlightRenderer.SetLayerStyle(lid, st);
            }
        }

        // ========================= Interaction =========================
        private void UpdateInteraction()
        {
            if (gridRenderer == null || highlightRenderer == null) return;
            var page = pages[Mathf.Clamp(currentPage, 0, pages.Length - 1)];
            bool hoverPage = page.hover;
            bool selectPage = page.selection;

            hasHover = gridRenderer.Coordinates.TryScreenToCell(gridRenderer.TargetCamera, Input.mousePosition, 0f, out hoverCell);
            if (hoverPage && hoverVisible)
            {
                if (!highlightRenderer.HasLayer(HoverLayer))
                    highlightRenderer.CreateLayer(HoverLayer, MakeStyle(GridDemoTheme.HoverFill, GridDemoTheme.HoverOutline, 2f));
                if (hasHover) highlightRenderer.SetSingleCell(HoverLayer, hoverCell);
                else highlightRenderer.ClearLayer(HoverLayer);
            }

            if (selectPage)
            {
                if (Input.GetMouseButtonDown(0) && hasHover)
                {
                    if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    {
                        draggingArea = true; dragStart = hoverCell; dragCurrent = hoverCell;
                        if (!highlightRenderer.HasLayer(AreaLayer))
                            highlightRenderer.CreateLayer(AreaLayer, MakeStyle(GridDemoTheme.AreaFill, GridDemoTheme.AreaOutline, 2f));
                        highlightRenderer.SetLayerVisible(AreaLayer, true);
                        highlightRenderer.SetSingleCell(AreaLayer, hoverCell);
                    }
                    else
                    {
                        if (!selectedCells.Add(hoverCell)) selectedCells.Remove(hoverCell);
                        highlightRenderer.SetCells(SelectionLayer, selectedCells);
                    }
                }
                if (draggingArea)
                {
                    if (hasHover) dragCurrent = hoverCell;
                    GetRange(dragStart, dragCurrent, out Vector2Int rmin, out Vector2Int rmax);
                    var preview = new List<Vector2Int>();
                    for (int y = rmin.y; y <= rmax.y; y++)
                        for (int x = rmin.x; x <= rmax.x; x++)
                        {
                            var c = new Vector2Int(x, y);
                            if (gridRenderer.Coordinates.IsInsideBounds(c)) preview.Add(c);
                        }
                    if (!highlightRenderer.HasLayer(AreaLayer))
                        highlightRenderer.CreateLayer(AreaLayer, MakeStyle(GridDemoTheme.AreaFill, GridDemoTheme.AreaOutline, 2f));
                    highlightRenderer.SetCells(AreaLayer, preview);
                }
                if (Input.GetMouseButtonUp(0) && draggingArea)
                {
                    draggingArea = false;
                    GetRange(dragStart, dragCurrent, out Vector2Int min, out Vector2Int max);
                    for (int y = min.y; y <= max.y; y++)
                        for (int x = min.x; x <= max.x; x++)
                        {
                            var c = new Vector2Int(x, y);
                            if (gridRenderer.Coordinates.IsInsideBounds(c)) selectedCells.Add(c);
                        }
                    highlightRenderer.SetCells(SelectionLayer, selectedCells);
                    highlightRenderer.ClearLayer(AreaLayer);
                }
            }
        }

        private static void GetRange(Vector2Int a, Vector2Int b, out Vector2Int min, out Vector2Int max)
        {
            min = new Vector2Int(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
            max = new Vector2Int(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private void UpdateStats()
        {
            if (statsText == null || gridRenderer == null || highlightRenderer == null) return;
            var s = gridRenderer.Settings;
            string hover = hasHover ? $"{hoverCell.x},{hoverCell.y}" : "none";
            highlightRenderer.GetLayerIds(layerIds);
            int total = 0; for (int i = 0; i < layerIds.Count; i++) total += highlightRenderer.GetLayerCellCount(layerIds[i]);

            string text =
                $"Grid: {(gridRenderer.GridVisible ? "On" : "Off")}  Bounds: {s.boundsMode}\n" +
                $"Cell: {s.cellSizeX:0.##}  Major: {s.majorLineEvery}  MinPx: {s.minimumCellPixelSize:0.#}\n" +
                $"Origin: {s.origin.x:0.##},{s.origin.y:0.##}  Boundary: {gridRenderer.ShowBoundary}\n" +
                $"Hover: {hover}  Selected: {selectedCells.Count}\n" +
                $"Layers: {layerIds.Count}  Cells: {total}\n" +
                $"OutlineMode: {(GridHighlightOutlineRenderMode)outlineMode}\n" +
                $"Dash: {dashEnabled}  W: {outlineWidth:0.#}px  Opacity: {opacity:0.##}\n" +
                $"Camera: MMB pan, Wheel zoom, R reset";

            var page = (currentPage >= 0 && currentPage < pages.Length) ? pages[currentPage] : null;
            if (page != null && page.showCoordinates)
            {
                Vector2 screen = Input.mousePosition;
                Vector3 world = ScreenToWorldOnPlane(screen);
                string cellStr = hasHover ? $"{hoverCell.x},{hoverCell.y}" : "none";
                string centerStr = "none";
                string insideStr = "n/a";
                if (hasHover)
                {
                    Vector3 center = gridRenderer.Coordinates.GetCellCenterWorld(hoverCell);
                    centerStr = $"{center.x:0.###},{center.y:0.###}";
                    insideStr = gridRenderer.Coordinates.IsInsideBounds(hoverCell) ? "yes" : "no";
                }
                Vector2 min = s.WorldMin;
                Vector2 max = s.WorldMax;
                text +=
                    $"\n\nCoordinates\n" +
                    $"Screen: {screen.x:0},{screen.y:0}\n" +
                    $"World: {world.x:0.###},{world.y:0.###}\n" +
                    $"Cell: {cellStr}\n" +
                    $"CellCenter: {centerStr}\n" +
                    $"InsideBounds: {insideStr}\n" +
                    $"WorldMin: {min.x:0.###},{min.y:0.###}\n" +
                    $"WorldMax: {max.x:0.###},{max.y:0.###}";
            }

            statsText.text = text;
        }        // ========================= Bounds Edit =========================
        private bool IsBoundsEditActive()
        {
            return currentPage >= 0 && pages[currentPage].id == "bounds" && gridRenderer != null && gridRenderer.Settings.boundsMode == GridBoundsMode.Finite;
        }

        private void ClearBoundsInteraction()
        {
            hoverBoundsHandle = BoundsHandle.None;
            dragBoundsHandle = BoundsHandle.None;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        private BoundsHandle HitTestBoundsHandle(Vector2 screenPos)
        {
            if (gridRenderer == null) return BoundsHandle.None;
            GridSettings s = gridRenderer.Settings;
            Camera cam = gridRenderer.TargetCamera != null ? gridRenderer.TargetCamera : GetComponent<Camera>();
            if (cam == null) return BoundsHandle.None;

            Vector3 bl = cam.WorldToScreenPoint(new Vector3(s.WorldMin.x, s.WorldMin.y, 0f));
            Vector3 br = cam.WorldToScreenPoint(new Vector3(s.WorldMax.x, s.WorldMin.y, 0f));
            Vector3 tl = cam.WorldToScreenPoint(new Vector3(s.WorldMin.x, s.WorldMax.y, 0f));
            Vector3 tr = cam.WorldToScreenPoint(new Vector3(s.WorldMax.x, s.WorldMax.y, 0f));

            float minX = Mathf.Min(bl.x, tr.x);
            float maxX = Mathf.Max(bl.x, tr.x);
            float minY = Mathf.Min(bl.y, tr.y);
            float maxY = Mathf.Max(bl.y, tr.y);
            const float edgeThreshold = 10f;

            bool nearL = Mathf.Abs(screenPos.x - minX) <= edgeThreshold;
            bool nearR = Mathf.Abs(screenPos.x - maxX) <= edgeThreshold;
            bool nearB = Mathf.Abs(screenPos.y - minY) <= edgeThreshold;
            bool nearT = Mathf.Abs(screenPos.y - maxY) <= edgeThreshold;
            bool withinX = screenPos.x >= minX - edgeThreshold && screenPos.x <= maxX + edgeThreshold;
            bool withinY = screenPos.y >= minY - edgeThreshold && screenPos.y <= maxY + edgeThreshold;

            if (nearL && nearB && withinX && withinY) return BoundsHandle.BottomLeft;
            if (nearR && nearB && withinX && withinY) return BoundsHandle.BottomRight;
            if (nearL && nearT && withinX && withinY) return BoundsHandle.TopLeft;
            if (nearR && nearT && withinX && withinY) return BoundsHandle.TopRight;
            if (nearL && withinY) return BoundsHandle.Left;
            if (nearR && withinY) return BoundsHandle.Right;
            if (nearB && withinX) return BoundsHandle.Bottom;
            if (nearT && withinX) return BoundsHandle.Top;
            return BoundsHandle.None;
        }

        private void UpdateBoundsEditInteraction()
        {
            if (!IsBoundsEditActive())
            {
                if (hoverBoundsHandle != BoundsHandle.None || dragBoundsHandle != BoundsHandle.None)
                    ClearBoundsInteraction();
                return;
            }

            Vector2 mouse = Input.mousePosition;
            if (dragBoundsHandle == BoundsHandle.None)
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                hoverBoundsHandle = overUI ? BoundsHandle.None : HitTestBoundsHandle(mouse);
                ApplyBoundsCursor(hoverBoundsHandle);
                if (!overUI && Input.GetMouseButtonDown(0) && hoverBoundsHandle != BoundsHandle.None)
                {
                    dragBoundsHandle = hoverBoundsHandle;
                    dragStartMinCell = gridRenderer.Settings.minCell;
                    dragStartSize = gridRenderer.Settings.sizeInCells;
                    dragStartWorld = ScreenToWorldOnPlane(mouse);
                }
            }
            else
            {
                ApplyBoundsCursor(dragBoundsHandle);
                if (Input.GetMouseButton(0))
                {
                    ApplyBoundsDrag(mouse);
                }
                if (Input.GetMouseButtonUp(0))
                {
                    dragBoundsHandle = BoundsHandle.None;
                    bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                    hoverBoundsHandle = overUI ? BoundsHandle.None : HitTestBoundsHandle(mouse);
                    ApplyBoundsCursor(hoverBoundsHandle);
                }
            }
        }

        private Vector3 ScreenToWorldOnPlane(Vector2 screenPos)
        {
            Camera cam = gridRenderer.TargetCamera != null ? gridRenderer.TargetCamera : GetComponent<Camera>();
            float d = Mathf.Abs(cam.transform.position.z - 0f);
            var w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, d));
            w.z = 0f;
            return w;
        }

        private void ApplyBoundsDrag(Vector2 mouse)
        {
            Vector3 world = ScreenToWorldOnPlane(mouse);
            Vector3 delta = world - dragStartWorld;
            GridSettings s = gridRenderer.Settings;
            Vector2 cellSizeVec = new Vector2(Mathf.Max(0.0001f, s.cellSizeX), Mathf.Max(0.0001f, s.cellSizeY));
            int dx = Mathf.RoundToInt(delta.x / cellSizeVec.x);
            int dy = Mathf.RoundToInt(delta.y / cellSizeVec.y);

            int minX = dragStartMinCell.x;
            int minY = dragStartMinCell.y;
            int maxX = dragStartMinCell.x + dragStartSize.x;
            int maxY = dragStartMinCell.y + dragStartSize.y;

            switch (dragBoundsHandle)
            {
                case BoundsHandle.Left: minX += dx; break;
                case BoundsHandle.Right: maxX += dx; break;
                case BoundsHandle.Bottom: minY += dy; break;
                case BoundsHandle.Top: maxY += dy; break;
                case BoundsHandle.BottomLeft: minX += dx; minY += dy; break;
                case BoundsHandle.BottomRight: maxX += dx; minY += dy; break;
                case BoundsHandle.TopLeft: minX += dx; maxY += dy; break;
                case BoundsHandle.TopRight: maxX += dx; maxY += dy; break;
            }

            if (maxX - minX < 1) { if (dragBoundsHandle == BoundsHandle.Left || dragBoundsHandle == BoundsHandle.BottomLeft || dragBoundsHandle == BoundsHandle.TopLeft) minX = maxX - 1; else maxX = minX + 1; }
            if (maxY - minY < 1) { if (dragBoundsHandle == BoundsHandle.Bottom || dragBoundsHandle == BoundsHandle.BottomLeft || dragBoundsHandle == BoundsHandle.BottomRight) minY = maxY - 1; else maxY = minY + 1; }

            s.boundsMode = GridBoundsMode.Finite;
            s.minCell = new Vector2Int(minX, minY);
            s.sizeInCells = new Vector2Int(Mathf.Max(1, maxX - minX), Mathf.Max(1, maxY - minY));
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.ShowBoundary = showBoundary;
        }

        private void EnsureCursors()
        {
            if (cursorsLoaded) return;
            cursorsLoaded = true;
            cursorEW = Resources.Load<Texture2D>("GridDemoCursors/aero_ew");
            cursorNS = Resources.Load<Texture2D>("GridDemoCursors/aero_ns");
            cursorNESW = Resources.Load<Texture2D>("GridDemoCursors/aero_nesw");
            cursorNWSE = Resources.Load<Texture2D>("GridDemoCursors/aero_nwse");
        }

        private void ApplyBoundsCursor(BoundsHandle handle)
        {
            EnsureCursors();
            Vector2 hotspot = new Vector2(16, 16);
            Texture2D tex = null;
            switch (handle)
            {
                case BoundsHandle.Left:
                case BoundsHandle.Right:
                    tex = cursorEW;
                    break;
                case BoundsHandle.Top:
                case BoundsHandle.Bottom:
                    tex = cursorNS;
                    break;
                case BoundsHandle.TopRight:
                case BoundsHandle.BottomLeft:
                    tex = cursorNESW;
                    break;
                case BoundsHandle.TopLeft:
                case BoundsHandle.BottomRight:
                    tex = cursorNWSE;
                    break;
            }
            if (tex != null)
                Cursor.SetCursor(tex, hotspot, CursorMode.Auto);
            else
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        // ========================= UI Helpers =========================
        private void CreateFloatControl(string label, Func<float> get, Action<float> set, float step = 0.5f)
        {
            var row = CreateRow(label);
            CreateSmallButton(row, "-", () => { set(get() - step); BuildControls(); });
            CreateValueLabel(row, get().ToString("0.##"));
            CreateSmallButton(row, "+", () => { set(get() + step); BuildControls(); });
        }

        private void CreateIntControl(string label, Func<int> get, Action<int> set, int step = 1)
        {
            var row = CreateRow(label);
            CreateSmallButton(row, "-", () => { set(get() - step); BuildControls(); });
            CreateValueLabel(row, get().ToString());
            CreateSmallButton(row, "+", () => { set(get() + step); BuildControls(); });
        }

        private void CreateEnumControl(string label, string[] options, Func<int> get, Action<int> set)
        {
            var row = CreateRow(label);
            var buttons = new Button[options.Length];
            var images = new Image[options.Length];
            var texts = new TMP_Text[options.Length];

            void Refresh()
            {
                int current = get();
                for (int j = 0; j < buttons.Length; j++)
                {
                    bool selected = current == j;
                    if (images[j] != null) images[j].color = selected ? BgSelect : BgPanel2;
                    if (texts[j] != null) texts[j].color = selected ? White : TextMain;
                    var cb = buttons[j].colors;
                    cb.normalColor = selected ? BgSelect : BgPanel2;
                    cb.highlightedColor = selected ? BgSelect : BgHover;
                    cb.selectedColor = selected ? BgSelect : BgPanel2;
                    cb.pressedColor = selected ? BgSelect : BgPanel2;
                    cb.disabledColor = BgPanel2;
                    cb.colorMultiplier = 1f;
                    cb.fadeDuration = 0.05f;
                    buttons[j].colors = cb;
                }
            }

            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                var btn = CreateSmallButton(row, options[i], () =>
                {
                    set(idx);
                    Refresh();
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                });
                buttons[i] = btn;
                images[i] = btn.GetComponent<Image>();
                texts[i] = btn.GetComponentInChildren<TMP_Text>();
            }

            Refresh();
        }

        private RectTransform CreateRow(string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(controlsContent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 30;
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4; hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.padding = new RectOffset(2, 2, 2, 2);
            var lbl = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            lbl.transform.SetParent(go.transform, false);
            var lblLE = lbl.GetComponent<LayoutElement>();
            lblLE.preferredWidth = 64;
            lblLE.preferredHeight = 26;
            var t = lbl.GetComponent<TextMeshProUGUI>();
            var font = GetTmpFont();
            if (font != null) t.font = font;
            t.text = label; t.fontSize = 12; t.fontStyle = FontStyles.Normal; t.color = TextDim; t.alignment = TextAlignmentOptions.MidlineLeft; t.raycastTarget = false; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
            return go.GetComponent<RectTransform>();
        }

        private Button CreateSmallButton(RectTransform parent, string text, Action onClick)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(Outline));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = Mathf.Max(34, text.Length * 9 + 14);
            le.preferredHeight = 26;
            var img = go.GetComponent<Image>(); img.color = BgPanel2;
            var outline = go.GetComponent<Outline>();
            if (outline == null) outline = go.AddComponent<Outline>();
            outline.effectColor = BorderColor; outline.effectDistance = new Vector2(1, -1); outline.useGraphicAlpha = false;
            var btn = go.GetComponent<Button>(); btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = BgPanel2; colors.highlightedColor = BgHover; colors.selectedColor = BgSelect;
            colors.pressedColor = BgSelect; colors.fadeDuration = 0.05f; colors.colorMultiplier = 1f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());
            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            var rt = txtGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var txt = txtGO.GetComponent<TextMeshProUGUI>();
            var font = GetTmpFont();
            if (font != null) txt.font = font;
            txt.text = text; txt.fontSize = 12; txt.fontStyle = FontStyles.Normal; txt.color = TextMain; txt.alignment = TextAlignmentOptions.Center; txt.raycastTarget = false; txt.enableWordWrapping = false; txt.overflowMode = TextOverflowModes.Overflow;
            return btn;
        }

        private TMP_Text CreateValueLabel(RectTransform parent, string value)
        {
            var go = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = 44;
            le.preferredHeight = 26;
            var t = go.GetComponent<TextMeshProUGUI>();
            var font = GetTmpFont();
            if (font != null) t.font = font;
            t.text = value;
            t.fontSize = 12;
            t.fontStyle = FontStyles.Normal;
            t.color = TextMain;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        private static TMP_FontAsset GetTmpFont()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font == null)
                font = Resources.Load<TMP_FontAsset>("LiberationSans SDF");
            return font;
        }

        private void DestroyObj(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }
    }
}
