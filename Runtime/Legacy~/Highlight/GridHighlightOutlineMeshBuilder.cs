using System.Collections.Generic;
using UnityEngine;

namespace MUD.Modules.Grids
{
    internal static class GridHighlightOutlineMeshBuilder
    {
        internal static void RebuildOutlineMesh(GridRenderer grid, GridHighlightRenderer.LayerRenderData data, float planeZ)
        {
            data.OutlineDirty = false;
            if (data.Layer == null || data.Layer.CellCount == 0)
            {
                if (data.OutlineMesh != null) data.OutlineMesh.Clear();
                return;
            }

            var contours = new List<GridHighlightContourBuilder.Contour>();
            Vector2 origin = grid.Settings.origin;
            Vector2 cellSize = grid.Settings.CellSize;
            float pixelsPerWorld = GetPixelsPerWorld(grid.TargetCamera, planeZ);
            float halfWidthWorld = Mathf.Max(0f, data.Layer.Style.outlineWidth) * 0.5f / pixelsPerWorld;
            GridHighlightContourBuilder.Build(data.Layer.Cells, origin, cellSize, contours);
            if (contours.Count == 0)
            {
                if (data.OutlineMesh != null) data.OutlineMesh.Clear();
                return;
            }

            var style = data.Layer.Style;
            var vertsList = new List<Vector3>(256);
            var normalsList = new List<Vector3>(256);
            var uvsList = new List<Vector2>(256);
            var trisList = new List<int>(384);

            if (!style.outlineDashEnabled)
            {
                BuildSolidOutlineMesh(contours, planeZ, vertsList, normalsList, uvsList, trisList);
            }
            else
            {
                float dashLenPx = Mathf.Max(0.1f, style.outlineDashLength);
                float gapLenPx = Mathf.Max(0.1f, style.outlineDashGap);
                float dashLenWorld = dashLenPx / pixelsPerWorld;
                float gapLenWorld = gapLenPx / pixelsPerWorld;
                float periodWorld = dashLenWorld + gapLenWorld;
                float offsetWorld = style.outlineDashOffset / pixelsPerWorld;
                if (style.outlineDashAnimate)
                {
                    float dirSign = style.outlineDashClockwise ? -1f : 1f;
                    offsetWorld += Time.time * style.outlineDashSpeed * dirSign / pixelsPerWorld;
                }
                BuildDashedOutlineMesh(contours, planeZ, dashLenWorld, gapLenWorld, periodWorld, offsetWorld, vertsList, normalsList, uvsList, trisList);
            }

            if (vertsList.Count == 0)
            {
                if (data.OutlineMesh != null) data.OutlineMesh.Clear();
                return;
            }

            if (data.OutlineMesh == null)
            {
                data.OutlineMesh = new Mesh { name = "Grid Highlight Arc Outline" };
                data.OutlineMesh.MarkDynamic();
            }
            data.OutlineMesh.Clear();
            data.OutlineMesh.SetVertices(vertsList);
            data.OutlineMesh.SetNormals(normalsList);
            data.OutlineMesh.SetUVs(0, uvsList);
            data.OutlineMesh.SetTriangles(trisList, 0);
            data.OutlineMesh.RecalculateBounds();
        }

        internal static float GetPixelsPerWorld(Camera cam, float planeZ)
        {
            if (cam == null)
                return 1f;

            float pixelsPerWorld;
            if (cam.orthographic)
                pixelsPerWorld = cam.pixelHeight / (cam.orthographicSize * 2f);
            else
                pixelsPerWorld = cam.pixelHeight / (2f * Mathf.Max(0.01f, Mathf.Abs(cam.transform.position.z - planeZ)) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            return pixelsPerWorld <= 0.0001f ? 1f : pixelsPerWorld;
        }

        internal static int GetContourEdgeIndex(GridHighlightContourBuilder.Contour contour, float arc)
        {
            int n = contour.Points.Count;
            if (n == 0)
                return -1;
            if (arc <= contour.Points[0].ArcLength)
                return 0;

            // Arc lengths are ascending; find the last vertex at or before arc.
            int lo = 0;
            int hi = n - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (contour.Points[mid].ArcLength <= arc)
                    lo = mid;
                else
                    hi = mid - 1;
            }
            return lo;
        }

        private static int FindVertexIndex(GridHighlightContourBuilder.Contour contour, float arc)
        {
            int n = contour.Points.Count;
            if (n == 0)
                return -1;
            if (Mathf.Abs(arc - contour.TotalLength) < 0.0001f && Mathf.Abs(contour.Points[0].ArcLength) < 0.0001f)
                return 0;

            int lo = 0;
            int hi = n - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                float a = contour.Points[mid].ArcLength;
                if (Mathf.Abs(arc - a) < 0.0001f)
                    return mid;
                if (a < arc)
                    lo = mid + 1;
                else
                    hi = mid - 1;
            }
            return -1;
        }

        private static void SampleContour(GridHighlightContourBuilder.Contour contour, float arc, out Vector2 pos, out Vector2 dir)
        {
            int n = contour.Points.Count;
            arc = Mathf.Clamp(arc, 0f, contour.TotalLength);
            int i = GetContourEdgeIndex(contour, arc);
            int j = (i + 1) % n;
            Vector2 p0 = contour.Points[i].Position;
            Vector2 p1 = contour.Points[j].Position;
            float a0 = contour.Points[i].ArcLength;
            float a1 = (i == n - 1) ? contour.TotalLength : contour.Points[j].ArcLength;
            float len = Mathf.Max(a1 - a0, 0.0001f);
            float t = Mathf.Clamp01((arc - a0) / len);
            pos = Vector2.Lerp(p0, p1, t);
            dir = (p1 - p0);
            if (dir.sqrMagnitude > 0.000001f) dir.Normalize();
            else dir = Vector2.right;
        }

        private static Vector2 ComputeMiter(Vector2 d0, Vector2 d1)
        {
            Vector2 n0 = new Vector2(-d0.y, d0.x);
            Vector2 n1 = new Vector2(-d1.y, d1.x);
            Vector2 miter = n0 + n1;
            float denom = 1f + Vector2.Dot(n0, n1);
            if (Mathf.Abs(denom) < 0.001f)
                miter = n0;
            else
                miter /= denom;
            float miterLenSq = miter.sqrMagnitude;
            if (miterLenSq > 4f) miter = miter.normalized * 2f;
            return miter;
        }

        private static Vector2 ContourDirAtVertex(GridHighlightContourBuilder.Contour contour, int vertexIndex, bool outgoing)
        {
            int n = contour.Points.Count;
            int i = vertexIndex % n;
            int prev = (i - 1 + n) % n;
            int next = (i + 1) % n;
            Vector2 p = contour.Points[i].Position;
            if (outgoing)
            {
                Vector2 pNext = contour.Points[next].Position;
                Vector2 d = pNext - p;
                if (d.sqrMagnitude > 0.000001f) d.Normalize();
                return d;
            }
            else
            {
                Vector2 pPrev = contour.Points[prev].Position;
                Vector2 d = p - pPrev;
                if (d.sqrMagnitude > 0.000001f) d.Normalize();
                return d;
            }
        }

        private static Vector2 ContourMiterAtVertex(GridHighlightContourBuilder.Contour contour, int vertexIndex)
        {
            Vector2 d0 = ContourDirAtVertex(contour, vertexIndex, false);
            Vector2 d1 = ContourDirAtVertex(contour, vertexIndex, true);
            return ComputeMiter(d0, d1);
        }

        private static void AddStripVertex(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, Vector2 pos, Vector2 miter, float planeZ)
        {
            Vector3 p = new Vector3(pos.x, pos.y, planeZ);
            Vector3 n = new Vector3(miter.x, miter.y, 0f);
            verts.Add(p); normals.Add(n); uvs.Add(new Vector2(0f, 1f));
            verts.Add(p); normals.Add(n); uvs.Add(new Vector2(0f, -1f));
        }

        private static void AddStripQuad(List<int> tris, int baseVi)
        {
            int i0 = baseVi;
            int i1 = baseVi + 1;
            int i2 = baseVi + 2;
            int i3 = baseVi + 3;
            tris.Add(i0); tris.Add(i2); tris.Add(i1);
            tris.Add(i1); tris.Add(i2); tris.Add(i3);
        }

        private static void EmitContourStrip(GridHighlightContourBuilder.Contour contour, float s0, float s1, float planeZ,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            if (s1 <= s0) return;
            int n = contour.Points.Count;
            float L = contour.TotalLength;
            s0 = Mathf.Clamp(s0, 0f, L);
            s1 = Mathf.Clamp(s1, 0f, L);
            if (s1 - s0 < 0.0001f) return;

            var points = new List<(Vector2 pos, Vector2 miter)>(8);

            SampleContour(contour, s0, out Vector2 p0, out Vector2 d0s);
            points.Add((p0, MiterAtArc(contour, s0, d0s)));

            // Points are ascending by arc length: walk forward from s0 instead of rescanning.
            int startIndex = GetContourEdgeIndex(contour, s0);
            for (int i = startIndex + 1; i < n; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (a >= s1 - 0.0001f)
                    break;
                points.Add((contour.Points[i].Position, ContourMiterAtVertex(contour, i)));
            }

            SampleContour(contour, s1, out Vector2 p1, out Vector2 d1s);
            points.Add((p1, MiterAtArc(contour, s1, d1s)));

            if (points.Count < 2) return;
            int baseVi = verts.Count;
            for (int i = 0; i < points.Count; i++)
            {
                AddStripVertex(verts, normals, uvs, points[i].pos, points[i].miter, planeZ);
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                AddStripQuad(tris, baseVi + i * 2);
            }
        }

        private static Vector2 MiterAtArc(GridHighlightContourBuilder.Contour contour, float arc, Vector2 dirAtArc)
        {
            int i = FindVertexIndex(contour, arc);
            if (i >= 0)
                return ContourMiterAtVertex(contour, i);
            return new Vector2(-dirAtArc.y, dirAtArc.x);
        }

        private static void BuildSolidOutlineMesh(List<GridHighlightContourBuilder.Contour> contours, float planeZ,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            for (int c = 0; c < contours.Count; c++)
            {
                BuildSolidOutlineMeshSingle(contours[c], planeZ, verts, normals, uvs, tris);
            }
        }

        private static void BuildSolidOutlineMeshSingle(GridHighlightContourBuilder.Contour contour, float planeZ,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            int n = contour.Points.Count;
            if (n < 3) return;
            int baseVi = verts.Count;
            for (int i = 0; i <= n; i++)
            {
                int idx = i % n;
                Vector2 p = contour.Points[idx].Position;
                Vector2 miter = ContourMiterAtVertex(contour, idx);
                AddStripVertex(verts, normals, uvs, p, miter, planeZ);
            }
            for (int i = 0; i < n; i++)
            {
                AddStripQuad(tris, baseVi + i * 2);
            }
        }

        private static void EmitContourStripWrapped(GridHighlightContourBuilder.Contour contour, float s0, float s1, float L, float planeZ,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            var points = new List<(Vector2 pos, Vector2 miter)>(8);
            SampleContour(contour, s0, out Vector2 p0, out Vector2 d0s);
            points.Add((p0, MiterAtArc(contour, s0, d0s)));
            for (int i = 0; i < contour.Points.Count; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (a > s0 + 0.0001f && a < L - 0.0001f)
                    points.Add((contour.Points[i].Position, ContourMiterAtVertex(contour, i)));
            }
            points.Add((contour.Points[0].Position, ContourMiterAtVertex(contour, 0)));
            for (int i = 1; i < contour.Points.Count; i++)
            {
                float a = contour.Points[i].ArcLength;
                if (a > 0.0001f && a < s1 - 0.0001f)
                    points.Add((contour.Points[i].Position, ContourMiterAtVertex(contour, i)));
            }
            if (s1 > 0.0001f)
            {
                SampleContour(contour, s1, out Vector2 p1, out Vector2 d1s);
                points.Add((p1, MiterAtArc(contour, s1, d1s)));
            }
            if (points.Count < 2) return;
            int baseVi = verts.Count;
            for (int i = 0; i < points.Count; i++)
            {
                AddStripVertex(verts, normals, uvs, points[i].pos, points[i].miter, planeZ);
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                AddStripQuad(tris, baseVi + i * 2);
            }
        }

        private static void BuildDashedOutlineMesh(List<GridHighlightContourBuilder.Contour> contours, float planeZ,
            float dashLenWorld, float gapLenWorld, float periodWorld, float offsetWorld,
            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            for (int c = 0; c < contours.Count; c++)
            {
                var contour = contours[c];
                int n = contour.Points.Count;
                if (n < 3) continue;
                float L = contour.TotalLength;
                if (L <= 0.0001f) continue;

                float off = offsetWorld % periodWorld;
                if (off < 0f) off += periodWorld;

                float dashStart = -off;
                while (dashStart + dashLenWorld < 0f) dashStart += periodWorld;
                while (dashStart > 0f) dashStart -= periodWorld;

                for (float s = dashStart; s < L; s += periodWorld)
                {
                    float ds0 = s;
                    float ds1 = s + dashLenWorld;
                    if (ds1 <= 0f) continue;
                    if (ds0 >= L) break;

                    if (ds0 < 0f && ds1 > L)
                    {
                        BuildSolidOutlineMeshSingle(contour, planeZ, verts, normals, uvs, tris);
                        break;
                    }

                    if (ds0 < 0f)
                    {
                        EmitContourStripWrapped(contour, L + ds0, ds1, L, planeZ, verts, normals, uvs, tris);
                    }
                    else if (ds1 > L)
                    {
                        EmitContourStripWrapped(contour, ds0, ds1 - L, L, planeZ, verts, normals, uvs, tris);
                    }
                    else
                    {
                        EmitContourStrip(contour, ds0, ds1, planeZ, verts, normals, uvs, tris);
                    }
                }
            }
        }
    }
}
