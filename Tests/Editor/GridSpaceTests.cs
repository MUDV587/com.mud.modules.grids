using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridSpaceTests
    {
        private GameObject gridObject;

        [TearDown]
        public void TearDown()
        {
            if (gridObject != null)
                Object.DestroyImmediate(gridObject);
        }

        private Grid CreateGrid(GridLayout.CellLayout layout, Vector3 cellSize, Vector3 cellGap)
        {
            gridObject = new GameObject("GridSpaceTest");
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellLayout = layout;
            grid.cellSize = cellSize;
            grid.cellGap = cellGap;
            return grid;
        }

        [Test]
        public void WorldToGrid_MapsCellOrigins_Rectangle()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Rectangle, new Vector3(2f, 3f, 0f), new Vector3(0.5f, 0.25f, 0f));
            grid.transform.position = new Vector3(5f, -2f, 0f);
            grid.transform.rotation = Quaternion.Euler(0f, 0f, 30f);

            GridSpace space = GridSpace.From(grid);

            AssertCellOrigins(grid, space);
        }

        [Test]
        public void WorldToGrid_MapsCellOrigins_Isometric()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Isometric, new Vector3(1f, 2f, 0f), new Vector3(0.1f, 0.2f, 0f));
            grid.transform.position = new Vector3(-3f, 1f, 0f);

            GridSpace space = GridSpace.From(grid);

            AssertCellOrigins(grid, space);
        }

        [Test]
        public void WorldToGrid_MapsCellOrigins_Hexagon()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Hexagon, new Vector3(1.5f, 2f, 0f), new Vector3(0.1f, 0.1f, 0f));
            grid.transform.position = new Vector3(1f, 1f, 0f);
            grid.transform.rotation = Quaternion.Euler(10f, 20f, 5f);

            GridSpace space = GridSpace.From(grid);

            AssertCellOrigins(grid, space);
        }

        [Test]
        public void WorldToGrid_MapsCellOrigins_WithSwizzleAndScale()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Rectangle, new Vector3(2f, 1f, 0.5f), new Vector3(0.2f, 0.1f, 0f));
            grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
            grid.transform.localScale = new Vector3(2f, 3f, 4f);
            grid.transform.position = new Vector3(1f, 2f, 3f);
            grid.transform.rotation = Quaternion.Euler(15f, 25f, 35f);

            GridSpace space = GridSpace.From(grid);

            AssertCellOrigins(grid, space);
        }

        [Test]
        public void WorldToGrid_MapsCellOrigins_WithMirroredScale()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Rectangle, new Vector3(1.5f, 2f, 0f), Vector3.zero);
            grid.transform.localScale = new Vector3(-2f, 3f, 1f);
            grid.transform.position = new Vector3(1f, -1f, 0f);

            GridSpace space = GridSpace.From(grid);

            AssertCellOrigins(grid, space);
        }

        [Test]
        public void WorldToGrid_MatchesCellToWorld_ForAllLayoutsAndCellZ()
        {
            GridLayout.CellLayout[] layouts =
            {
                GridLayout.CellLayout.Rectangle,
                GridLayout.CellLayout.Isometric,
                GridLayout.CellLayout.IsometricZAsY,
                GridLayout.CellLayout.Hexagon
            };

            foreach (GridLayout.CellLayout layout in layouts)
            {
                Grid grid = CreateGrid(layout, new Vector3(1.5f, 2f, 0.5f), new Vector3(0.1f, 0.2f, 0f));
                foreach (int cellZ in new[] { 0, 1 })
                {
                    GridSpace space = GridSpace.From(grid, cellZ);
                    for (int i = -3; i <= 3; i++)
                    {
                        for (int j = -3; j <= 3; j++)
                        {
                            Vector3 world = grid.CellToWorld(new Vector3Int(i, j, cellZ));
                            Vector2 gridCoord = space.WorldToGrid(world);
                            // Hexagon cell positions are offset coordinates; GridSpace exposes the axial lattice.
                            float expectedX = layout == GridLayout.CellLayout.Hexagon
                                ? i - Mathf.FloorToInt(j / 2f)
                                : i;
                            Assert.AreEqual(expectedX, gridCoord.x, 0.0001f, $"{layout} z={cellZ} ({i},{j}) x");
                            Assert.AreEqual(j, gridCoord.y, 0.0001f, $"{layout} z={cellZ} ({i},{j}) y");
                        }
                    }
                }
                Object.DestroyImmediate(gridObject);
            }
        }

        [Test]
        public void From_WithCellZ_UsesThatLayer()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.IsometricZAsY, Vector3.one, Vector3.zero);

            GridSpace atZero = GridSpace.From(grid, 0);
            GridSpace atTwo = GridSpace.From(grid, 2);

            Assert.AreEqual(grid.CellToWorld(new Vector3Int(0, 0, 2)), atTwo.Origin);
            Assert.AreNotEqual(atZero.Origin, atTwo.Origin);
        }

        private static void AssertCellOrigins(Grid grid, GridSpace space)
        {
            Vector2Int[] cells =
            {
                Vector2Int.zero,
                new Vector2Int(1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(3, -2),
                new Vector2Int(-4, 5)
            };

            bool hex = grid.cellLayout == GridLayout.CellLayout.Hexagon;
            foreach (Vector2Int cell in cells)
            {
                Vector3 world = grid.CellToWorld(new Vector3Int(cell.x, cell.y, 0));
                Vector2 gridCoord = space.WorldToGrid(world);
                // Hexagon cells use Unity offset coordinates; the lattice basis is axial.
                float expectedX = hex ? cell.x - Mathf.FloorToInt(cell.y / 2f) : cell.x;
                Assert.AreEqual(expectedX, gridCoord.x, 0.0001f, $"cell {cell} x");
                Assert.AreEqual(cell.y, gridCoord.y, 0.0001f, $"cell {cell} y");
            }
        }

        [Test]
        public void Hexagon_AxialToOffset_MatchesUnityWorldToCell()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Hexagon, new Vector3(1.5f, 2f, 0f), new Vector3(0.1f, 0.2f, 0f));
            GridSpace space = GridSpace.From(grid);
            Vector2 centerOffset = space.WorldToGrid(grid.GetCellCenterWorld(Vector3Int.zero));

            for (int i = -4; i <= 4; i++)
            {
                for (int j = -4; j <= 4; j++)
                {
                    Vector3 center = grid.GetCellCenterWorld(new Vector3Int(i, j, 0));
                    Vector2 axial = space.WorldToGrid(center) - centerOffset;
                    Vector2Int offset = new Vector2Int(
                        Mathf.RoundToInt(axial.x) + Mathf.FloorToInt(Mathf.RoundToInt(axial.y) / 2f),
                        Mathf.RoundToInt(axial.y));
                    Assert.AreEqual(new Vector2Int(i, j), offset, $"center of cell ({i},{j})");
                    Assert.AreEqual(new Vector2Int(i, j), (Vector2Int)grid.WorldToCell(center), $"WorldToCell ({i},{j})");
                }
            }
        }

        [Test]
        public void GridToWorld_WorldToGrid_RoundTripsOnPlane()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Isometric, new Vector3(1f, 1f, 0f), Vector3.zero);
            GridSpace space = GridSpace.From(grid);

            Vector2[] gridPoints =
            {
                new Vector2(0.25f, 0.75f),
                new Vector2(-3.5f, 2.125f),
                new Vector2(10f, -4f)
            };

            foreach (Vector2 point in gridPoints)
            {
                Vector3 world = space.GridToWorld(point);
                Vector2 back = space.WorldToGrid(world);
                Assert.AreEqual(point.x, back.x, 0.0001f);
                Assert.AreEqual(point.y, back.y, 0.0001f);
            }
        }

        [Test]
        public void ProjectPoint_DropsOutOfPlaneComponent()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Rectangle, Vector3.one, Vector3.zero);
            GridSpace space = GridSpace.From(grid);

            Vector3 point = new Vector3(2f, 3f, 7f);
            Vector3 projected = space.ProjectPoint(point);

            Assert.AreEqual(0f, Vector3.Cross(projected - point, space.Normal).magnitude, 0.0001f);
            Assert.AreEqual(2f, projected.x, 0.0001f);
            Assert.AreEqual(3f, projected.y, 0.0001f);
        }

        [Test]
        public void TryIntersectRay_HitsPlane_AndRejectsParallelRay()
        {
            Grid grid = CreateGrid(GridLayout.CellLayout.Rectangle, Vector3.one, Vector3.zero);
            GridSpace space = GridSpace.From(grid);

            Ray hitRay = new Ray(new Vector3(2f, 3f, -10f), Vector3.forward);
            Assert.IsTrue(space.TryIntersectRay(hitRay, out Vector3 hit));
            Assert.AreEqual(new Vector3(2f, 3f, 0f), hit);

            Ray parallelRay = new Ray(new Vector3(0f, 0f, 1f), Vector3.right);
            Assert.IsFalse(space.TryIntersectRay(parallelRay, out _));

            Ray behindRay = new Ray(new Vector3(0f, 0f, -10f), Vector3.back);
            Assert.IsFalse(space.TryIntersectRay(behindRay, out _));
        }

        [Test]
        public void DegenerateBasis_IsNotValid()
        {
            GridSpace space = new GridSpace(Vector3.zero, new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f));
            Assert.IsFalse(space.IsValid);
        }
    }
}
