using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class GridRenderingDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;

        private readonly Vector2[] cellSizePresets =
        {
            new Vector2(1f, 1f),
            new Vector2(1.5f, 1f),
            new Vector2(0.75f, 0.75f)
        };

        private int cellSizePresetIndex;
        private int boundsModeIndex = 1; // Finite
        private bool showBoundary = true;
        private GridDemoUI ui;

        private void Awake()
        {
            EnsureSetup();
            ApplyVisualTheme();
            ApplyGridState();
            ui = new GridDemoUI("01 Grid Rendering", new Vector2(420f, 250f));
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
            SetupCamera(cam);

            if (GetComponent<SimpleGridCameraController>() == null)
                gameObject.AddComponent<SimpleGridCameraController>();

            if (gridRenderer == null) gridRenderer = GetComponent<GridRenderer>();
            if (gridRenderer == null) gridRenderer = gameObject.AddComponent<GridRenderer>();
        }

        private void SetupCamera(Camera cam)
        {
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GridDemoTheme.Background;
            if (cam.transform.position == Vector3.zero)
                cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void ApplyVisualTheme()
        {
            GridSettings settings = gridRenderer.Settings;
            settings.minorLineColor = GridDemoTheme.MinorLine;
            settings.majorLineColor = GridDemoTheme.MajorLine;
            settings.boundaryColor = GridDemoTheme.Boundary;
            settings.minorLineWidth = 1.0f;
            settings.majorLineWidth = 1.8f;
            settings.boundaryLineWidth = 2.2f;
            gridRenderer.SetSettings(settings);
        }

        private void ApplyGridState()
        {
            GridSettings settings = gridRenderer.Settings;
            settings.boundsMode = IndexToBoundsMode(boundsModeIndex);
            settings.minCell = new Vector2Int(-8, -5);
            settings.sizeInCells = new Vector2Int(16, 10);
            settings.majorLineEvery = 5;
            settings.origin = Vector2.zero;
            settings.cellSizeX = cellSizePresets[cellSizePresetIndex].x;
            settings.cellSizeY = cellSizePresets[cellSizePresetIndex].y;
            settings.Validate();
            gridRenderer.SetSettings(settings);
            gridRenderer.ShowBoundary = showBoundary;
        }

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.G))
            {
                gridRenderer.GridVisible = !gridRenderer.GridVisible;
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                boundsModeIndex = (boundsModeIndex + 1) % 2;
                ApplyGridState();
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                cellSizePresetIndex = (cellSizePresetIndex + 1) % cellSizePresets.Length;
                ApplyGridState();
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                GridSettings settings = gridRenderer.Settings;
                settings.majorLineEvery = settings.majorLineEvery >= 10 ? 2 : settings.majorLineEvery + 1;
                settings.Validate();
                gridRenderer.SetSettings(settings);
            }

            if (Input.GetKeyDown(KeyCode.N))
            {
                showBoundary = !showBoundary;
                gridRenderer.ShowBoundary = showBoundary;
            }

            if (Input.GetKeyDown(KeyCode.O))
            {
                GridSettings settings = gridRenderer.Settings;
                settings.origin = settings.origin == Vector2.zero ? new Vector2(0.5f, 0.25f) : Vector2.zero;
                settings.Validate();
                gridRenderer.SetSettings(settings);
            }
        }

        private static GridBoundsMode IndexToBoundsMode(int index)
        {
            return index == 0 ? GridBoundsMode.Infinite : GridBoundsMode.Finite;
        }

        private void RefreshUI()
        {
            if (ui == null || gridRenderer == null) return;
            GridSettings s = gridRenderer.Settings;
            ui.Begin();
            ui.Line($"Grid Visible: {gridRenderer.GridVisible}  (G)");
            ui.Line($"Bounds Mode: {s.boundsMode}  (B)");
            ui.Line($"Cell Size: {s.cellSizeX:0.##} x {s.cellSizeY:0.##}  (C)");
            ui.Line($"Major Every: {s.majorLineEvery}  (M)");
            ui.Line($"Origin: {s.origin.x:0.##}, {s.origin.y:0.##}  (O)");
            ui.Line($"Boundary: {showBoundary}  (N)");
            ui.Space(6f);
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Line("This scene shows GridRenderer lines, bounds modes,", GridDemoTheme.TextMuted);
            ui.Line("major/minor/boundary styling, and grid visibility.", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}
