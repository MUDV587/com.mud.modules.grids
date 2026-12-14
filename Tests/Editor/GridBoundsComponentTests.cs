using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridBoundsComponentTests
    {
        private GameObject go;
        private GridBounds limiter;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("GridBoundsTest");
            limiter = go.AddComponent<GridBounds>();
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null)
                Object.DestroyImmediate(go);
        }

        [Test]
        public void Contains_UsesHalfOpenRange()
        {
            limiter.MinCell = new Vector2Int(-2, 3);
            limiter.SizeInCells = new Vector2Int(4, 2);

            Assert.AreEqual(new Vector2Int(2, 5), limiter.MaxCellExclusive);
            Assert.IsTrue(limiter.Contains(new Vector2Int(-2, 3)));
            Assert.IsTrue(limiter.Contains(new Vector2Int(1, 4)));
            Assert.IsFalse(limiter.Contains(new Vector2Int(2, 4)));
            Assert.IsFalse(limiter.Contains(new Vector2Int(0, 5)));
            Assert.IsFalse(limiter.Contains(new Vector2Int(-3, 3)));
        }

        [Test]
        public void Clamp_ClampsToInclusiveRange()
        {
            limiter.MinCell = new Vector2Int(0, 0);
            limiter.SizeInCells = new Vector2Int(3, 5);

            Assert.AreEqual(new Vector2Int(0, 0), limiter.Clamp(new Vector2Int(-10, -10)));
            Assert.AreEqual(new Vector2Int(2, 4), limiter.Clamp(new Vector2Int(100, 100)));
            Assert.AreEqual(new Vector2Int(1, 2), limiter.Clamp(new Vector2Int(1, 2)));
        }

        [Test]
        public void SizeInCells_IsAtLeastOne()
        {
            limiter.SizeInCells = new Vector2Int(0, -5);
            Assert.AreEqual(new Vector2Int(1, 1), limiter.SizeInCells);
        }
    }
}
