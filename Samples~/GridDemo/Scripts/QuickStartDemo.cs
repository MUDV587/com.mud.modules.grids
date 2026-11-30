using UnityEngine;
using MUD.Modules.Grids;

namespace MUD.Modules.Grids.Samples
{
    /// <summary>
    /// Minimal setup: GridRenderer + GridHighlightRenderer + one styled highlight layer.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class QuickStartDemo : MonoBehaviour
    {
        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridHighlightRenderer highlightRenderer;
        private GridDemoUI ui;

        private void Awake()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GridDemoTheme.Background;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            if (GetComponent<SimpleGridCameraController>() == null)
                gameObject.AddComponent<SimpleGridCameraController>();

            if (gridRenderer == null) gridRenderer = GetComponent<GridRenderer>();
            if (gridRenderer == null) gridRenderer = gameObject.AddComponent<GridRenderer>();

            if (highlightRenderer == null) highlightRenderer = GetComponent<GridHighlightRenderer>();
            if (highlightRenderer == null) highlightRenderer = gameObject.AddComponent<GridHighlightRenderer>();

            GridSettings s = gridRenderer.Settings;
            s.boundsMode = GridBoundsMode.Finite;
            s.minCell = new Vector2Int(-5, -4);
            s.sizeInCells = new Vector2Int(10, 8);
            s.cellSizeX = 1f;
            s.cellSizeY = 1f;
            s.origin = Vector2.zero;
            s.majorLineEvery = 5;
            s.minorLineColor = GridDemoTheme.MinorLine;
            s.majorLineColor = GridDemoTheme.MajorLine;
            s.boundaryColor = GridDemoTheme.Boundary;
            s.Validate();
            gridRenderer.SetSettings(s);
            gridRenderer.ShowBoundary = true;

            const string layerId = "Selection";
            highlightRenderer.CreateLayer(layerId, new GridHighlightStyle
            {
                fillEnabled = true,
                fillColor = GridDemoTheme.SelectionFill,
                outlineEnabled = true,
                outlineColor = GridDemoTheme.SelectionOutline,
                outlineWidth = 2f,
                outlineDashEnabled = true,
                outlineDashLength = 6f,
                outlineDashGap = 4f,
                outlineDashAnimate = true,
                outlineDashSpeed = 12f,
                outlineDashClockwise = true,
                opacity = 1f
            });
            highlightRenderer.SetCells(layerId, new[]
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1),
                new Vector2Int(0, 2)
            });

            ui = new GridDemoUI("00 Quick Start", new Vector2(420f, 190f));
        }

        private void Update()
        {
            if (ui == null) return;
            ui.Begin();
            ui.Line("Minimal MUD.Modules.Grids setup", GridDemoTheme.Accent, true);
            ui.Line("1) Add GridRenderer to an orthographic camera");
            ui.Line("2) Configure GridSettings");
            ui.Line("3) Add GridHighlightRenderer and create a layer");
            ui.Space(6f);
            ui.Line("Camera: MMB drag pan, Wheel zoom, R reset", GridDemoTheme.TextMuted);
            ui.Flush();
        }
    }
}