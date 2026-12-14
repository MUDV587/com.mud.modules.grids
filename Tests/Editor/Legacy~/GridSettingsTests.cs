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
                minimumCellPixelSize = 0f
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
        }

        [Test]
        public void Validate_ReplacesNaN()
        {
            var s = new GridSettings
            {
                cellSizeX = float.NaN,
                cellSizeY = float.PositiveInfinity,
                minorLineWidth = float.NaN,
                minimumCellPixelSize = float.NaN,
                minorFadeEnd = float.NaN
            };

            s.Validate();

            Assert.IsFalse(float.IsNaN(s.cellSizeX));
            Assert.IsFalse(float.IsNaN(s.cellSizeY));
            Assert.IsFalse(float.IsNaN(s.minorLineWidth));
            Assert.IsFalse(float.IsNaN(s.minimumCellPixelSize));
            Assert.IsFalse(float.IsNaN(s.minorFadeEnd));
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

        [Test]
        public void GetBounds_IsDefault_WhenInfinite()
        {
            var s = new GridSettings
            {
                boundsMode = GridBoundsMode.Infinite,
                minCell = new Vector2Int(1, 1),
                sizeInCells = new Vector2Int(4, 4)
            };
            s.Validate();

            Assert.AreEqual(default(GridBounds), s.GetBounds());
        }

        [Test]
        public void GetBounds_ReturnsRange_WhenFinite()
        {
            var s = new GridSettings
            {
                boundsMode = GridBoundsMode.Finite,
                minCell = new Vector2Int(-1, 2),
                sizeInCells = new Vector2Int(3, 4)
            };
            s.Validate();

            Assert.AreEqual(GridBounds.FromMinSize(new Vector2Int(-1, 2), new Vector2Int(3, 4)), s.GetBounds());
        }

        [Test]
        public void Clone_CopiesValuesIndependently()
        {
            var s = new GridSettings
            {
                origin = new Vector2(3f, 4f),
                cellSizeX = 2f,
                cellSizeY = 5f,
                boundsMode = GridBoundsMode.Finite,
                minCell = new Vector2Int(1, 2),
                sizeInCells = new Vector2Int(6, 7),
                majorLineEvery = 8,
                showMajor = false,
                minimumCellPixelSize = 9f
            };

            GridSettings c = s.Clone();
            c.origin = new Vector2(30f, 40f);
            c.minCell = new Vector2Int(10, 20);
            c.boundsMode = GridBoundsMode.Infinite;

            Assert.AreNotSame(s, c);
            Assert.AreEqual(new Vector2(3f, 4f), s.origin);
            Assert.AreEqual(new Vector2Int(1, 2), s.minCell);
            Assert.AreEqual(GridBoundsMode.Finite, s.boundsMode);
            Assert.AreEqual(new Vector2(2f, 5f), c.CellSize);
            Assert.AreEqual(8, c.majorLineEvery);
            Assert.IsFalse(c.showMajor);
            Assert.AreEqual(9f, c.minimumCellPixelSize);
        }
    }
}