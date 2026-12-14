
using System;
using UnityEngine;

namespace MUD.Modules.Grids
{
    /// <summary>
    /// Defines the configuration of an orthogonal 2D grid.
    /// All grid coordinates are expressed in cell units.
    /// </summary>
    [Serializable]
    public sealed class GridSettings
    {
        // =========================================================
        // Grid Transform
        // =========================================================

        [Header("Grid Transform")]

        [Min(0.0001f)]
        public float cellSizeX = 1f;

        [Min(0.0001f)]
        public float cellSizeY = 1f;

        /// <summary>
        /// World-space position of the lower-left corner of cell (0,0).
        /// </summary>
        public Vector2 origin = Vector2.zero;


        // =========================================================
        // Grid Bounds
        // =========================================================

        [Header("Grid Bounds")]

        public GridBoundsMode boundsMode = GridBoundsMode.Infinite;

        /// <summary>
        /// Minimum cell coordinate. Inclusive.
        /// </summary>
        public Vector2Int minCell = Vector2Int.zero;

        /// <summary>
        /// Map dimensions measured in cells.
        /// </summary>
        public Vector2Int sizeInCells = new Vector2Int(32, 32);


        // =========================================================
        // Grid Line Settings
        // =========================================================

        [Header("Grid Lines")]

        [Min(1)]
        public int majorLineEvery = 10;

        public bool showMajor = true;

        [Min(0.001f)]
        public float minorLineWidth = 1.0f;

        [Min(0.001f)]
        public float majorLineWidth = 1.6f;

        [Min(0.001f)]
        public float boundaryLineWidth = 2.0f;

        // Neutral dark (DCC-like) defaults
        public Color minorLineColor =
            new Color(0.45f, 0.47f, 0.50f, 0.22f);

        public Color majorLineColor =
            new Color(0.62f, 0.65f, 0.68f, 0.38f);

        public Color boundaryColor =
            new Color(0.82f, 0.84f, 0.88f, 0.90f);

        [Header("Axes")]
        public bool showAxisX = true;
        public bool showAxisY = true;

        [Min(0.001f)]
        public float axisXWidth = 2.0f;

        [Min(0.001f)]
        public float axisYWidth = 2.0f;

        // X axis is the horizontal line at y=0 (grid origin), Y axis is the vertical line at x=0.
        public Color axisXColor = new Color(0.84f, 0.28f, 0.28f, 0.95f);
        public Color axisYColor = new Color(0.36f, 0.74f, 0.38f, 0.95f);


        // =========================================================
        // Zoom Adaptation
        // =========================================================

        [Header("Zoom Adaptation")]

        [Tooltip("Minimum cell size in screen pixels.")]
        [Min(0.1f)]
        public float minimumCellPixelSize = 4f;

        [Header("LOD Fade (multipliers of minimumCellPixelSize)")]
        [Min(0f)] public float minorFadeStart = 1.0f;
        [Min(0f)] public float minorFadeEnd = 2.0f;
        [Tooltip("0 = auto (1 / majorLineEvery).")]
        [Min(0f)] public float majorFadeStart = 0f;
        [Min(0f)] public float majorFadeEnd = 1.0f;

        [Header("Infinite View Fade")]
        public bool infiniteViewFadeEnabled = true;
        [Tooltip("Fade start distance as viewport ratio from center (1 = view edge).")]
        [Min(0f)] public float infiniteFadeStart = 0.85f;
        [Tooltip("Fade end distance as viewport ratio from center (1 = view edge).")]
        [Min(0f)] public float infiniteFadeEnd = 1.05f;


        // =========================================================
        // Calculated Properties (cached; refreshed by Validate)
        // =========================================================

        [NonSerialized] private Vector2 cachedCellSize = new Vector2(1f, 1f);
        [NonSerialized] private Vector2Int cachedMaxCellExclusive = new Vector2Int(32, 32);
        [NonSerialized] private Vector2 cachedWorldMin = Vector2.zero;
        [NonSerialized] private Vector2 cachedWorldMax = new Vector2(32f, 32f);
        [NonSerialized] private bool cacheValid;
        [NonSerialized] private float cacheCellSizeX = 1f;
        [NonSerialized] private float cacheCellSizeY = 1f;
        [NonSerialized] private Vector2 cacheOrigin = Vector2.zero;
        [NonSerialized] private Vector2Int cacheMinCell = Vector2Int.zero;
        [NonSerialized] private Vector2Int cacheSizeInCells = new Vector2Int(32, 32);

        /// <summary>
        /// Actual cell dimensions.
        /// </summary>
        public Vector2 CellSize
        {
            get
            {
                EnsureCache();
                return cachedCellSize;
            }
        }

        /// <summary>
        /// Maximum cell coordinate.
        /// Exclusive.
        /// </summary>
        public Vector2Int MaxCellExclusive
        {
            get
            {
                EnsureCache();
                return cachedMaxCellExclusive;
            }
        }

        /// <summary>
        /// Minimum world-space boundary of the map.
        /// </summary>
        public Vector2 WorldMin
        {
            get
            {
                EnsureCache();
                return cachedWorldMin;
            }
        }

        /// <summary>
        /// Maximum world-space boundary of the map.
        /// </summary>
        public Vector2 WorldMax
        {
            get
            {
                EnsureCache();
                return cachedWorldMax;
            }
        }


        // =========================================================
        // Bounds Validation
        // =========================================================

        /// <summary>
        /// Determines whether a cell belongs to the current map.
        /// Infinite grids accept all coordinates.
        /// </summary>
        public bool IsInsideBounds(Vector2Int cell)
        {
            if (boundsMode == GridBoundsMode.Infinite)
                return true;

            Vector2Int max = MaxCellExclusive;

            return
                cell.x >= minCell.x &&
                cell.y >= minCell.y &&
                cell.x < max.x &&
                cell.y < max.y;
        }

        public bool HasBounds => boundsMode == GridBoundsMode.Finite;

        /// <summary>
        /// Bounds of the configured cell range. Returns default for infinite grids; check
        /// <see cref="HasBounds"/> before using it.
        /// </summary>
        public GridBounds GetBounds()
        {
            return HasBounds ? GridBounds.FromMinSize(minCell, sizeInCells) : default;
        }

        public GridCoordinates CreateCoordinates()
        {
            return new GridCoordinates(this);
        }

        [System.Obsolete("Use CreateCoordinates() instead.")]
        public GridCoordinateSystem CreateCoordinateSystem()
        {
#pragma warning disable CS0618
            return new GridCoordinateSystem(this);
#pragma warning restore CS0618
        }


        // =========================================================
        // Theme Presets
        // =========================================================

        public void ApplyDccDarkPreset()
        {
            minorLineColor = new Color(0.45f, 0.47f, 0.50f, 0.22f);
            majorLineColor = new Color(0.62f, 0.65f, 0.68f, 0.38f);
            boundaryColor = new Color(0.82f, 0.84f, 0.88f, 0.90f);
            axisXColor = new Color(0.84f, 0.28f, 0.28f, 0.95f);
            axisYColor = new Color(0.36f, 0.74f, 0.38f, 0.95f);
            minorLineWidth = 1.0f;
            majorLineWidth = 1.6f;
            boundaryLineWidth = 2.0f;
            axisXWidth = 2.0f;
            axisYWidth = 2.0f;
            showAxisX = true;
            showAxisY = true;
        }

        public void ApplyDccLightPreset()
        {
            minorLineColor = new Color(0.35f, 0.40f, 0.45f, 0.18f);
            majorLineColor = new Color(0.25f, 0.32f, 0.38f, 0.32f);
            boundaryColor = new Color(0.18f, 0.24f, 0.30f, 0.75f);
            axisXColor = new Color(0.78f, 0.22f, 0.22f, 0.95f);
            axisYColor = new Color(0.20f, 0.56f, 0.24f, 0.95f);
            minorLineWidth = 1.0f;
            majorLineWidth = 1.6f;
            boundaryLineWidth = 2.0f;
            axisXWidth = 2.0f;
            axisYWidth = 2.0f;
            showAxisX = true;
            showAxisY = true;
        }

        // =========================================================
        // Validation
        // =========================================================

        /// <summary>
        /// Ensures all settings contain valid values.
        /// </summary>
        public void Validate()
        {
            cellSizeX = SanitizeMin(cellSizeX, 0.0001f);
            cellSizeY = SanitizeMin(cellSizeY, 0.0001f);

            sizeInCells.x = Mathf.Max(1, sizeInCells.x);
            sizeInCells.y = Mathf.Max(1, sizeInCells.y);

            majorLineEvery = Mathf.Max(1, majorLineEvery);

            minorLineWidth = SanitizeMin(minorLineWidth, 0.001f);
            majorLineWidth = SanitizeMin(majorLineWidth, 0.001f);
            boundaryLineWidth = SanitizeMin(boundaryLineWidth, 0.001f);
            axisXWidth = SanitizeMin(axisXWidth, 0.001f);
            axisYWidth = SanitizeMin(axisYWidth, 0.001f);

            minimumCellPixelSize =
                SanitizeMin(minimumCellPixelSize, 0.1f);

            minorFadeStart = SanitizeMin(minorFadeStart, 0f);
            minorFadeEnd = SanitizeMin(minorFadeEnd, minorFadeStart + 0.001f);
            majorFadeStart = SanitizeMin(majorFadeStart, 0f);
            majorFadeEnd = SanitizeMin(majorFadeEnd, majorFadeStart + 0.001f);

            infiniteFadeStart = SanitizeMin(infiniteFadeStart, 0f);
            infiniteFadeEnd = SanitizeMin(infiniteFadeEnd, infiniteFadeStart + 0.001f);

            RefreshCache();
        }

        // Mathf.Max passes NaN through (NaN comparisons are always false), so filter it first.
        private static float SanitizeMin(float value, float min)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return min;
            return Mathf.Max(min, value);
        }

        public GridSettings Clone()
        {
            // Cache fields are consistent with the copied field values, so they clone safely.
            return (GridSettings)MemberwiseClone();
        }

        private void EnsureCache()
        {
            if (cacheValid
                && cacheCellSizeX == cellSizeX
                && cacheCellSizeY == cellSizeY
                && cacheOrigin == origin
                && cacheMinCell == minCell
                && cacheSizeInCells == sizeInCells)
            {
                return;
            }
            RefreshCache();
        }

        private void RefreshCache()
        {
            cacheCellSizeX = cellSizeX;
            cacheCellSizeY = cellSizeY;
            cacheOrigin = origin;
            cacheMinCell = minCell;
            cacheSizeInCells = sizeInCells;

            cachedCellSize = new Vector2(cellSizeX, cellSizeY);
            cachedMaxCellExclusive = minCell + new Vector2Int(sizeInCells.x, sizeInCells.y);
            cachedWorldMin = origin + Vector2.Scale(minCell, cachedCellSize);
            cachedWorldMax = origin + Vector2.Scale(cachedMaxCellExclusive, cachedCellSize);
            cacheValid = true;
        }
    }


}
