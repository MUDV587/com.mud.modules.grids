using System.Collections.Generic;
using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class HighlightDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridHighlightRenderer highlightRenderer;

        private const string HoverLayer = "Hover";
        private const string SelectionLayer = "Selection";
        private const string StaticLayer = "Static";

        private readonly HashSet<Vector2Int> selectedCells = new HashSet<Vector2Int>();

        private bool hasHover;
        private Vector2Int hoverCell;

        private bool draggingArea;
        private Vector2Int dragStartCell;
        private Vector2Int dragCurrentCell;
        private bool hasLastRange;
        private Vector2Int lastRangeMin;
        private Vector2Int lastRangeMax;

        private bool showStaticLayer = true;
        private bool hoverVisible = true;
        private bool selectionVisible = true;
        private GridDemoUI ui;
        private readonly List<string> layerIds = new List<string>();

        private void Awake()
        {
            EnsureSetup();
            ApplyTheme();
            ConfigureGrid();
            EnsureLayers();
            BuildStaticLayer();
            ui = new GridDemoUI("03 Highlights", new Vector2(520f, 380f));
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
            cam.orthographicSize = 8.5f;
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

        private void SetBoundsMode(GridBoundsMode mode)
        {
            GridSettings s = gridRenderer.Settings;
            s.boundsMode = mode;
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.ShowBoundary = mode != GridBoundsMode.Infinite;
        }

        private void EnsureLayers()
        {
            CreateOrReplace(HoverLayer, GridDemoTheme.HoverFill, GridDemoTheme.HoverOutline, 2f);
            CreateOrReplace(SelectionLayer, GridDemoTheme.SelectionFill, GridDemoTheme.SelectionOutline, 2f);
            CreateOrReplace(StaticLayer, GridDemoTheme.StaticFill, GridDemoTheme.StaticOutline, 2f);
        }

        private void CreateOrReplace(string id, Color fill, Color outline, float width)
        {
            if (highlightRenderer.HasLayer(id))
                highlightRenderer.RemoveLayer(id);

            highlightRenderer.CreateLayer(id, new GridHighlightStyle
            {
                fillColor = fill,
                outlineColor = outline,
                outlineWidth = width,
                opacity = 1f
            });
        }

        private void BuildStaticLayer()
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int x = -7; x <= -4; x++)
            {
                for (int y = 2; y <= 3; y++)
                    cells.Add(new Vector2Int(x, y));
            }
            for (int x = 4; x <= 6; x++)
                cells.Add(new Vector2Int(x, -3));

            highlightRenderer.SetCells(StaticLayer, cells);
            highlightRenderer.SetLayerVisible(StaticLayer, showStaticLayer);
        }

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.B))
            {
                GridSettings s = gridRenderer.Settings;
                SetBoundsMode(s.boundsMode == GridBoundsMode.Finite ? GridBoundsMode.Infinite : GridBoundsMode.Finite);
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                selectedCells.Clear();
                highlightRenderer.ClearLayer(SelectionLayer);
                hasLastRange = false;
            }

            if (Input.GetKeyDown(KeyCode.X))
            {
                hasLastRange = false;
                draggingArea = false;
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                showStaticLayer = !showStaticLayer;
                highlightRenderer.SetLayerVisible(StaticLayer, showStaticLayer);
            }

            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                hoverVisible = !hoverVisible;
                highlightRenderer.SetLayerVisible(HoverLayer, hoverVisible);
                if (!hoverVisible) highlightRenderer.ClearLayer(HoverLayer);
            }

            if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                selectionVisible = !selectionVisible;
                highlightRenderer.SetLayerVisible(SelectionLayer, selectionVisible);
            }

            HandleSelectionInput();
        }

        private void HandleSelectionInput()
        {
            if (Input.GetMouseButtonDown(0) && hasHover)
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                {
                    draggingArea = true;
                    dragStartCell = hoverCell;
                    dragCurrentCell = hoverCell;
                }
                else
                {
                    ToggleSelection(hoverCell);
                }
            }

            if (draggingArea && hasHover)
            {
                dragCurrentCell = hoverCell;
            }

            if (Input.GetMouseButtonUp(0) && draggingArea)
            {
                draggingArea = false;
                ApplyRectangleSelection(dragStartCell, dragCurrentCell);
                SetLastRange(dragStartCell, dragCurrentCell);
            }
        }

        private void ToggleSelection(Vector2Int cell)
        {
            if (!selectedCells.Add(cell))
                selectedCells.Remove(cell);
            highlightRenderer.SetCells(SelectionLayer, selectedCells);
        }

        private void ApplyRectangleSelection(Vector2Int a, Vector2Int b)
        {
            GetRange(a, b, out Vector2Int min, out Vector2Int max);
            for (int y = min.y; y <= max.y; y++)
            {
                for (int x = min.x; x <= max.x; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (gridRenderer.Coordinates.IsInsideBounds(cell))
                        selectedCells.Add(cell);
                }
            }

            highlightRenderer.SetCells(SelectionLayer, selectedCells);
        }

        private void SetLastRange(Vector2Int a, Vector2Int b)
        {
            GetRange(a, b, out lastRangeMin, out lastRangeMax);
            hasLastRange = true;
        }

        private static void GetRange(Vector2Int a, Vector2Int b, out Vector2Int min, out Vector2Int max)
        {
            min = new Vector2Int(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
            max = new Vector2Int(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private void UpdateHover()
        {
            hasHover = gridRenderer.Coordinates.TryScreenToCell(
                gridRenderer.TargetCamera,
                Input.mousePosition,
                0f,
                out hoverCell);

            if (!hoverVisible)
                return;

            if (hasHover)
                highlightRenderer.SetSingleCell(HoverLayer, hoverCell);
            else
                highlightRenderer.ClearLayer(HoverLayer);
        }



        private void RefreshUI()
        {
            if (ui == null) return;
            ui.Begin();
            ui.Line($"Hover Cell: {(hasHover ? $"{hoverCell.x}, {hoverCell.y}" : "none")}", GridDemoTheme.Accent, true);
            ui.Line($"Selected Cells: {selectedCells.Count}");
            ui.Line($"Bounds Mode: {gridRenderer.Settings.boundsMode}  (B)");
            ui.Line($"Area Dragging: {draggingArea}");

            if (draggingArea)
            {
                GetRange(dragStartCell, dragCurrentCell, out Vector2Int min, out Vector2Int max);
                int sizeX = max.x - min.x + 1;
                int sizeY = max.y - min.y + 1;
                ui.Space(4f);
                ui.Line($"Drag Range: ({min.x}, {min.y}) - ({max.x}, {max.y})", GridDemoTheme.SelectionOutline, true);
                ui.Line($"Size: {sizeX} x {sizeY}  Cells: {sizeX * sizeY}", GridDemoTheme.TextMuted);
            }
            else if (hasLastRange)
            {
                int sizeX = lastRangeMax.x - lastRangeMin.x + 1;
                int sizeY = lastRangeMax.y - lastRangeMin.y + 1;
                ui.Space(4f);
                ui.Line($"Last Range: ({lastRangeMin.x}, {lastRangeMin.y}) - ({lastRangeMax.x}, {lastRangeMax.y})", GridDemoTheme.AreaOutline, true);
                ui.Line($"Size: {sizeX} x {sizeY}  Cells: {sizeX * sizeY}", GridDemoTheme.TextMuted);
            }

            ui.Space(6f);
            ui.Line("Left Click: toggle cell selection");
            ui.Line("Shift + Left Drag: rectangle range selection");
            ui.Line("C: clear selection   X: clear range info");
            ui.Line("T: toggle static layer");
            ui.Line($"1/2: toggle Hover/Selection visibility ({hoverVisible}/{selectionVisible})");
            ui.Space(6f);
            highlightRenderer.GetLayerIds(layerIds);
            ui.Line($"Layer API: ids={layerIds.Count}, Hover={highlightRenderer.GetLayerCellCount(HoverLayer)}, Selection={highlightRenderer.GetLayerCellCount(SelectionLayer)}", GridDemoTheme.TextMuted);
            ui.Line($"HasAnyCell(Selection)={highlightRenderer.HasAnyCell(SelectionLayer)}, ContainsHover={hasHover && highlightRenderer.ContainsCell(HoverLayer, hoverCell)}", GridDemoTheme.TextMuted);
            if (gridRenderer.Settings.boundsMode == GridBoundsMode.Infinite)
                ui.Line("Infinite mode: highlight uses visible-window mask; cells outside window stay selected but are not drawn.", GridDemoTheme.Accent);
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}
