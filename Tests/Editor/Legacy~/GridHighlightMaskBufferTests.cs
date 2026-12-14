using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridHighlightMaskBufferTests
    {
        [Test]
        public void CopyMaskRows_ShiftsRight()
        {
            byte[] source = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
            byte[] destination = new byte[12];

            bool copied = GridHighlightMaskBuffer.TryCopyMaskRows(
                source, destination, 4, 3, 1, 1, 0,
                out int xMin, out int yMin, out int xMax, out int yMax);

            Assert.IsTrue(copied);
            Assert.AreEqual(1, xMin);
            Assert.AreEqual(0, yMin);
            Assert.AreEqual(4, xMax);
            Assert.AreEqual(3, yMax);
            CollectionAssert.AreEqual(new byte[] { 0, 1, 2, 3, 0, 5, 6, 7, 0, 9, 10, 11 }, destination);
        }

        [Test]
        public void CopyMaskRows_ShiftsLeft()
        {
            byte[] source = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
            byte[] destination = new byte[12];

            bool copied = GridHighlightMaskBuffer.TryCopyMaskRows(
                source, destination, 4, 3, 1, -1, 0,
                out int xMin, out int _, out int xMax, out int _);

            Assert.IsTrue(copied);
            Assert.AreEqual(0, xMin);
            Assert.AreEqual(3, xMax);
            CollectionAssert.AreEqual(new byte[] { 2, 3, 4, 0, 6, 7, 8, 0, 10, 11, 12, 0 }, destination);
        }

        [Test]
        public void CopyMaskRows_ShiftsUp()
        {
            byte[] source = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
            byte[] destination = new byte[12];

            bool copied = GridHighlightMaskBuffer.TryCopyMaskRows(
                source, destination, 4, 3, 1, 0, 1,
                out int _, out int yMin, out int _, out int yMax);

            Assert.IsTrue(copied);
            Assert.AreEqual(1, yMin);
            Assert.AreEqual(3, yMax);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 }, destination);
        }

        [Test]
        public void CopyMaskRows_NoOverlap_ReturnsFalse()
        {
            byte[] source = new byte[12];
            byte[] destination = new byte[12];

            bool copied = GridHighlightMaskBuffer.TryCopyMaskRows(
                source, destination, 4, 3, 1, 4, 0,
                out int _, out int _, out int _, out int _);

            Assert.IsFalse(copied);
        }

        [Test]
        public void CopyMaskRows_RespectsBytesPerPixel()
        {
            byte[] source =
            {
                1, 2, 3, 4, 5, 6, 7, 8,
                9, 10, 11, 12, 13, 14, 15, 16
            };
            byte[] destination = new byte[16];

            bool copied = GridHighlightMaskBuffer.TryCopyMaskRows(
                source, destination, 2, 2, 4, 1, 0,
                out int xMin, out int _, out int xMax, out int _);

            Assert.IsTrue(copied);
            Assert.AreEqual(1, xMin);
            Assert.AreEqual(2, xMax);
            CollectionAssert.AreEqual(
                new byte[] { 0, 0, 0, 0, 1, 2, 3, 4, 0, 0, 0, 0, 9, 10, 11, 12 },
                destination);
        }

        [Test]
        public void ClampMaskSize_ShrinksAroundCenter()
        {
            Vector2Int origin = new Vector2Int(10, 10);
            int width = 100;
            int height = 50;

            bool clamped = GridHighlightMaskWindowCalculator.ClampMaskSize(ref origin, ref width, ref height, 16);

            Assert.IsTrue(clamped);
            Assert.AreEqual(16, width);
            Assert.AreEqual(16, height);
            Assert.AreEqual(new Vector2Int(52, 27), origin);
        }

        [Test]
        public void ClampMaskSize_LeavesSmallWindowUntouched()
        {
            Vector2Int origin = new Vector2Int(3, 4);
            int width = 10;
            int height = 8;

            bool clamped = GridHighlightMaskWindowCalculator.ClampMaskSize(ref origin, ref width, ref height, 16);

            Assert.IsFalse(clamped);
            Assert.AreEqual(new Vector2Int(3, 4), origin);
            Assert.AreEqual(10, width);
            Assert.AreEqual(8, height);
        }
    }
}
