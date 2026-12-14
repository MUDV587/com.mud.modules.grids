using UnityEngine;

namespace MUD.Modules.Grids
{
    internal static class GridHighlightMaskWindowCalculator
    {
        internal static GridHighlightRenderer.MaskWindow GetMaskWindow(GridRenderer grid, int maxMaskSize, int visibleWindowPadding)
        {
            GridHighlightRenderer.MaskWindow window = default;
            GridSettings s = grid.Settings;
            if (s.boundsMode != GridBoundsMode.Infinite)
            {
                GetFiniteWindow(grid, s, maxMaskSize, visibleWindowPadding, ref window);
                window.UseBounds = true;
                window.BoundsMin = s.WorldMin;
                window.BoundsMax = s.WorldMax;
                window.Valid = window.Width > 0 && window.Height > 0;
                return window;
            }

            if (!TryGetVisibleCellRange(grid, out Vector2Int minCell, out Vector2Int maxCell))
                return window;

            window.OriginCell = new Vector2Int(minCell.x - visibleWindowPadding, minCell.y - visibleWindowPadding);
            Vector2Int maxInclusive = new Vector2Int(maxCell.x + visibleWindowPadding, maxCell.y + visibleWindowPadding);
            window.Width = Mathf.Max(1, maxInclusive.x - window.OriginCell.x + 1);
            window.Height = Mathf.Max(1, maxInclusive.y - window.OriginCell.y + 1);
            window.Clamped = ClampMaskSize(ref window.OriginCell, ref window.Width, ref window.Height, maxMaskSize);
            window.Valid = window.Width > 0 && window.Height > 0;
            return window;
        }

        // The mask always covers the whole finite map when it fits. Only a map larger than the
        // mask limit gets a fixed-size window that follows the view, so panning stays a cheap remap.
        private static void GetFiniteWindow(GridRenderer grid, GridSettings s, int maxMaskSize, int padding, ref GridHighlightRenderer.MaskWindow window)
        {
            int max = Mathf.Max(16, maxMaskSize);
            int mapWidth = Mathf.Max(1, s.sizeInCells.x);
            int mapHeight = Mathf.Max(1, s.sizeInCells.y);
            int width = Mathf.Min(mapWidth, max);
            int height = Mathf.Min(mapHeight, max);
            Vector2Int origin = s.minCell;

            bool needsFollow = width < mapWidth || height < mapHeight;
            if (needsFollow && TryGetVisibleCellRange(grid, out Vector2Int visMin, out Vector2Int visMax))
            {
                int centerX = (visMin.x + visMax.x) / 2;
                int centerY = (visMin.y + visMax.y) / 2;
                origin.x = Mathf.Clamp(centerX - width / 2, s.minCell.x, s.minCell.x + mapWidth - width);
                origin.y = Mathf.Clamp(centerY - height / 2, s.minCell.y, s.minCell.y + mapHeight - height);
            }

            window.OriginCell = origin;
            window.Width = width;
            window.Height = height;
        }

        internal static bool ClampMaskSize(ref Vector2Int originCell, ref int width, ref int height, int maxMaskSize)
        {
            int max = Mathf.Max(16, maxMaskSize);
            if (width <= max && height <= max)
                return false;

            int newWidth = Mathf.Min(width, max);
            int newHeight = Mathf.Min(height, max);
            int offsetX = (width - newWidth) / 2;
            int offsetY = (height - newHeight) / 2;
            originCell += new Vector2Int(offsetX, offsetY);
            width = newWidth;
            height = newHeight;
            return true;
        }

        private static bool TryGetVisibleCellRange(GridRenderer grid, out Vector2Int minCell, out Vector2Int maxCell)
        {
            minCell = default;
            maxCell = default;
            Camera cam = grid.TargetCamera;
            if (cam == null)
                return false;

            bool h0 = grid.Coordinates.TryScreenToCell(cam, new Vector2(0, 0), 0f, out Vector2Int c0);
            bool h1 = grid.Coordinates.TryScreenToCell(cam, new Vector2(Screen.width, 0), 0f, out Vector2Int c1);
            bool h2 = grid.Coordinates.TryScreenToCell(cam, new Vector2(0, Screen.height), 0f, out Vector2Int c2);
            bool h3 = grid.Coordinates.TryScreenToCell(cam, new Vector2(Screen.width, Screen.height), 0f, out Vector2Int c3);

            if (h0 || h1 || h2 || h3)
            {
                bool has = false;
                minCell = new Vector2Int(int.MaxValue, int.MaxValue);
                maxCell = new Vector2Int(int.MinValue, int.MinValue);
                Acc(c0, h0, ref minCell, ref maxCell, ref has);
                Acc(c1, h1, ref minCell, ref maxCell, ref has);
                Acc(c2, h2, ref minCell, ref maxCell, ref has);
                Acc(c3, h3, ref minCell, ref maxCell, ref has);
                if (has) return true;
            }

            if (cam.orthographic)
            {
                float h = cam.orthographicSize;
                float w = h * cam.aspect;
                Vector3 p = cam.transform.position;
                Vector2Int a = grid.Coordinates.WorldToCell(new Vector3(p.x - w, p.y - h, 0f));
                Vector2Int b = grid.Coordinates.WorldToCell(new Vector3(p.x + w, p.y + h, 0f));
                minCell = new Vector2Int(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
                maxCell = new Vector2Int(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                return true;
            }

            return false;
        }

        private static void Acc(Vector2Int c, bool ok, ref Vector2Int min, ref Vector2Int max, ref bool has)
        {
            if (!ok) return;
            if (!has)
            {
                min = c; max = c; has = true; return;
            }
            min = new Vector2Int(Mathf.Min(min.x, c.x), Mathf.Min(min.y, c.y));
            max = new Vector2Int(Mathf.Max(max.x, c.x), Mathf.Max(max.y, c.y));
        }
    }
}
