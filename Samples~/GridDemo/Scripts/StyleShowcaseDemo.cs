using System.Collections.Generic;
using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class StyleShowcaseDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridHighlightRenderer highlightRenderer;
        private GridDemoUI ui;

        private const string DemoLayer = "StyleDemo";
        private readonly float[] outlineWidthPresets = { 0f, 1f, 2f, 4f };
        private readonly float[] opacityPresets = { 0.25f, 0.5f, 0.75f, 1f };
        private readonly Color[] fillColorPresets = { GridDemoTheme.SelectionFill, GridDemoTheme.HoverFill, GridDemoTheme.AreaFill, new Color(0.95f, 0.85f, 0.45f, 0.22f) };
        private readonly Color[] outlineColorPresets = { GridDemoTheme.SelectionOutline, GridDemoTheme.HoverOutline, GridDemoTheme.AreaOutline, new Color(0.95f, 0.85f, 0.45f, 1f) };
        private int outlineWidthIndex = 2;
        private int opacityIndex = 3;
        private int fillColorIndex = 0;
        private int outlineColorIndex = 0;
        private bool fillEnabled = true;
        private bool outlineEnabled = true;

        private void Awake()
        {
            EnsureSetup();
            ApplyTheme();
            ConfigureGrid();
            EnsureLayer();
            ui = new GridDemoUI("05 Style Showcase", new Vector2(480f, 320f));
            RefreshUI();
        }

        private void Update()
        {
            HandleInput();
            RefreshUI();
        }

        private void EnsureSetup()
        {
            Camera cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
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

        private void ApplyTheme()
        {
            GridSettings s = gridRenderer.Settings;
            s.minorLineColor = GridDemoTheme.MinorLine;
            s.majorLineColor = GridDemoTheme.MajorLine;
            s.boundaryColor = GridDemoTheme.Boundary;
            s.minorLineWidth = 1.0f;
            s.majorLineWidth = 1.8f;
            s.boundaryLineWidth = 2.2f;
            s.majorLineEvery = 5;
            gridRenderer.SetSettings(s);
        }

        private void ConfigureGrid()
        {
            GridSettings s = gridRenderer.Settings;
            s.boundsMode = GridBoundsMode.Finite;
            s.minCell = new Vector2Int(-8, -5);
            s.sizeInCells = new Vector2Int(16, 10);
            s.cellSizeX = 1f;
            s.cellSizeY = 1f;
            s.origin = Vector2.zero;
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.ShowBoundary = true;
        }

        private void EnsureLayer()
        {
            if (highlightRenderer.HasLayer(DemoLayer))
                highlightRenderer.RemoveLayer(DemoLayer);

            highlightRenderer.CreateLayer(DemoLayer, BuildStyle());
            highlightRenderer.SetCells(DemoLayer, BuildCells());
        }

        private List<Vector2Int> BuildCells()
        {
            var cells = new List<Vector2Int>();
            // A block to show merged outline/fill
            for (int y = 0; y <= 2; y++)
                for (int x = -4; x <= -2; x++)
                    cells.Add(new Vector2Int(x, y));
            // An L shape to show inner corners
            cells.Add(new Vector2Int(1, 2));
            cells.Add(new Vector2Int(1, 1));
            cells.Add(new Vector2Int(1, 0));
            cells.Add(new Vector2Int(2, 0));
            cells.Add(new Vector2Int(3, 0));
            // Single cell
            cells.Add(new Vector2Int(5, -3));
            return cells;
        }

        private GridHighlightStyle BuildStyle()
        {
            return new GridHighlightStyle
            {
                fillEnabled = fillEnabled,
                fillColor = fillColorPresets[fillColorIndex],
                outlineEnabled = outlineEnabled,
                outlineColor = outlineColorPresets[outlineColorIndex],
                outlineWidth = outlineWidthPresets[outlineWidthIndex],
                opacity = opacityPresets[opacityIndex]
            };
        }

        private void HandleInput()
        {
            bool changed = false;
            if (Input.GetKeyDown(KeyCode.F)) { fillEnabled = !fillEnabled; changed = true; }
            if (Input.GetKeyDown(KeyCode.O)) { outlineEnabled = !outlineEnabled; changed = true; }
            if (Input.GetKeyDown(KeyCode.W)) { outlineWidthIndex = (outlineWidthIndex + 1) % outlineWidthPresets.Length; changed = true; }
            if (Input.GetKeyDown(KeyCode.A)) { opacityIndex = (opacityIndex + 1) % opacityPresets.Length; changed = true; }
            if (Input.GetKeyDown(KeyCode.K)) { fillColorIndex = (fillColorIndex + 1) % fillColorPresets.Length; changed = true; }
            if (Input.GetKeyDown(KeyCode.J)) { outlineColorIndex = (outlineColorIndex + 1) % outlineColorPresets.Length; changed = true; }

            if (changed)
            {
                highlightRenderer.SetLayerStyle(DemoLayer, BuildStyle());
            }
        }

        private void RefreshUI()
        {
            if (ui == null) return;
            bool hasStyle = highlightRenderer.TryGetLayerStyle(DemoLayer, out GridHighlightStyle style);
            ui.Begin();
            ui.Line($"Fill Enabled: {fillEnabled}  (F)", GridDemoTheme.Accent, true);
            ui.Line($"Outline Enabled: {outlineEnabled}  (O)");
            ui.Line($"Outline Width: {outlineWidthPresets[outlineWidthIndex]:0.#} px  (W)");
            ui.Line($"Opacity: {opacityPresets[opacityIndex]:0.##}  (A)");
            ui.Line($"Fill Color Preset: {fillColorIndex + 1}/{fillColorPresets.Length}  (K)");
            ui.Line($"Outline Color Preset: {outlineColorIndex + 1}/{outlineColorPresets.Length}  (J)");
            ui.Space(6f);
            ui.Line("Shows fill/outline independent toggles (style extension A).", GridDemoTheme.TextMuted);
            ui.Line("Block + L-shape + single cell demonstrate merged outlines.", GridDemoTheme.TextMuted);
            if (hasStyle)
                ui.Line($"TryGetLayerStyle: outline={style.outlineWidth:0.#}px, fill={style.fillEnabled}, outlineOn={style.outlineEnabled}", GridDemoTheme.TextMuted);
            ui.Space(6f);
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}