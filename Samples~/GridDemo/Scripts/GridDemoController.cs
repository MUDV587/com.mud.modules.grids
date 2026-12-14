using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUD.Modules.Grids.Samples
{
    /// <summary>
    /// Page-based grid demo controller. The UI is authored in the scene; this only binds
    /// listeners once and updates text, colors and visibility in place.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GridDemoController : MonoBehaviour
    {
        [System.Serializable]
        private sealed class DemoPage
        {
            public string title;
            [TextArea(3, 8)] public string description;
            public bool viewControls;
            public bool gridControls;
            public bool boundsControls;
            public bool lineControls;
        }

        [Header("Grid")]
        [SerializeField] private Grid grid;
        [SerializeField] private GridRenderer gridRenderer;
        [SerializeField] private GridBounds bounds;
        [SerializeField] private GridBoundsRenderer boundsRenderer;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private SimpleGridCameraController cameraController;

        [Header("Navigation")]
        [SerializeField] private Button[] navButtons;
        [SerializeField] private TMP_Text[] navLabels;

        [Header("Info")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descText;
        [SerializeField] private TMP_Text statsText;

        [Header("Control Groups")]
        [SerializeField] private GameObject viewControls;
        [SerializeField] private GameObject gridControls;
        [SerializeField] private GameObject boundsControls;
        [SerializeField] private GameObject lineControls;

        [Header("View Controls")]
        [SerializeField] private Button[] viewButtons;
        [SerializeField] private TMP_Text[] viewLabels;

        [Header("Grid Controls")]
        [SerializeField] private Slider sizeXSlider;
        [SerializeField] private TMP_Text sizeXValue;
        [SerializeField] private Slider sizeYSlider;
        [SerializeField] private TMP_Text sizeYValue;
        [SerializeField] private Button[] layoutButtons;
        [SerializeField] private TMP_Text[] layoutLabels;
        [SerializeField] private Button[] swizzleButtons;
        [SerializeField] private TMP_Text[] swizzleLabels;

        [Header("Bounds Controls")]
        [SerializeField] private Button boundsButton;
        [SerializeField] private TMP_Text boundsLabel;
        [SerializeField] private Button boundsOutlineButton;
        [SerializeField] private TMP_Text boundsOutlineLabel;
        [SerializeField] private Slider boundsWidthSlider;
        [SerializeField] private TMP_Text boundsWidthValue;
        [SerializeField] private Button[] boundsColorSwatches;

        [Header("Line Controls")]
        [SerializeField] private Button gridVisibleButton;
        [SerializeField] private TMP_Text gridVisibleLabel;
        [SerializeField] private Slider lineWidthSlider;
        [SerializeField] private TMP_Text lineWidthValue;
        [SerializeField] private Button[] lineColorSwatches;
        [SerializeField] private Button axisXButton;
        [SerializeField] private TMP_Text axisXLabel;
        [SerializeField] private Slider axisXWidthSlider;
        [SerializeField] private TMP_Text axisXWidthValue;
        [SerializeField] private Button[] axisXColorSwatches;
        [SerializeField] private Button axisYButton;
        [SerializeField] private TMP_Text axisYLabel;
        [SerializeField] private Slider axisYWidthSlider;
        [SerializeField] private TMP_Text axisYWidthValue;
        [SerializeField] private Button[] axisYColorSwatches;
        [SerializeField] private Slider fadeMinSlider;
        [SerializeField] private TMP_Text fadeMinValue;
        [SerializeField] private Slider fadeStartSlider;
        [SerializeField] private TMP_Text fadeStartValue;
        [SerializeField] private Slider fadeEndSlider;
        [SerializeField] private TMP_Text fadeEndValue;

        [Header("Pages")]
        [SerializeField] private DemoPage[] pages;

        private static readonly GridLayout.CellLayout[] Layouts =
        {
            GridLayout.CellLayout.Rectangle,
            GridLayout.CellLayout.Isometric,
            GridLayout.CellLayout.Hexagon
        };

        private static readonly GridLayout.CellSwizzle[] Swizzles =
        {
            GridLayout.CellSwizzle.XYZ,
            GridLayout.CellSwizzle.XZY,
            GridLayout.CellSwizzle.YXZ,
            GridLayout.CellSwizzle.YZX,
            GridLayout.CellSwizzle.ZXY,
            GridLayout.CellSwizzle.ZYX
        };

        private static readonly Color[] LinePalette =
        {
            new Color(0.45f, 0.47f, 0.50f, 0.5f),
            new Color(0.067f, 0.094f, 0.110f, 0.5f),
            new Color(0.275f, 0.655f, 0.345f, 0.55f),
            new Color(0.84f, 0.28f, 0.28f, 0.5f)
        };

        private static readonly Color[] AxisXPalette =
        {
            new Color(0.84f, 0.28f, 0.28f, 0.9f),
            new Color(0.9f, 0.55f, 0.2f, 0.9f),
            new Color(0.067f, 0.094f, 0.11f, 0.9f),
            new Color(0.275f, 0.655f, 0.345f, 0.9f)
        };

        private static readonly Color[] AxisYPalette =
        {
            new Color(0.165f, 0.494f, 0.231f, 0.9f),
            new Color(0.2f, 0.6f, 0.65f, 0.9f),
            new Color(0.067f, 0.094f, 0.11f, 0.9f),
            new Color(0.84f, 0.28f, 0.28f, 0.9f)
        };

        private static readonly Color[] BoundsPalette =
        {
            new Color(0.275f, 0.655f, 0.345f, 0.9f),
            new Color(0.067f, 0.094f, 0.11f, 0.9f),
            new Color(0.84f, 0.28f, 0.28f, 0.9f),
            new Color(0.2f, 0.45f, 0.85f, 0.9f)
        };

        private static readonly Color Accent = new Color(0.275f, 0.655f, 0.345f, 1f);
        private static readonly Color ControlNormal = new Color(0.945f, 0.953f, 0.961f, 1f);
        private static readonly Color ControlHover = new Color(0.925f, 0.933f, 0.941f, 1f);
        private static readonly Color ControlPressed = new Color(0.875f, 0.890f, 0.902f, 1f);
        private static readonly Color TextNormal = new Color(0.067f, 0.094f, 0.110f, 1f);
        private static readonly Color TextSelected = Color.white;

        private int currentPage;
        private int currentView = -1;
        private float lastAlignedCameraSize = -1f;

        private bool statsValid;
        private bool lastHasCell;
        private Vector2Int lastCell;
        private Vector3 lastWorld;
        private GridLayout.CellLayout lastLayout;
        private bool lastBoundsEnabled;
        private float lastCameraSize;

        private void OnEnable()
        {
            Bind(navButtons, SelectPage);
            Bind(viewButtons, SetView);
            Bind(layoutButtons, SetLayout);
            Bind(swizzleButtons, SetSwizzle);
            BindSwatches(boundsColorSwatches, BoundsPalette, c => boundsRenderer.Color = c);
            BindSwatches(lineColorSwatches, LinePalette, c => gridRenderer.LineColor = c);
            BindSwatches(axisXColorSwatches, AxisXPalette, c => gridRenderer.AxisXColor = c);
            BindSwatches(axisYColorSwatches, AxisYPalette, c => gridRenderer.AxisYColor = c);

            BindButton(boundsButton, ToggleBounds);
            BindButton(boundsOutlineButton, ToggleBoundsOutline);
            BindButton(gridVisibleButton, ToggleGridVisible);
            BindButton(axisXButton, ToggleAxisX);
            BindButton(axisYButton, ToggleAxisY);

            BindSlider(sizeXSlider, v => grid.cellSize = new Vector3(v, grid.cellSize.y, grid.cellSize.z));
            BindSlider(sizeYSlider, v => grid.cellSize = new Vector3(grid.cellSize.x, v, grid.cellSize.z));
            BindSlider(boundsWidthSlider, v => boundsRenderer.LineWidth = v);
            BindSlider(lineWidthSlider, v => gridRenderer.LineWidth = v);
            BindSlider(axisXWidthSlider, v => gridRenderer.AxisXWidth = v);
            BindSlider(axisYWidthSlider, v => gridRenderer.AxisYWidth = v);
            BindSlider(fadeMinSlider, v => gridRenderer.MinimumCellPixelSize = v);
            BindSlider(fadeStartSlider, v => gridRenderer.FadeStartMultiplier = v);
            BindSlider(fadeEndSlider, v => gridRenderer.FadeEndMultiplier = v);

            SelectPage(0);
        }

        private static void Bind(Button[] buttons, System.Action<int> action)
        {
            if (buttons == null)
                return;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null)
                    continue;
                int index = i;
                buttons[i].onClick.RemoveAllListeners();
                buttons[i].onClick.AddListener(() => action(index));
            }
        }

        private static void BindSwatches(Button[] swatches, Color[] palette, System.Action<Color> apply)
        {
            if (swatches == null)
                return;
            for (int i = 0; i < swatches.Length && i < palette.Length; i++)
            {
                if (swatches[i] == null)
                    continue;
                Color color = palette[i];
                swatches[i].onClick.RemoveAllListeners();
                swatches[i].onClick.AddListener(() => apply(color));
            }
        }

        private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private void BindSlider(Slider slider, System.Action<float> apply)
        {
            if (slider == null)
                return;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(v => { apply(v); RefreshControls(); });
        }

        private void Update()
        {
            GridSpace space = GridSpace.From(grid, cellZ: 0);
            MaintainCameraDistance(space);
            RefreshStats(space);
        }

        // Orthographic projection does not depend on distance, so keep the camera far enough
        // that the plane stays in front of the near clip plane at grazing angles while zooming.
        private void MaintainCameraDistance(GridSpace space)
        {
            if (targetCamera == null || !space.IsValid)
                return;
            if (Mathf.Approximately(targetCamera.orthographicSize, lastAlignedCameraSize))
                return;

            lastAlignedCameraSize = targetCamera.orthographicSize;
            Vector3 forward = targetCamera.transform.forward;
            Vector3 center = space.ProjectPoint(targetCamera.transform.position);
            targetCamera.transform.position = center - forward * GetCameraDistance(space, forward, targetCamera.transform.up);
        }

        private void SelectPage(int index)
        {
            if (pages == null || pages.Length == 0)
                return;

            currentPage = Mathf.Clamp(index, 0, pages.Length - 1);
            DemoPage page = pages[currentPage];

            titleText.text = page.title;
            descText.text = page.description;

            viewControls.SetActive(page.viewControls);
            gridControls.SetActive(page.gridControls);
            boundsControls.SetActive(page.boundsControls);
            lineControls.SetActive(page.lineControls);

            RefreshNav();
            RefreshControls();
        }

        private void SetLayout(int index)
        {
            grid.cellLayout = Layouts[Mathf.Clamp(index, 0, Layouts.Length - 1)];
            RefreshControls();
        }

        private void SetSwizzle(int index)
        {
            grid.cellSwizzle = Swizzles[Mathf.Clamp(index, 0, Swizzles.Length - 1)];
            currentView = -1;
            AlignCameraToGrid();
            RefreshControls();
        }

        private void SetView(int index)
        {
            currentView = Mathf.Clamp(index, 0, 3);
            ApplyView(currentView);
            RefreshControls();
        }

        // Front/Top/Side/Iso relative to the Grid's own local axes.
        private void ApplyView(int index)
        {
            if (targetCamera == null)
                return;

            GridSpace space = GridSpace.From(grid, cellZ: 0);
            if (!space.IsValid)
                return;

            Transform frame = grid.transform;
            Vector3 forward;
            Vector3 up;
            switch (index)
            {
                case 0: // Front
                    forward = frame.forward;
                    up = frame.up;
                    break;
                case 1: // Top
                    forward = -frame.up;
                    up = frame.forward;
                    break;
                case 2: // Side
                    forward = -frame.right;
                    up = frame.up;
                    break;
                default: // Iso
                    forward = -(frame.right + frame.up + frame.forward).normalized;
                    up = frame.up;
                    break;
            }

            Vector3 position = space.Origin - forward * GetCameraDistance(space, forward, up);
            targetCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
            if (cameraController != null)
                cameraController.SetHome(position, targetCamera.orthographicSize);
        }

        // Point the camera at the grid plane the way a developer expects, based on the
        // resulting plane rather than the swizzle name: horizontal planes are viewed from
        // above (+Z up), vertical planes from their conventional front side with +Y up.
        private void AlignCameraToGrid()
        {
            if (targetCamera == null)
                return;

            GridSpace space = GridSpace.From(grid, cellZ: 0);
            if (!space.IsValid)
                return;

            Vector3 normal = space.Normal;
            Vector3 forward;
            Vector3 up;
            if (Mathf.Abs(normal.y) > 0.99f)
            {
                // Top view: always from above, +Z up on screen.
                forward = Vector3.down;
                up = Vector3.forward;
            }
            else
            {
                forward = normal;
                if (Mathf.Abs(forward.z) > 0.5f)
                {
                    if (forward.z < 0f)
                        forward = -forward; // XY plane: view from -Z
                }
                else if (Mathf.Abs(forward.x) > 0.5f)
                {
                    if (forward.x > 0f)
                        forward = -forward; // YZ plane: view from +X
                }
                else if (forward.z < 0f)
                {
                    forward = -forward;
                }

                up = Vector3.up - forward * Vector3.Dot(Vector3.up, forward);
                up = up.sqrMagnitude > 0.0001f ? up.normalized : Vector3.forward;
            }

            Vector3 position = space.Origin - forward * GetCameraDistance(space, forward, up);
            targetCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
            if (cameraController != null)
                cameraController.SetHome(position, targetCamera.orthographicSize);
        }

        // Orthographic projection does not depend on distance. Pick a distance large enough that
        // the whole near-plane rectangle stays in front of the grid plane, even at grazing angles.
        private float GetCameraDistance(GridSpace space, Vector3 forward, Vector3 up)
        {
            if (targetCamera == null || !space.IsValid)
                return 10f;

            float facing = Mathf.Abs(Vector3.Dot(forward, space.Normal));
            if (facing <= 0.0001f)
                return 10f;

            Vector3 right = Vector3.Cross(up, forward);
            float halfHeight = targetCamera.orthographicSize;
            float halfWidth = halfHeight * Mathf.Max(0.01f, targetCamera.aspect);
            float lateral = Mathf.Abs(Vector3.Dot(right, space.Normal)) * halfWidth
                + Mathf.Abs(Vector3.Dot(up, space.Normal)) * halfHeight;
            return Mathf.Max(10f, targetCamera.nearClipPlane + (lateral + 5f) / facing);
        }

        private void ToggleBounds()
        {
            bounds.enabled = !bounds.enabled;
            RefreshControls();
        }

        private void ToggleBoundsOutline()
        {
            boundsRenderer.enabled = !boundsRenderer.enabled;
            RefreshControls();
        }

        private void ToggleGridVisible()
        {
            gridRenderer.GridVisible = !gridRenderer.GridVisible;
            RefreshControls();
        }

        private void ToggleAxisX()
        {
            gridRenderer.ShowAxisX = !gridRenderer.ShowAxisX;
            RefreshControls();
        }

        private void ToggleAxisY()
        {
            gridRenderer.ShowAxisY = !gridRenderer.ShowAxisY;
            RefreshControls();
        }

        private void RefreshNav()
        {
            if (navButtons == null)
                return;
            for (int i = 0; i < navButtons.Length; i++)
            {
                if (navButtons[i] == null)
                    continue;
                bool selected = i == currentPage;
                ApplyButtonColors(navButtons[i], selected);
                if (navLabels != null && i < navLabels.Length && navLabels[i] != null)
                    navLabels[i].color = selected ? TextSelected : TextNormal;
            }
        }

        private void RefreshControls()
        {
            RefreshButtonSet(viewButtons, viewLabels, currentView);
            RefreshButtonSet(layoutButtons, layoutLabels, System.Array.IndexOf(Layouts, grid.cellLayout));
            RefreshButtonSet(swizzleButtons, swizzleLabels, System.Array.IndexOf(Swizzles, grid.cellSwizzle));

            SetButtonState(boundsButton, boundsLabel, "Bounds", bounds.enabled);
            SetButtonState(boundsOutlineButton, boundsOutlineLabel, "Outline", boundsRenderer.enabled);
            SetButtonState(gridVisibleButton, gridVisibleLabel, "Grid", gridRenderer.GridVisible);
            SetButtonState(axisXButton, axisXLabel, "Axis X", gridRenderer.ShowAxisX);
            SetButtonState(axisYButton, axisYLabel, "Axis Y", gridRenderer.ShowAxisY);

            bool boundsOn = bounds.enabled;
            if (boundsOutlineButton != null) boundsOutlineButton.gameObject.SetActive(boundsOn);
            if (boundsWidthSlider != null)
            {
                boundsWidthSlider.transform.parent.gameObject.SetActive(boundsOn);
                SetSlider(boundsWidthSlider, boundsWidthValue, boundsRenderer.LineWidth);
            }
            if (boundsColorSwatches != null && boundsColorSwatches.Length > 0 && boundsColorSwatches[0] != null)
                boundsColorSwatches[0].transform.parent.gameObject.SetActive(boundsOn);

            SetSlider(sizeXSlider, sizeXValue, grid.cellSize.x);
            SetSlider(sizeYSlider, sizeYValue, grid.cellSize.y);
            SetSlider(lineWidthSlider, lineWidthValue, gridRenderer.LineWidth);
            SetSlider(axisXWidthSlider, axisXWidthValue, gridRenderer.AxisXWidth);
            SetSlider(axisYWidthSlider, axisYWidthValue, gridRenderer.AxisYWidth);
            SetSlider(fadeMinSlider, fadeMinValue, gridRenderer.MinimumCellPixelSize);
            SetSlider(fadeStartSlider, fadeStartValue, gridRenderer.FadeStartMultiplier);
            SetSlider(fadeEndSlider, fadeEndValue, gridRenderer.FadeEndMultiplier);
        }

        private static void RefreshButtonSet(Button[] buttons, TMP_Text[] labels, int selectedIndex)
        {
            if (buttons == null)
                return;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null)
                    continue;
                bool selected = i == selectedIndex;
                ApplyButtonColors(buttons[i], selected);
                if (labels != null && i < labels.Length && labels[i] != null)
                    labels[i].color = selected ? TextSelected : TextNormal;
            }
        }

        private static void SetButtonState(Button button, TMP_Text label, string name, bool state)
        {
            if (label != null)
                label.text = $"{name}: {(state ? "On" : "Off")}";
            ApplyButtonColors(button, state);
        }

        private static void SetSlider(Slider slider, TMP_Text value, float current)
        {
            if (slider == null)
                return;
            slider.SetValueWithoutNotify(current);
            if (value != null)
                value.text = current.ToString("F2");
        }

        private static void ApplyButtonColors(Button button, bool selected)
        {
            if (button == null)
                return;
            ColorBlock colors = button.colors;
            colors.normalColor = selected ? Accent : ControlNormal;
            colors.highlightedColor = selected ? Accent : ControlHover;
            colors.pressedColor = ControlPressed;
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = ControlPressed;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
        }

        private void RefreshStats(GridSpace space)
        {
            if (statsText == null)
                return;

            Vector3 mouse = Input.mousePosition;
            bool mouseValid = float.IsFinite(mouse.x) && float.IsFinite(mouse.y);
            Vector3 world = default;
            bool hasCell = mouseValid
                && space.TryIntersectRay(targetCamera.ScreenPointToRay(mouse), out world);
            Vector3Int cell = hasCell ? grid.WorldToCell(world) : default;
            GridLayout.CellLayout layout = grid.cellLayout;
            bool boundsEnabled = bounds.enabled;
            float cameraSize = targetCamera.orthographicSize;

            // Rebuild the text only when something it shows changed (avoids per-frame strings).
            if (statsValid
                && hasCell == lastHasCell
                && cell.x == lastCell.x && cell.y == lastCell.y
                && layout == lastLayout
                && boundsEnabled == lastBoundsEnabled
                && Mathf.Approximately(cameraSize, lastCameraSize)
                && world == lastWorld)
                return;

            statsValid = true;
            lastHasCell = hasCell;
            lastCell = new Vector2Int(cell.x, cell.y);
            lastWorld = world;
            lastLayout = layout;
            lastBoundsEnabled = boundsEnabled;
            lastCameraSize = cameraSize;

            statsText.text =
                $"Layout: {layout}  Swizzle: {grid.cellSwizzle}\n" +
                $"Cell size: {grid.cellSize.x:F2} x {grid.cellSize.y:F2}\n" +
                $"Bounds: {(boundsEnabled ? $"{bounds.MinCell} size {bounds.SizeInCells}" : "infinite")}\n" +
                $"Camera: {cameraSize:F1}\n" +
                $"Cell: {(hasCell ? $"{cell.x}, {cell.y}" : "-")}\n" +
                $"World: {(hasCell ? $"{world.x:F2}, {world.y:F2}" : "-")}";
        }
    }
}
