using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridBoundsTests
    {
        [Test]
        public void Contains_UsesHalfOpenInterval()
        {
            var b = new GridBounds(new Vector2Int(0, 0), new Vector2Int(2, 3));
            Assert.IsTrue(b.Contains(new Vector2Int(0, 0)));
            Assert.IsTrue(b.Contains(new Vector2Int(1, 2)));
            Assert.IsFalse(b.Contains(new Vector2Int(2, 0)));
            Assert.IsFalse(b.Contains(new Vector2Int(0, 3)));
            Assert.IsFalse(b.Contains(new Vector2Int(-1, 0)));
        }

        [Test]
        public void FromMinSize_CreatesExpectedBounds()
        {
            var b = GridBounds.FromMinSize(new Vector2Int(-1, 2), new Vector2Int(4, 5));
            Assert.AreEqual(new Vector2Int(-1, 2), b.Min);
            Assert.AreEqual(new Vector2Int(3, 7), b.MaxExclusive);
            Assert.AreEqual(new Vector2Int(4, 5), b.Size);
        }

        [Test]
        public void Clamp_ClampsToInclusiveMax()
        {
            var b = GridBounds.FromMinSize(new Vector2Int(0, 0), new Vector2Int(2, 2));
            Assert.AreEqual(new Vector2Int(1, 1), b.Clamp(new Vector2Int(5, 5)));
            Assert.AreEqual(new Vector2Int(0, 0), b.Clamp(new Vector2Int(-3, -1)));
        }
    }
}