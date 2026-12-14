using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridHighlightContourBuilderTests
    {
        [Test]
        public void Build_SingleCell_ProducesClosedContour()
        {
            var cells = new HashSet<Vector2Int> { new Vector2Int(0, 0) };
            var contours = new List<GridHighlightContourBuilder.Contour>();

            GridHighlightContourBuilder.Build(cells, Vector2.zero, Vector2.one, contours);

            Assert.AreEqual(1, contours.Count);
            Assert.AreEqual(4, contours[0].Points.Count);
            Assert.AreEqual(4f, contours[0].TotalLength, 0.001f);
        }

        [Test]
        public void Build_AdjacentCells_MergeIntoSingleContour()
        {
            var cells = new HashSet<Vector2Int>
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0)
            };
            var contours = new List<GridHighlightContourBuilder.Contour>();

            GridHighlightContourBuilder.Build(cells, Vector2.zero, Vector2.one, contours);

            Assert.AreEqual(1, contours.Count);
            Assert.AreEqual(6, contours[0].Points.Count);
            Assert.AreEqual(6f, contours[0].TotalLength, 0.001f);
        }

        [Test]
        public void Build_DisconnectedCells_ProduceMultipleContours()
        {
            var cells = new HashSet<Vector2Int>
            {
                new Vector2Int(0, 0),
                new Vector2Int(2, 0)
            };
            var contours = new List<GridHighlightContourBuilder.Contour>();

            GridHighlightContourBuilder.Build(cells, Vector2.zero, Vector2.one, contours);

            Assert.AreEqual(2, contours.Count);
        }

        [Test]
        public void Build_UsesOriginAndCellSize()
        {
            var cells = new HashSet<Vector2Int> { new Vector2Int(1, 2) };
            var contours = new List<GridHighlightContourBuilder.Contour>();

            GridHighlightContourBuilder.Build(cells, new Vector2(10f, 5f), new Vector2(2f, 3f), contours);

            Assert.AreEqual(1, contours.Count);
            // Cell (1,2) min corner in world: origin + cell*size = (12,11), max corner (14,14)
            bool hasMin = false;
            bool hasMax = false;
            for (int i = 0; i < contours[0].Points.Count; i++)
            {
                Vector2 p = contours[0].Points[i].Position;
                if (Vector2.Distance(p, new Vector2(12f, 11f)) < 0.001f) hasMin = true;
                if (Vector2.Distance(p, new Vector2(14f, 14f)) < 0.001f) hasMax = true;
            }
            Assert.IsTrue(hasMin);
            Assert.IsTrue(hasMax);
            Assert.AreEqual(10f, contours[0].TotalLength, 0.001f); // perimeter 2*(2+3)=10
        }
        [Test]
        public void GetContourEdgeIndex_MatchesLinearScan()
        {
            var contour = new GridHighlightContourBuilder.Contour();
            contour.Points.Add(new GridHighlightContourBuilder.ContourPoint { Position = Vector2.zero, ArcLength = 0f });
            contour.Points.Add(new GridHighlightContourBuilder.ContourPoint { Position = Vector2.one, ArcLength = 1.5f });
            contour.Points.Add(new GridHighlightContourBuilder.ContourPoint { Position = Vector2.up, ArcLength = 4f });
            contour.Points.Add(new GridHighlightContourBuilder.ContourPoint { Position = Vector2.right, ArcLength = 4.2f });
            contour.TotalLength = 10f;

            for (float arc = -1f; arc <= 11f; arc += 0.05f)
            {
                Assert.AreEqual(LinearReference(contour, arc), GridHighlightOutlineMeshBuilder.GetContourEdgeIndex(contour, arc), $"arc={arc}");
            }
        }

        private static int LinearReference(GridHighlightContourBuilder.Contour contour, float arc)
        {
            int n = contour.Points.Count;
            for (int i = 0; i < n; i++)
            {
                float a1 = (i == n - 1) ? contour.TotalLength : contour.Points[i + 1].ArcLength;
                if (arc < a1 || i == n - 1)
                    return i;
            }
            return n - 1;
        }
    }
}
