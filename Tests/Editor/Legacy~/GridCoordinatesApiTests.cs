using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridCoordinatesApiTests
    {
        [Test]
        public void WorldToCell_And_CellToWorld_RoundTripCorner()
        {
            var sys = new GridCoordinates(new Vector2(1f, 2f), new Vector2(2f, 4f));
            var cell = new Vector2Int(3, -1);
            Vector3 worldMin = sys.CellToWorld(cell);
            Assert.AreEqual(cell, sys.WorldToCell(worldMin + new Vector3(0.01f, 0.01f, 0f)));
        }

        [Test]
        public void GetCellCenterWorld_ReturnsCenter()
        {
            var sys = new GridCoordinates(Vector2.zero, Vector2.one);
            Assert.AreEqual(new Vector3(0.5f, 1.5f, 0f), sys.GetCellCenterWorld(new Vector2Int(0, 1)));
        }

        [Test]
        public void TryWorldToCell_RespectsBounds()
        {
            var sys = new GridCoordinates(
                Vector2.zero,
                Vector2.one,
                hasBounds: true,
                bounds: GridBounds.FromMinSize(Vector2Int.zero, new Vector2Int(2, 2)));

            Assert.IsTrue(sys.TryWorldToCell(new Vector3(0.5f, 0.5f, 0f), out var inside));
            Assert.AreEqual(new Vector2Int(0, 0), inside);

            Assert.IsFalse(sys.TryWorldToCell(new Vector3(2.5f, 0.5f, 0f), out var outside));
            Assert.AreEqual(new Vector2Int(2, 0), outside);
            Assert.IsFalse(sys.IsWithinBounds(outside));
        }

        [Test]
        public void InfiniteGrid_AllowsAnyCell()
        {
            var sys = new GridCoordinates(Vector2.zero, Vector2.one, hasBounds: false);
            Assert.IsTrue(sys.IsWithinBounds(new Vector2Int(9999, -9999)));
        }

        [Test]
        public void TryWorldToCell_Result_ContainsValidity()
        {
            var sys = new GridCoordinates(Vector2.zero, Vector2.one, true, GridBounds.FromMinSize(Vector2Int.zero, new Vector2Int(1, 1)));
            GridCoordinateResult ok = sys.TryWorldToCell(new Vector3(0.2f, 0.2f, 0f));
            GridCoordinateResult bad = sys.TryWorldToCell(new Vector3(1.2f, 0.2f, 0f));
            Assert.IsTrue(ok.HasCell);
            Assert.IsTrue(ok.IsWithinBounds);
            Assert.IsTrue(bad.HasCell);
            Assert.IsFalse(bad.IsWithinBounds);
        }

        [Test]
        public void ApplySettings_SyncsBoundsAndTransform()
        {
            var settings = new GridSettings
            {
                origin = new Vector2(1f, 2f),
                cellSizeX = 2f,
                cellSizeY = 3f,
                boundsMode = GridBoundsMode.Finite,
                minCell = new Vector2Int(-1, -1),
                sizeInCells = new Vector2Int(2, 2)
            };
            settings.Validate();

            var sys = new GridCoordinates(Vector2.zero, Vector2.one);
            sys.ApplySettings(settings);

            Assert.AreEqual(new Vector2(1f, 2f), sys.Origin);
            Assert.AreEqual(new Vector2(2f, 3f), sys.CellSize);
            Assert.IsTrue(sys.HasBounds);
            Assert.AreEqual(new Vector2Int(-1, -1), sys.Bounds.Min);
            Assert.AreEqual(new Vector2Int(1, 1), sys.Bounds.MaxExclusive);
        }
    }
}