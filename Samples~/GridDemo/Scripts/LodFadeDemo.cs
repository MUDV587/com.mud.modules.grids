using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class LodFadeDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;
        private GridDemoUI ui;

        private readonly float[] minCellPixelPresets = { 2f, 4f, 8f, 16f, 32f };
        private int minCellPresetIndex = 1;

        private void Awake()
        {
            EnsureSetup();
            ApplyTheme();
            ApplyGridState();
            ui = new GridDemoUI("04 LOD Fade", new Vector2(460f, 300f));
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
            cam.orthographicSize = 12f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GridDemoTheme.Background;
            if (cam.transform.position == Vector3.zero)
                cam.transform.position = new Vector3(0f, 0f, -10f);

            if (GetComponent<SimpleGridCameraController>() == null)
                gameObject.AddComponent<SimpleGridCameraController>();

            if (gridRenderer == null) gridRenderer = GetComponent<GridRenderer>();
            if (gridRenderer == null) gridRenderer = gameObject.AddComponent<GridRenderer>();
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

        private void ApplyGridState()
        {
            GridSettings s = gridRenderer.Settings;
            s.boundsMode = GridBoundsMode.Finite;
            s.minCell = new Vector2Int(-25, -15);
            s.sizeInCells = new Vector2Int(50, 30);
            s.cellSizeX = 1f;
            s.cellSizeY = 1f;
            s.origin = Vector2.zero;
            s.minimumCellPixelSize = minCellPixelPresets[minCellPresetIndex];
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.ShowBoundary = true;
        }

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.L))
            {
                minCellPresetIndex = (minCellPresetIndex + 1) % minCellPixelPresets.Length;
                GridSettings s = gridRenderer.Settings;
                s.minimumCellPixelSize = minCellPixelPresets[minCellPresetIndex];
                s.Validate();
                gridRenderer.SetSettings(s);
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                GridSettings s = gridRenderer.Settings;
                s.majorLineEvery = s.majorLineEvery >= 10 ? 2 : s.majorLineEvery + 1;
                s.Validate();
                gridRenderer.SetSettings(s);
            }

            if (Input.GetKeyDown(KeyCode.G))
            {
                gridRenderer.GridVisible = !gridRenderer.GridVisible;
            }
        }

        private void RefreshUI()
        {
            if (ui == null || gridRenderer == null) return;
            GridSettings s = gridRenderer.Settings;
            Camera cam = gridRenderer.TargetCamera != null ? gridRenderer.TargetCamera : Camera.main;
            float pixelsPerWorld = (cam != null && cam.orthographic) ? (Screen.height / (cam.orthographicSize * 2f)) : 0f;
            float cellPixels = pixelsPerWorld * s.cellSizeX;

            ui.Begin();
            ui.Line($"Cell Pixels (approx): {cellPixels:0.0}", GridDemoTheme.Accent, true);
            ui.Line($"Min Cell Pixel Size: {s.minimumCellPixelSize:0.#}  (L)");
            ui.Line($"Major Every: {s.majorLineEvery}  (M)");
            ui.Line($"Grid Visible: {gridRenderer.GridVisible}  (G)");
            ui.Space(6f);
            ui.Line("Zoom out: minor lines fade first, then major lines.", GridDemoTheme.TextMuted);
            ui.Line("Zoom in: lines fade back in smoothly.", GridDemoTheme.TextMuted);
            ui.Space(6f);
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Line("LOD uses GridSettings.minimumCellPixelSize in shader.", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}