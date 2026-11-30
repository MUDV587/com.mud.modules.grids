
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

        [Min(0.001f)]
        public float minorLineWidth = 0.025f;

        [Min(0.001f)]
        public float majorLineWidth = 0.045f;

        [Min(0.001f)]
        public float boundaryLineWidth = 0.075f;

        public Color minorLineColor =
            new Color(0.35f, 0.38f, 0.42f, 0.55f);

        public Color majorLineColor =
            new Color(0.55f, 0.58f, 0.62f, 0.8f);

        public Color boundaryColor =
            new Color(0.9f, 0.9f, 0.95f, 1f);


        // =========================================================
        // Zoom Adaptation
        // =========================================================

        [Header("Zoom Adaptation")]

        [Tooltip("Minimum cell size in screen pixels.")]
        [Min(0.1f)]
        public float minimumCellPixelSize = 4f;

        [Tooltip("Maximum cell size in screen pixels.")]
        [Min(0.1f)]
        public float maximumCellPixelSize = 256f;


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

        public GridBounds GetBounds()
        {
            return GridBounds.FromMinSize(minCell, sizeInCells);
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
        // Validation
        // =========================================================

        /// <summary>
        /// Ensures all settings contain valid values.
        /// </summary>
        public void Validate()
        {
            cellSizeX = Mathf.Max(0.0001f, cellSizeX);
            cellSizeY = Mathf.Max(0.0001f, cellSizeY);

            sizeInCells.x = Mathf.Max(1, sizeInCells.x);
            sizeInCells.y = Mathf.Max(1, sizeInCells.y);

            majorLineEvery = Mathf.Max(1, majorLineEvery);

            minorLineWidth = Mathf.Max(0.001f, minorLineWidth);
            majorLineWidth = Mathf.Max(0.001f, majorLineWidth);
            boundaryLineWidth = Mathf.Max(0.001f, boundaryLineWidth);

            minimumCellPixelSize =
                Mathf.Max(0.1f, minimumCellPixelSize);

            maximumCellPixelSize =
                Mathf.Max(minimumCellPixelSize, maximumCellPixelSize);

            RefreshCache();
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
