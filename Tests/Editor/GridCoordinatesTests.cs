using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
#pragma warning disable CS0618
    public class GridCoordinatesTests
    {
        private static GridCoordinates Create(float cellX = 1f, float cellY = 1f, Vector2? origin = null, GridBoundsMode mode = GridBoundsMode.Infinite)
        {
            var s = new GridSettings
            {
                cellSizeX = cellX,
                cellSizeY = cellY,
                origin = origin ?? Vector2.zero,
                boundsMode = mode,
                minCell = new Vector2Int(-2, -2),
                sizeInCells = new Vector2Int(4, 4)
            };
            s.Validate();
            return new GridCoordinates(s);
        }

        [Test]
        public void WorldToCell_UsesFloor()
        {
            var c = Create();
            Assert.AreEqual(new Vector2Int(0, 0), c.WorldToCell(new Vector3(0.1f, 0.9f, 0f)));
            Assert.AreEqual(new Vector2Int(-1, -1), c.WorldToCell(new Vector3(-0.1f, -0.01f, 0f)));
        }

        [Test]
        public void CellToWorldCenter_ReturnsCenter()
        {
            var c = Create(2f, 4f, new Vector2(1f, 2f));
            Assert.AreEqual(new Vector3(2f, 4f, 0f), c.CellToWorldCenter(new Vector2Int(0, 0)));
        }

        [Test]
        public void WorldToCellClamped_ClampsInFinite()
        {
            var c = Create(mode: GridBoundsMode.Finite);
            var clamped = c.WorldToCellClamped(new Vector3(100f, -100f, 0f));
            Assert.AreEqual(new Vector2Int(1, -2), clamped);
        }

        [Test]
        public void WorldToCellClamped_InfiniteDoesNotClamp()
        {
            var c = Create(mode: GridBoundsMode.Infinite);
            var cell = c.WorldToCellClamped(new Vector3(100f, -100f, 0f));
            Assert.AreEqual(new Vector2Int(100, -100), cell);
        }

        [Test]
        public void CellsToWorldBounds_IsOrderIndependent()
        {
            var c = Create(1f, 1f);
            Bounds a = c.CellsToWorldBounds(new Vector2Int(0, 0), new Vector2Int(2, 1));
            Bounds b = c.CellsToWorldBounds(new Vector2Int(2, 1), new Vector2Int(0, 0));
            Assert.AreEqual(a.center, b.center);
            Assert.AreEqual(a.size, b.size);
        }
    }
#pragma warning restore CS0618
}