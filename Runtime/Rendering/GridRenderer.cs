
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Main grid rendering component.
    ///
    /// Responsibilities:
    /// - Render grid lines through URP shader.
    /// - Provide shared coordinate system.
    /// - Supply grid settings to other rendering components.
    ///
    /// No input handling or Tile Editor logic is included.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class GridRenderer : MonoBehaviour
    {
        // =========================================================
        // Inspector
        // =========================================================

        [Header("Grid Settings")]
        [SerializeField]
        private GridSettings settings = new GridSettings();

        [Header("Shader")]
        [SerializeField]
        private Shader gridShader;

        [Header("Rendering")]
        [FormerlySerializedAs("sortingOrder")]
        [Tooltip("Unity GameObject layer (0-31) used by Graphics.DrawMesh. Not Sorting Layer.")]
        [SerializeField, Range(0, 31)]
        private int renderLayer = 0;

        [SerializeField]
        private float planeZ = 0f;

        [SerializeField]
        private bool gridVisible = true;

        [SerializeField]
        private bool showBoundary = true;


        // =========================================================
        // Runtime
        // =========================================================

        private Camera targetCamera;
        private Material gridMaterial;
        private Mesh gridMesh;

        private GridCoordinates coordinates;
#pragma warning disable CS0618
        private GridCoordinateSystem coordinateSystemCompat;
#pragma warning restore CS0618

        private Vector3[] quadVertices = new Vector3[4];

        private bool initialized;
        private bool shaderDirty = true;

        private Vector3 lastCameraPos;
        private Quaternion lastCameraRot;
        private float lastOrthoSize;
        private float lastAspect;
        private float lastFov;
        private bool lastOrtho;
        private float lastPlaneZ;
        private bool meshDirty = true;

        // Settings snapshot for dirty detection
        private struct SettingsSnapshot
        {
            public Vector2 origin;
            public float cellSizeX, cellSizeY;
            public Color minorColor, majorColor, boundaryColor;
            public float minorWidth, majorWidth, boundaryWidth;
            public int majorEvery;
            public bool showMajor;
            public GridBoundsMode boundsMode;
            public Vector2Int minCell, sizeInCells;
            public bool showBoundary;
            public float minimumCellPixelSize;
            public bool showAxisX, showAxisY;
            public float axisXWidth, axisYWidth;
            public Color axisXColor, axisYColor;
            public float minorFadeStart, minorFadeEnd, majorFadeStart, majorFadeEnd;
            public bool infiniteViewFadeEnabled;
            public float infiniteFadeStart, infiniteFadeEnd;

            public static bool Equals(in SettingsSnapshot a, in SettingsSnapshot b)
            {
                return a.origin == b.origin
                    && Mathf.Approximately(a.cellSizeX, b.cellSizeX)
                    && Mathf.Approximately(a.cellSizeY, b.cellSizeY)
                    && a.minorColor == b.minorColor
                    && a.majorColor == b.majorColor
                    && a.boundaryColor == b.boundaryColor
                    && Mathf.Approximately(a.minorWidth, b.minorWidth)
                    && Mathf.Approximately(a.majorWidth, b.majorWidth)
                    && Mathf.Approximately(a.boundaryWidth, b.boundaryWidth)
                    && a.majorEvery == b.majorEvery
                    && a.showMajor == b.showMajor
                    && a.boundsMode == b.boundsMode
                    && a.minCell == b.minCell
                    && a.sizeInCells == b.sizeInCells
                    && a.showBoundary == b.showBoundary
                    && Mathf.Approximately(a.minimumCellPixelSize, b.minimumCellPixelSize)
                    && a.showAxisX == b.showAxisX
                    && a.showAxisY == b.showAxisY
                    && Mathf.Approximately(a.axisXWidth, b.axisXWidth)
                    && Mathf.Approximately(a.axisYWidth, b.axisYWidth)
                    && a.axisXColor == b.axisXColor
                    && a.axisYColor == b.axisYColor
                    && Mathf.Approximately(a.minorFadeStart, b.minorFadeStart)
                    && Mathf.Approximately(a.minorFadeEnd, b.minorFadeEnd)
                    && Mathf.Approximately(a.majorFadeStart, b.majorFadeStart)
                    && Mathf.Approximately(a.majorFadeEnd, b.majorFadeEnd)
                    && a.infiniteViewFadeEnabled == b.infiniteViewFadeEnabled
                    && Mathf.Approximately(a.infiniteFadeStart, b.infiniteFadeStart)
                    && Mathf.Approximately(a.infiniteFadeEnd, b.infiniteFadeEnd);
            }
        }

        private SettingsSnapshot snap;


        // =========================================================
        // Public API
        // =========================================================

        public GridSettings Settings => settings;

        public GridCoordinates Coordinates
        {
            get
            {
                EnsureCoordinates();
                return coordinates;
            }
        }

        [System.Obsolete("Use Coordinates instead.")]
        public GridCoordinateSystem CoordinateSystem
        {
            get
            {
                EnsureCoordinates();
#pragma warning disable CS0618
                if (coordinateSystemCompat == null)
                    coordinateSystemCompat = new GridCoordinateSystem(settings);
                coordinateSystemCompat.ApplySettings(settings);
                return coordinateSystemCompat;
#pragma warning restore CS0618
            }
        }

        public Camera TargetCamera => targetCamera;

        public bool GridVisible
        {
            get => gridVisible;
            set
            {
                if (gridVisible == value) return;
                gridVisible = value;
                if (gridVisible)
                {
                    shaderDirty = true;
                    meshDirty = true;
                }
            }
        }

        public bool ShowBoundary
        {
            get => showBoundary;
            set
            {
                if (showBoundary == value) return;
                showBoundary = value;
                shaderDirty = true;
            }
        }


        // =========================================================
        // Shader Properties
        // =========================================================

        private static readonly int GridOriginID =
            Shader.PropertyToID("_GridOrigin");

        private static readonly int CellSizeID =
            Shader.PropertyToID("_CellSize");

        private static readonly int MinorColorID =
            Shader.PropertyToID("_MinorColor");

        private static readonly int MajorColorID =
            Shader.PropertyToID("_MajorColor");

        private static readonly int BoundaryColorID =
            Shader.PropertyToID("_BoundaryColor");

        private static readonly int MinorWidthID =
            Shader.PropertyToID("_MinorWidth");

        private static readonly int MajorWidthID =
            Shader.PropertyToID("_MajorWidth");

        private static readonly int BoundaryWidthID =
            Shader.PropertyToID("_BoundaryWidth");

        private static readonly int MajorEveryID =
            Shader.PropertyToID("_MajorEvery");

        private static readonly int BoundsModeID =
            Shader.PropertyToID("_BoundsMode");

        private static readonly int BoundsMinID =
            Shader.PropertyToID("_BoundsMin");

        private static readonly int BoundsMaxID =
            Shader.PropertyToID("_BoundsMax");

        private static readonly int ShowBoundaryID =
            Shader.PropertyToID("_ShowBoundary");

        private static readonly int ShowMajorID =
            Shader.PropertyToID("_ShowMajor");

        private static readonly int MinCellPixelSizeID =
            Shader.PropertyToID("_MinCellPixelSize");

        private static readonly int ShowAxisXID =
            Shader.PropertyToID("_ShowAxisX");

        private static readonly int ShowAxisYID =
            Shader.PropertyToID("_ShowAxisY");

        private static readonly int AxisXWidthID =
            Shader.PropertyToID("_AxisXWidth");

        private static readonly int AxisYWidthID =
            Shader.PropertyToID("_AxisYWidth");

        private static readonly int AxisXColorID =
            Shader.PropertyToID("_AxisXColor");

        private static readonly int AxisYColorID =
            Shader.PropertyToID("_AxisYColor");

        private static readonly int MinorFadeStartID =
            Shader.PropertyToID("_MinorFadeStart");

        private static readonly int MinorFadeEndID =
            Shader.PropertyToID("_MinorFadeEnd");

        private static readonly int MajorFadeStartID =
            Shader.PropertyToID("_MajorFadeStart");

        private static readonly int MajorFadeEndID =
            Shader.PropertyToID("_MajorFadeEnd");

        private static readonly int ViewCenterID =
            Shader.PropertyToID("_ViewCenter");

        private static readonly int ViewHalfSizeID =
            Shader.PropertyToID("_ViewHalfSize");

        private static readonly int InfiniteFadeEnabledID =
            Shader.PropertyToID("_InfiniteFadeEnabled");

        private static readonly int InfiniteFadeStartID =
            Shader.PropertyToID("_InfiniteFadeStart");

        private static readonly int InfiniteFadeEndID =
            Shader.PropertyToID("_InfiniteFadeEnd");


        // =========================================================
        // Unity Lifecycle
        // =========================================================

        private void OnEnable()
        {
            Initialize();
        }

        private void OnValidate()
        {
            if (settings == null)
                settings = new GridSettings();

            settings.Validate();

            SyncCoordinates();
            shaderDirty = true;
            meshDirty = true;
        }

        private void LateUpdate()
        {
            if (!initialized)
                Initialize();

            if (!gridVisible)
                return;

            if (targetCamera == null ||
                gridMaterial == null ||
                gridMesh == null)
                return;

            settings.Validate();

            bool cameraChanged = HasCameraChanged();

            if (shaderDirty || HasSettingsChanged() || cameraChanged)
            {
                UpdateShaderProperties();
                CaptureSettingsSnapshot();
                shaderDirty = false;
            }

            if (meshDirty || cameraChanged)
            {
                UpdateGridMesh();
                CaptureCameraSnapshot();
                meshDirty = false;
            }

            Graphics.DrawMesh(
                gridMesh,
                Matrix4x4.identity,
                gridMaterial,
                Mathf.Clamp(renderLayer, 0, 31),
                targetCamera,
                0,
                null,
                ShadowCastingMode.Off,
                false,
                null,
                LightProbeUsage.Off,
                null
            );
        }

        private void OnDisable()
        {
            ReleaseResources();
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }


        // =========================================================
        // Initialization
        // =========================================================

        private void Initialize()
        {
            targetCamera = GetComponent<Camera>();

            if (settings == null)
                settings = new GridSettings();

            settings.Validate();

            SyncCoordinates();

            CreateMaterial();

            CreateMesh();

            shaderDirty = true;
            meshDirty = true;
            initialized = true;
        }

        private void CreateMaterial()
        {
            if (gridShader == null)
            {
                throw new InvalidOperationException($"GridRenderer on '{name}': Required shader 'MUD.Modules.Grids/Grid' not found.");
            }

            if (gridMaterial != null)
                return;

            gridMaterial = new Material(gridShader)
            {
                name = "Runtime Grid Material",
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private void CreateMesh()
        {
            if (gridMesh != null)
                return;

            gridMesh = new Mesh
            {
                name = "Runtime Grid Camera Quad",
                hideFlags = HideFlags.HideAndDontSave
            };

            gridMesh.vertices = new Vector3[4];

            gridMesh.triangles = new[]
            {
                0, 1, 2,
                0, 2, 3
            };

            gridMesh.MarkDynamic();
        }


        // =========================================================
        // Shader Configuration
        // =========================================================

        private void UpdateShaderProperties()
        {
            Vector2 cellSize = settings.CellSize;

            gridMaterial.SetVector(
                GridOriginID,
                settings.origin
            );

            gridMaterial.SetVector(
                CellSizeID,
                cellSize
            );

            gridMaterial.SetColor(
                MinorColorID,
                settings.minorLineColor
            );

            gridMaterial.SetColor(
                MajorColorID,
                settings.majorLineColor
            );

            gridMaterial.SetColor(
                BoundaryColorID,
                settings.boundaryColor
            );

            gridMaterial.SetFloat(
                MinorWidthID,
                settings.minorLineWidth
            );

            gridMaterial.SetFloat(
                MajorWidthID,
                settings.majorLineWidth
            );

            gridMaterial.SetFloat(
                BoundaryWidthID,
                settings.boundaryLineWidth
            );

            gridMaterial.SetFloat(
                MajorEveryID,
                settings.majorLineEvery
            );

            gridMaterial.SetFloat(
                BoundsModeID,
                settings.boundsMode == GridBoundsMode.Infinite
                    ? 0f
                    : 1f
            );

            gridMaterial.SetVector(
                BoundsMinID,
                settings.WorldMin
            );

            gridMaterial.SetVector(
                BoundsMaxID,
                settings.WorldMax
            );

            gridMaterial.SetFloat(
                ShowBoundaryID,
                showBoundary ? 1f : 0f
            );

            gridMaterial.SetFloat(
                ShowMajorID,
                settings.showMajor ? 1f : 0f
            );

            gridMaterial.SetFloat(
                MinCellPixelSizeID,
                settings.minimumCellPixelSize
            );

            gridMaterial.SetFloat(
                ShowAxisXID,
                settings.showAxisX ? 1f : 0f
            );

            gridMaterial.SetFloat(
                ShowAxisYID,
                settings.showAxisY ? 1f : 0f
            );

            gridMaterial.SetFloat(
                AxisXWidthID,
                settings.axisXWidth
            );

            gridMaterial.SetFloat(
                AxisYWidthID,
                settings.axisYWidth
            );

            gridMaterial.SetColor(
                AxisXColorID,
                settings.axisXColor
            );

            gridMaterial.SetColor(
                AxisYColorID,
                settings.axisYColor
            );

            gridMaterial.SetFloat(MinorFadeStartID, settings.minorFadeStart);
            gridMaterial.SetFloat(MinorFadeEndID, settings.minorFadeEnd);
            gridMaterial.SetFloat(MajorFadeStartID, settings.majorFadeStart);
            gridMaterial.SetFloat(MajorFadeEndID, settings.majorFadeEnd);

            Vector3 camPos = targetCamera != null ? targetCamera.transform.position : Vector3.zero;
            float orthoSize = targetCamera != null ? Mathf.Max(0.01f, targetCamera.orthographicSize) : 10f;
            float aspect = targetCamera != null ? Mathf.Max(0.01f, targetCamera.aspect) : 1f;
            Vector2 halfSize = new Vector2(orthoSize * aspect, orthoSize);
            gridMaterial.SetVector(ViewCenterID, new Vector4(camPos.x, camPos.y, 0f, 0f));
            gridMaterial.SetVector(ViewHalfSizeID, new Vector4(halfSize.x, halfSize.y, 0f, 0f));
            gridMaterial.SetFloat(InfiniteFadeEnabledID, settings.infiniteViewFadeEnabled ? 1f : 0f);
            gridMaterial.SetFloat(InfiniteFadeStartID, settings.infiniteFadeStart);
            gridMaterial.SetFloat(InfiniteFadeEndID, settings.infiniteFadeEnd);
        }


        private SettingsSnapshot BuildSettingsSnapshot()
        {
            return new SettingsSnapshot
            {
                origin = settings.origin,
                cellSizeX = settings.cellSizeX,
                cellSizeY = settings.cellSizeY,
                minorColor = settings.minorLineColor,
                majorColor = settings.majorLineColor,
                boundaryColor = settings.boundaryColor,
                minorWidth = settings.minorLineWidth,
                majorWidth = settings.majorLineWidth,
                boundaryWidth = settings.boundaryLineWidth,
                majorEvery = settings.majorLineEvery,
                showMajor = settings.showMajor,
                boundsMode = settings.boundsMode,
                minCell = settings.minCell,
                sizeInCells = settings.sizeInCells,
                showBoundary = showBoundary,
                minimumCellPixelSize = settings.minimumCellPixelSize,
                showAxisX = settings.showAxisX,
                showAxisY = settings.showAxisY,
                axisXWidth = settings.axisXWidth,
                axisYWidth = settings.axisYWidth,
                axisXColor = settings.axisXColor,
                axisYColor = settings.axisYColor,
                minorFadeStart = settings.minorFadeStart,
                minorFadeEnd = settings.minorFadeEnd,
                majorFadeStart = settings.majorFadeStart,
                majorFadeEnd = settings.majorFadeEnd,
                infiniteViewFadeEnabled = settings.infiniteViewFadeEnabled,
                infiniteFadeStart = settings.infiniteFadeStart,
                infiniteFadeEnd = settings.infiniteFadeEnd,
            };
        }

        private bool HasSettingsChanged()
        {
            return !SettingsSnapshot.Equals(snap, BuildSettingsSnapshot());
        }

        private void CaptureSettingsSnapshot()
        {
            snap = BuildSettingsSnapshot();
        }

        private bool HasCameraChanged()
        {
            Transform t = targetCamera.transform;
            return lastCameraPos != t.position
                || lastCameraRot != t.rotation
                || !Mathf.Approximately(lastOrthoSize, targetCamera.orthographicSize)
                || !Mathf.Approximately(lastAspect, targetCamera.aspect)
                || !Mathf.Approximately(lastFov, targetCamera.fieldOfView)
                || lastOrtho != targetCamera.orthographic
                || !Mathf.Approximately(lastPlaneZ, planeZ);
        }

        private void CaptureCameraSnapshot()
        {
            Transform t = targetCamera.transform;
            lastCameraPos = t.position;
            lastCameraRot = t.rotation;
            lastOrthoSize = targetCamera.orthographicSize;
            lastAspect = targetCamera.aspect;
            lastFov = targetCamera.fieldOfView;
            lastOrtho = targetCamera.orthographic;
            lastPlaneZ = planeZ;
        }

        // =========================================================
        // Camera Quad
        // =========================================================

        private void UpdateGridMesh()
        {
            if (targetCamera == null)
                return;

            float distance =
                Mathf.Abs(
                    targetCamera.transform.position.z -
                    planeZ
                );

            if (targetCamera.orthographic)
            {
                distance = 0f;
            }

            Vector3 bottomLeft =
                targetCamera.ViewportToWorldPoint(
                    new Vector3(0f, 0f, distance)
                );

            Vector3 bottomRight =
                targetCamera.ViewportToWorldPoint(
                    new Vector3(1f, 0f, distance)
                );

            Vector3 topRight =
                targetCamera.ViewportToWorldPoint(
                    new Vector3(1f, 1f, distance)
                );

            Vector3 topLeft =
                targetCamera.ViewportToWorldPoint(
                    new Vector3(0f, 1f, distance)
                );

            bottomLeft.z = planeZ;
            bottomRight.z = planeZ;
            topRight.z = planeZ;
            topLeft.z = planeZ;

            quadVertices[0] = bottomLeft;
            quadVertices[1] = bottomRight;
            quadVertices[2] = topRight;
            quadVertices[3] = topLeft;

            gridMesh.vertices = quadVertices;

            gridMesh.RecalculateBounds();
        }


        // =========================================================
        // Public Control API
        // =========================================================



        public void SetSettings(GridSettings newSettings)
        {
            if (newSettings == null)
                return;

            settings = newSettings;
            settings.Validate();
            SyncCoordinates();
        }

        public void Refresh()
        {
            if (settings != null)
                settings.Validate();

            SyncCoordinates();
        }

        private void EnsureCoordinates()
        {
            if (coordinates == null)
                SyncCoordinates();
        }

        private void SyncCoordinates()
        {
            if (settings == null)
                settings = new GridSettings();

            settings.Validate();

            if (coordinates == null)
                coordinates = new GridCoordinates(settings);
            else
                coordinates.ApplySettings(settings);
        }


        // =========================================================
        // Resource Cleanup
        // =========================================================

        private void ReleaseResources()
        {
            initialized = false;

            if (gridMaterial != null)
            {
                gridMaterial.SmartDestroy();
                gridMaterial = null;
            }

            if (gridMesh != null)
            {
                gridMesh.SmartDestroy();
                gridMesh = null;
            }
        }
    }
}
