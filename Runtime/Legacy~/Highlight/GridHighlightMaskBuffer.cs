using System;
using UnityEngine;

namespace MUD.Modules.Grids
{
    internal static class GridHighlightMaskBuffer
    {
        internal static void RebuildMask(GridRenderer grid, GridHighlightRenderer.LayerRenderData data, GridHighlightRenderer.MaskWindow window, float planeZ, ref TextureFormat maskTextureFormat, ref bool maskTextureFormatResolved)
        {
            if (!window.Valid)
            {
                GridHighlightRenderer.ReleaseLayerRuntime(data);
                data.MaskDirty = false;
                return;
            }

            bool sameSize = data.MaskTexture != null && data.Mask != null && data.MaskWidth == window.Width && data.MaskHeight == window.Height;
            bool canRemap = sameSize && !data.MaskDirty && window.OriginCell != data.MaskOriginCell;

            if (canRemap)
            {
                RemapMask(grid, data, window, planeZ, ref maskTextureFormat, ref maskTextureFormatResolved);
                return;
            }

            Vector2Int originCell = window.OriginCell;
            int width = window.Width;
            int height = window.Height;

            EnsureMaskTexture(data, width, height, ref maskTextureFormat, ref maskTextureFormatResolved);
            if (data.MaskTexture == null || data.Mask == null)
            {
                data.MaskDirty = false;
                return;
            }

            Array.Clear(data.Mask, 0, data.Mask.Length);
            FillMaskCells(grid, data, originCell, width, height, window.UseBounds);

            data.MaskTexture.SetPixelData(data.Mask, 0);
            data.MaskTexture.Apply(false);

            data.MaskOriginCell = originCell;
            data.MaskWidth = width;
            data.MaskHeight = height;
            UpdateQuadMesh(grid, data, originCell, width, height, window.UseBounds, window.BoundsMin, window.BoundsMax, planeZ);
            data.MaskDirty = false;
            data.StyleDirty = true;
        }

        private static void FillMaskCells(GridRenderer grid, GridHighlightRenderer.LayerRenderData data, Vector2Int originCell, int width, int height, bool useBounds,
            bool skipOverlap = false, int overlapXMin = 0, int overlapYMin = 0, int overlapXMax = 0, int overlapYMax = 0)
        {
            int bpp = data.MaskBytesPerPixel;
            GridCoordinates coordinates = useBounds ? grid.Coordinates : null;
            foreach (Vector2Int cell in data.Layer.Cells)
            {
                int px = cell.x - originCell.x;
                int py = cell.y - originCell.y;
                if (px < 0 || py < 0 || px >= width || py >= height)
                    continue;
                if (skipOverlap && px >= overlapXMin && px < overlapXMax && py >= overlapYMin && py < overlapYMax)
                    continue;
                if (coordinates != null && !coordinates.IsInsideBounds(cell))
                    continue;
                WriteMaskPixel(data.Mask, (py * width + px) * bpp, bpp);
            }
        }

        private static void WriteMaskPixel(byte[] mask, int idx, int bpp)
        {
            mask[idx] = 255;
            if (bpp == 4)
            {
                mask[idx + 1] = 255;
                mask[idx + 2] = 255;
                mask[idx + 3] = 255;
            }
        }

        internal static void RemapMask(GridRenderer grid, GridHighlightRenderer.LayerRenderData data, GridHighlightRenderer.MaskWindow window, float planeZ, ref TextureFormat maskTextureFormat, ref bool maskTextureFormatResolved)
        {
            int width = window.Width;
            int height = window.Height;
            int bpp = data.MaskBytesPerPixel;
            int dx = window.OriginCell.x - data.MaskOriginCell.x;
            int dy = window.OriginCell.y - data.MaskOriginCell.y;

            // If shift is larger than window, full rebuild is simpler.
            if (Mathf.Abs(dx) >= width || Mathf.Abs(dy) >= height)
            {
                data.MaskDirty = true;
                RebuildMask(grid, data, window, planeZ, ref maskTextureFormat, ref maskTextureFormatResolved);
                return;
            }

            byte[] old = data.Mask;
            byte[] next = data.MaskBackBuffer;
            if (next == null || next.Length != old.Length)
                next = new byte[old.Length];
            Array.Clear(next, 0, next.Length);

            bool copied = TryCopyMaskRows(old, next, width, height, bpp, dx, dy,
                out int dstXMin, out int dstYMin, out int dstXMax, out int dstYMax);

            data.MaskBackBuffer = old;
            data.Mask = next;
            data.MaskOriginCell = window.OriginCell;
            data.MaskWidth = width;
            data.MaskHeight = height;
            FillMaskCells(grid, data, window.OriginCell, width, height, window.UseBounds,
                copied, dstXMin, dstYMin, dstXMax, dstYMax);

            data.MaskTexture.SetPixelData(data.Mask, 0);
            data.MaskTexture.Apply(false);
            UpdateQuadMesh(grid, data, window.OriginCell, width, height, window.UseBounds, window.BoundsMin, window.BoundsMax, planeZ);
            data.MaskDirty = false;
            data.StyleDirty = true;
        }

        /// <summary>
        /// Copies the overlapping region of a shifted mask window and reports the copied destination rect.
        /// Returns false when the shift leaves no overlap.
        /// </summary>
        internal static bool TryCopyMaskRows(byte[] source, byte[] destination, int width, int height, int bpp, int dx, int dy,
            out int dstXMin, out int dstYMin, out int dstXMax, out int dstYMax)
        {
            int srcXStart = Mathf.Max(0, -dx);
            int srcYStart = Mathf.Max(0, -dy);
            int srcXEnd = Mathf.Min(width, width - dx);
            int srcYEnd = Mathf.Min(height, height - dy);
            int copyWidth = srcXEnd - srcXStart;
            int copyHeight = srcYEnd - srcYStart;

            dstXMin = srcXStart + dx;
            dstYMin = srcYStart + dy;
            dstXMax = dstXMin + copyWidth;
            dstYMax = dstYMin + copyHeight;
            if (copyWidth <= 0 || copyHeight <= 0)
                return false;

            int rowBytes = copyWidth * bpp;
            for (int srcY = srcYStart; srcY < srcYEnd; srcY++)
            {
                int dstY = srcY + dy;
                int srcIndex = (srcY * width + srcXStart) * bpp;
                int dstIndex = (dstY * width + (srcXStart + dx)) * bpp;
                Buffer.BlockCopy(source, srcIndex, destination, dstIndex, rowBytes);
            }
            return true;
        }

        internal static bool NeedsMaskWindowUpdate(GridHighlightRenderer.LayerRenderData data, GridHighlightRenderer.MaskWindow window)
        {
            if (!window.Valid)
                return true;
            if (data.MaskTexture == null || data.Mask == null)
                return true;
            return window.OriginCell != data.MaskOriginCell || window.Width != data.MaskWidth || window.Height != data.MaskHeight;
        }

        private static void EnsureMaskTexture(GridHighlightRenderer.LayerRenderData data, int width, int height, ref TextureFormat maskTextureFormat, ref bool maskTextureFormatResolved)
        {
            if (data.MaskTexture != null && data.MaskWidth == width && data.MaskHeight == height && data.Mask != null)
                return;

            if (data.MaskTexture != null)
                data.MaskTexture.SmartDestroy();

            TextureFormat format = GetMaskTextureFormat(ref maskTextureFormat, ref maskTextureFormatResolved);
            int bpp = format == TextureFormat.RGBA32 ? 4 : 1;
            data.MaskTexture = new Texture2D(width, height, format, false, true)
            {
                name = "GridHighlightMask",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            int len = width * height * bpp;
            data.Mask = new byte[len];
            data.MaskBackBuffer = new byte[len];
            data.MaskBytesPerPixel = bpp;
            data.MaskWidth = width;
            data.MaskHeight = height;
            data.MaskDirty = true;
        }

        private static TextureFormat GetMaskTextureFormat(ref TextureFormat maskTextureFormat, ref bool maskTextureFormatResolved)
        {
            if (maskTextureFormatResolved)
                return maskTextureFormat;

            if (SystemInfo.SupportsTextureFormat(TextureFormat.R8))
                maskTextureFormat = TextureFormat.R8;
            else
                maskTextureFormat = TextureFormat.RGBA32;

            maskTextureFormatResolved = true;
            return maskTextureFormat;
        }

        internal static void UpdateQuadMesh(GridRenderer grid, GridHighlightRenderer.LayerRenderData data, Vector2Int originCell, int width, int height, bool useBounds, Vector2 boundsMin, Vector2 boundsMax, float planeZ)
        {
            Vector2 min = grid.Coordinates.CellToWorld(originCell);
            Vector2 max = grid.Coordinates.CellToWorld(new Vector2Int(originCell.x + width, originCell.y + height));

            Vector3[] verts = new Vector3[4]
            {
                new Vector3(min.x, min.y, planeZ),
                new Vector3(max.x, min.y, planeZ),
                new Vector3(max.x, max.y, planeZ),
                new Vector3(min.x, max.y, planeZ)
            };

            int[] tris = { 0, 2, 1, 0, 3, 2 };
            data.QuadMesh.Clear();
            data.QuadMesh.vertices = verts;
            data.QuadMesh.triangles = tris;
            data.QuadMesh.RecalculateBounds();
        }
    }
}
