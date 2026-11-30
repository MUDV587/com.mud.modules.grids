using System.Collections.Generic;
using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class DashOutlineDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridHighlightRenderer highlightRenderer;
        private GridDemoUI ui;

        private bool animate = true;
        private bool clockwise = true;
        private float speed = 12f;
        private float dashLength = 6f;
        private float gapLength = 4f;
        private float dashOffset = 0f;
        private float outlineWidth = 2f;

        private void Awake()
        {
            EnsureSetup();
            ApplyTheme();
            ConfigureGrid();
            BuildRegions();
            ui = new GridDemoUI("06 Dash Outline", new Vector2(520f, 340f));
            RefreshUI();
        }

        private void Update()
        {
            HandleInput();
            RefreshUI();
        }

        private void EnsureSetup()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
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
            s.minorLineWidth = 1f;
            s.majorLineWidth = 1.8f;
            s.boundaryLineWidth = 2.2f;
            s.majorLineEvery = 5;
            gridRenderer.SetSettings(s);
        }

        private void ConfigureGrid()
        {
            GridSettings s = gridRenderer.Settings;
            s.boundsMode = GridBoundsMode.Finite;
            s.minCell = new Vector2Int(-9, -6);
            s.sizeInCells = new Vector2Int(18, 12);
            s.cellSizeX = 1f;
            s.cellSizeY = 1f;
            s.origin = Vector2.zero;
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.ShowBoundary = true;
        }

        private void BuildRegions()
        {
            // Region 1: solid outline
            highlightRenderer.SetStyledRectangle("Solid", new Vector2Int(-7, 1), new Vector2Int(-3, 4), new GridHighlightStyle
            {
                fillEnabled = true,
                fillColor = GridDemoTheme.SelectionFill,
                outlineEnabled = true,
                outlineColor = GridDemoTheme.SelectionOutline,
                outlineWidth = outlineWidth,
                outlineDashEnabled = false,
                opacity = 1f
            });

            // Region 2: dashed static
            highlightRenderer.SetStyledRectangle("DashedStatic", new Vector2Int(-1, 1), new Vector2Int(3, 4), new GridHighlightStyle
            {
                fillEnabled = true,
                fillColor = GridDemoTheme.HoverFill,
                outlineEnabled = true,
                outlineColor = GridDemoTheme.HoverOutline,
                outlineWidth = outlineWidth,
                outlineDashEnabled = true,
                outlineDashLength = dashLength,
                outlineDashGap = gapLength,
                outlineDashOffset = dashOffset,
                outlineDashAnimate = false,
                opacity = 1f
            });

            // Region 3: dashed animated (L shape to show concave corner)
            highlightRenderer.SetStyledRegion("DashedAnim", LShapeCells(new Vector2Int(5, 0)), new GridHighlightStyle
            {
                fillEnabled = true,
                fillColor = GridDemoTheme.AreaFill,
                outlineEnabled = true,
                outlineColor = GridDemoTheme.AreaOutline,
                outlineWidth = outlineWidth,
                outlineDashEnabled = true,
                outlineDashLength = dashLength,
                outlineDashGap = gapLength,
                outlineDashOffset = dashOffset,
                outlineDashAnimate = animate,
                outlineDashSpeed = speed,
                outlineDashClockwise = clockwise,
                opacity = 1f
            });

            // Region 4: outline-only dashed animated
            highlightRenderer.SetStyledRectangle("OutlineOnly", new Vector2Int(-5, -5), new Vector2Int(0, -2), new GridHighlightStyle
            {
                fillEnabled = false,
                fillColor = Color.clear,
                outlineEnabled = true,
                outlineColor = GridDemoTheme.StaticOutline,
                outlineWidth = outlineWidth,
                outlineDashEnabled = true,
                outlineDashLength = dashLength,
                outlineDashGap = gapLength,
                outlineDashOffset = dashOffset,
                outlineDashAnimate = animate,
                outlineDashSpeed = speed,
                outlineDashClockwise = !clockwise,
                opacity = 1f
            });
        }

        private static List<Vector2Int> LShapeCells(Vector2Int origin)
        {
            var cells = new List<Vector2Int>();
            for (int y = 0; y < 4; y++) cells.Add(new Vector2Int(origin.x, origin.y + y));
            for (int x = 1; x < 4; x++) cells.Add(new Vector2Int(origin.x + x, origin.y));
            return cells;
        }

        private void HandleInput()
        {
            bool changed = false;
            if (Input.GetKeyDown(KeyCode.Space)) { animate = !animate; changed = true; }
            if (Input.GetKeyDown(KeyCode.C)) { clockwise = !clockwise; changed = true; }
            if (Input.GetKeyDown(KeyCode.D)) { dashLength = dashLength >= 12f ? 3f : dashLength + 1f; changed = true; }
            if (Input.GetKeyDown(KeyCode.G)) { gapLength = gapLength >= 12f ? 2f : gapLength + 1f; changed = true; }
            if (Input.GetKeyDown(KeyCode.O)) { dashOffset += 2f; if (dashOffset > 20f) dashOffset = 0f; changed = true; }
            if (Input.GetKeyDown(KeyCode.W)) { outlineWidth = outlineWidth >= 5f ? 1f : outlineWidth + 1f; changed = true; }
            if (Input.GetKeyDown(KeyCode.S))
            {
                speed += 4f;
                if (speed > 32f) speed = 4f;
                changed = true;
            }

            if (changed) BuildRegions();
        }

        private void RefreshUI()
        {
            if (ui == null) return;
            ui.Begin();
            ui.Line($"Animate: {animate}  (Space)", GridDemoTheme.Accent, true);
            ui.Line($"Direction: {(clockwise ? "CW" : "CCW")}  (C)");
            ui.Line($"Dash Length: {dashLength:0.#} px  (D)");
            ui.Line($"Gap Length: {gapLength:0.#} px  (G)");
            ui.Line($"Dash Offset: {dashOffset:0.#} px  (O)");
            ui.Line($"Outline Width: {outlineWidth:0.#} px  (W)");
            ui.Line($"Speed: {speed:0.#} px/s  (S)");
            ui.Space(6f);
            ui.Line("Regions: solid / dashed-static / dashed-animated / outline-only", GridDemoTheme.TextMuted);
            ui.Line("Each region has independent style (layer instance).", GridDemoTheme.TextMuted);
            ui.Space(6f);
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}