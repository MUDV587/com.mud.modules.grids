using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridHighlightLayerTests
    {
        [Test]
        public void AddRemoveContains_Works()
        {
            var layer = new GridHighlightLayer("test", new GridHighlightStyle());
            var cell = new Vector2Int(1, 2);

            Assert.IsFalse(layer.Contains(cell));
            Assert.IsTrue(layer.AddCell(cell));
            Assert.IsTrue(layer.Contains(cell));
            Assert.IsFalse(layer.AddCell(cell));
            Assert.IsTrue(layer.RemoveCell(cell));
            Assert.IsFalse(layer.RemoveCell(cell));
        }

        [Test]
        public void Clear_RemovesAll()
        {
            var layer = new GridHighlightLayer("test", null);
            layer.AddCell(Vector2Int.zero);
            layer.AddCell(Vector2Int.one);
            layer.Clear();
            Assert.AreEqual(0, layer.CellCount);
        }

        [Test]
        public void Style_IsCloned()
        {
            var style = new GridHighlightStyle { fillColor = Color.red };
            var layer = new GridHighlightLayer("test", style);
            style.fillColor = Color.blue;

            Assert.AreEqual(Color.red, layer.Style.fillColor);
        }

        [Test]
        public void SetStyle_ClonesAndValidates()
        {
            var layer = new GridHighlightLayer("test", null);
            layer.SetStyle(new GridHighlightStyle { outlineWidth = -5f, opacity = 2f });
            Assert.GreaterOrEqual(layer.Style.outlineWidth, 0f);
            Assert.LessOrEqual(layer.Style.opacity, 1f);
        }
    }
}