using System.Collections.Generic;
using UnityEngine;

namespace MUD.Modules.Grids
{
    internal static class GridHighlightContourBuilder
    {
        internal struct ContourPoint
        {
            public Vector2 Position;
            public float ArcLength;
        }

        internal sealed class Contour
        {
            public readonly List<ContourPoint> Points = new List<ContourPoint>(64);
            public float TotalLength;
        }

        // Builds closed orthogonal contours around occupied cells.
        // Edge direction keeps occupied cell on the left, producing CW outer contours in Y-up coords.
        public static void Build(IEnumerable<Vector2Int> cells, Vector2 origin, Vector2 cellSize, List<Contour> results)
        {
            results.Clear();
            if (cells == null)
                return;
            HashSet<Vector2Int> set = cells as HashSet<Vector2Int> ?? new HashSet<Vector2Int>(cells);
            if (set.Count == 0)
                return;

            var edges = new Dictionary<Vector2Int, List<Vector2Int>>(set.Count * 4);
            foreach (Vector2Int c in set)
            {
                if (!set.Contains(new Vector2Int(c.x, c.y + 1)))
                    AddEdge(edges, new Vector2Int(c.x, c.y + 1), new Vector2Int(c.x + 1, c.y + 1)); // top, +X
                if (!set.Contains(new Vector2Int(c.x + 1, c.y)))
                    AddEdge(edges, new Vector2Int(c.x + 1, c.y + 1), new Vector2Int(c.x + 1, c.y)); // right, -Y
                if (!set.Contains(new Vector2Int(c.x, c.y - 1)))
                    AddEdge(edges, new Vector2Int(c.x + 1, c.y), new Vector2Int(c.x, c.y)); // bottom, -X
                if (!set.Contains(new Vector2Int(c.x - 1, c.y)))
                    AddEdge(edges, new Vector2Int(c.x, c.y), new Vector2Int(c.x, c.y + 1)); // left, +Y
            }

            while (edges.Count > 0)
            {
                Vector2Int start = default;
                bool found = false;
                foreach (var kv in edges)
                {
                    if (kv.Value.Count > 0) { start = kv.Key; found = true; break; }
                }
                if (!found) break;

                var contour = new Contour();
                Vector2Int current = start;
                Vector2Int prev = current;
                float arc = 0f;
                bool closed = false;

                for (int guard = 0; guard < 100000; guard++)
                {
                    if (!edges.TryGetValue(current, out var outs) || outs.Count == 0)
                        break;

                    Vector2Int next = outs[outs.Count - 1];
                    outs.RemoveAt(outs.Count - 1);
                    if (outs.Count == 0) edges.Remove(current);

                    Vector2 p = CellCornerToWorld(current, origin, cellSize);
                    contour.Points.Add(new ContourPoint { Position = p, ArcLength = arc });

                    Vector2 pNext = CellCornerToWorld(next, origin, cellSize);
                    arc += Vector2.Distance(p, pNext);
                    prev = current;
                    current = next;

                    if (current == start)
                    {
                        closed = true;
                        break;
                    }
                }

                if (closed && contour.Points.Count >= 4)
                {
                    contour.TotalLength = arc;
                    results.Add(contour);
                }
            }
        }

        private static void AddEdge(Dictionary<Vector2Int, List<Vector2Int>> edges, Vector2Int from, Vector2Int to)
        {
            if (!edges.TryGetValue(from, out var list))
            {
                list = new List<Vector2Int>(1);
                edges[from] = list;
            }
            list.Add(to);
        }

        private static Vector2 CellCornerToWorld(Vector2Int corner, Vector2 origin, Vector2 cellSize)
        {
            return origin + Vector2.Scale(corner, cellSize);
        }
    }
}
