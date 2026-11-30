using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridSettingsTests
    {
        [Test]
        public void Validate_ClampsInvalidValues()
        {
            var s = new GridSettings
            {
                cellSizeX = 0f,
                cellSizeY = -1f,
                sizeInCells = new Vector2Int(0, -5),
                majorLineEvery = 0,
                minorLineWidth = 0f,
                majorLineWidth = -1f,
                boundaryLineWidth = 0f,
                minimumCellPixelSize = 0f,
                maximumCellPixelSize = 0f
            };

            s.Validate();

            Assert.Greater(s.cellSizeX, 0f);
            Assert.Greater(s.cellSizeY, 0f);
            Assert.GreaterOrEqual(s.sizeInCells.x, 1);
            Assert.GreaterOrEqual(s.sizeInCells.y, 1);
            Assert.GreaterOrEqual(s.majorLineEvery, 1);
            Assert.Greater(s.minorLineWidth, 0f);
            Assert.Greater(s.majorLineWidth, 0f);
            Assert.Greater(s.boundaryLineWidth, 0f);
            Assert.Greater(s.minimumCellPixelSize, 0f);
            Assert.GreaterOrEqual(s.maximumCellPixelSize, s.minimumCellPixelSize);
        }

        [Test]
        public void CalculatedProperties_ReflectFields()
        {
            var s = new GridSettings
            {
                cellSizeX = 2f,
                cellSizeY = 3f,
                origin = new Vector2(1f, -2f),
                minCell = new Vector2Int(-1, 2),
                sizeInCells = new Vector2Int(4, 5)
            };
            s.Validate();

            Assert.AreEqual(new Vector2(2f, 3f), s.CellSize);
            Assert.AreEqual(new Vector2Int(3, 7), s.MaxCellExclusive);
            Assert.AreEqual(new Vector2(-1f, 4f), s.WorldMin);
            Assert.AreEqual(new Vector2(7f, 19f), s.WorldMax);
        }

        [Test]
        public void IsInsideBounds_InfiniteAlwaysTrue()
        {
            var s = new GridSettings { boundsMode = GridBoundsMode.Infinite };
            Assert.IsTrue(s.IsInsideBounds(new Vector2Int(int.MinValue / 2, int.MaxValue / 2)));
        }

        [Test]
        public void IsInsideBounds_FiniteRespectsRange()
        {
            var s = new GridSettings
            {
                boundsMode = GridBoundsMode.Finite,
                minCell = new Vector2Int(0, 0),
                sizeInCells = new Vector2Int(2, 2)
            };
            s.Validate();

            Assert.IsTrue(s.IsInsideBounds(new Vector2Int(0, 0)));
            Assert.IsTrue(s.IsInsideBounds(new Vector2Int(1, 1)));
            Assert.IsFalse(s.IsInsideBounds(new Vector2Int(2, 0)));
            Assert.IsFalse(s.IsInsideBounds(new Vector2Int(-1, 0)));
        }
    }
}