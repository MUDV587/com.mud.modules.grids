using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class BoundsAndCoordinatesDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridHighlightRenderer highlightRenderer;

        private const string HoverLayer = "Hover";
        private const string CenterLayer = "Center";

        private Vector2Int hoverCell;
        private bool hasHoverCell;
        private bool showCenterCell = true;
        private GridDemoUI ui;

        private void Awake()
        {
            EnsureSetup();
            ApplyTheme();
            ConfigureGrid();
            EnsureLayers();
            ui = new GridDemoUI("02 Bounds & Coordinates", new Vector2(470f, 330f));
            RefreshUI();
        }

        private void Update()
        {
            HandleInput();
            UpdateHover();
            RefreshUI();
        }

        private void EnsureSetup()
        {
            Camera cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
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
            GridSettings settings = gridRenderer.Settings;
            settings.minorLineColor = GridDemoTheme.MinorLine;
            settings.majorLineColor = GridDemoTheme.MajorLine;
            settings.boundaryColor = GridDemoTheme.Boundary;
            settings.minorLineWidth = 1.0f;
            settings.majorLineWidth = 1.8f;
            settings.boundaryLineWidth = 2.2f;
            settings.majorLineEvery = 5;
            gridRenderer.SetSettings(settings);
        }

        private void ConfigureGrid()
        {
            GridSettings settings = gridRenderer.Settings;
            settings.boundsMode = GridBoundsMode.Finite;
            settings.minCell = new Vector2Int(-6, -4);
            settings.sizeInCells = new Vector2Int(12, 8);
            settings.cellSizeX = 1f;
            settings.cellSizeY = 1f;
            settings.origin = Vector2.zero;
            settings.Validate();
            gridRenderer.SetSettings(settings);
            gridRenderer.ShowBoundary = true;
        }

        private void EnsureLayers()
        {
            if (!highlightRenderer.HasLayer(HoverLayer))
            {
                highlightRenderer.CreateLayer(HoverLayer, new GridHighlightStyle
                {
                    fillColor = GridDemoTheme.HoverFill,
                    outlineColor = GridDemoTheme.HoverOutline,
                    outlineWidth = 2f,
                    opacity = 1f
                });
            }

            if (!highlightRenderer.HasLayer(CenterLayer))
            {
                highlightRenderer.CreateLayer(CenterLayer, new GridHighlightStyle
                {
                    fillColor = GridDemoTheme.StaticFill,
                    outlineColor = GridDemoTheme.StaticOutline,
                    outlineWidth = 2f,
                    opacity = 1f
                });
            }

            UpdateCenterMarker();
        }

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.B))
            {
                GridSettings settings = gridRenderer.Settings;
                settings.boundsMode = settings.boundsMode == GridBoundsMode.Finite
                    ? GridBoundsMode.Infinite
                    : GridBoundsMode.Finite;
                settings.Validate();
                gridRenderer.SetSettings(settings);
                gridRenderer.ShowBoundary = settings.boundsMode != GridBoundsMode.Infinite;
                UpdateCenterMarker();
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                showCenterCell = !showCenterCell;
                UpdateCenterMarker();
            }
        }

        private void UpdateHover()
        {
            hasHoverCell = gridRenderer.Coordinates.TryScreenToCell(
                gridRenderer.TargetCamera,
                Input.mousePosition,
                0f,
                out hoverCell);

            if (hasHoverCell)
                highlightRenderer.SetSingleCell(HoverLayer, hoverCell);
            else
                highlightRenderer.ClearLayer(HoverLayer);
        }

        private void UpdateCenterMarker()
        {
            if (!showCenterCell)
            {
                highlightRenderer.ClearLayer(CenterLayer);
                return;
            }

            GridSettings s = gridRenderer.Settings;
            Vector2Int center = s.minCell + new Vector2Int(s.sizeInCells.x / 2, s.sizeInCells.y / 2);
            if (gridRenderer.Coordinates.IsInsideBounds(center))
                highlightRenderer.SetSingleCell(CenterLayer, center);
            else
                highlightRenderer.ClearLayer(CenterLayer);
        }

        private void RefreshUI()
        {
            if (ui == null || gridRenderer == null) return;
            GridSettings s = gridRenderer.Settings;
            ui.Begin();
            ui.Line($"Bounds Mode: {s.boundsMode}  (B)");
            ui.Line($"Boundary Visible: {gridRenderer.ShowBoundary}");
            ui.Line($"Min Cell: {s.minCell.x}, {s.minCell.y}");
            ui.Line($"Size In Cells: {s.sizeInCells.x} x {s.sizeInCells.y}");
            ui.Line($"World Min: {s.WorldMin.x:0.##}, {s.WorldMin.y:0.##}");
            ui.Line($"World Max: {s.WorldMax.x:0.##}, {s.WorldMax.y:0.##}");
            ui.Space(6f);

            if (hasHoverCell)
            {
                Vector3 worldCenter = gridRenderer.Coordinates.CellToWorldCenter(hoverCell);
                Bounds cellBounds = gridRenderer.Coordinates.CellToWorldBounds(hoverCell);
                ui.Line($"Hover Cell: {hoverCell.x}, {hoverCell.y}", GridDemoTheme.Accent, true);
                ui.Line($"Inside Bounds: {gridRenderer.Coordinates.IsInsideBounds(hoverCell)}");
                ui.Line($"World Center: {worldCenter.x:0.##}, {worldCenter.y:0.##}");
                ui.Line($"Cell Bounds Size: {cellBounds.size.x:0.##}, {cellBounds.size.y:0.##}");
            }
            else
            {
                ui.Line("Hover Cell: outside bounds / no hit", GridDemoTheme.TextMuted);
            }

            ui.Space(6f);
            ui.Line($"Center Marker: {showCenterCell}  (C)");
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}
