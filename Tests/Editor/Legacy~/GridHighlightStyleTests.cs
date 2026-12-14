using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridHighlightStyleTests
    {
        [Test]
        public void Clone_CopiesAllFields()
        {
            var s = new GridHighlightStyle
            {
                fillEnabled = false,
                fillColor = Color.red,
                outlineEnabled = false,
                outlineColor = Color.green,
                outlineWidth = 3f,
                outlineRenderMode = GridHighlightOutlineRenderMode.Sdf,
                outlineCornerStyle = GridHighlightOutlineCornerStyle.Chamfer,
                outlineCornerRadius = 4f,
                outlineDashEnabled = true,
                outlineDashLength = 8f,
                outlineDashGap = 3f,
                outlineDashOffset = 1.5f,
                outlineDashAnimate = true,
                outlineDashSpeed = 20f,
                outlineDashClockwise = false,
                opacity = 0.5f
            };

            var c = s.Clone();
            Assert.AreNotSame(s, c);
            Assert.AreEqual(s.fillEnabled, c.fillEnabled);
            Assert.AreEqual(s.fillColor, c.fillColor);
            Assert.AreEqual(s.outlineEnabled, c.outlineEnabled);
            Assert.AreEqual(s.outlineColor, c.outlineColor);
            Assert.AreEqual(s.outlineWidth, c.outlineWidth);
            Assert.AreEqual(s.outlineRenderMode, c.outlineRenderMode);
            Assert.AreEqual(s.outlineCornerStyle, c.outlineCornerStyle);
            Assert.AreEqual(s.outlineCornerRadius, c.outlineCornerRadius);
            Assert.AreEqual(s.outlineDashEnabled, c.outlineDashEnabled);
            Assert.AreEqual(s.outlineDashLength, c.outlineDashLength);
            Assert.AreEqual(s.outlineDashGap, c.outlineDashGap);
            Assert.AreEqual(s.outlineDashOffset, c.outlineDashOffset);
            Assert.AreEqual(s.outlineDashAnimate, c.outlineDashAnimate);
            Assert.AreEqual(s.outlineDashSpeed, c.outlineDashSpeed);
            Assert.AreEqual(s.outlineDashClockwise, c.outlineDashClockwise);
            Assert.AreEqual(s.opacity, c.opacity);
        }

        [Test]
        public void GetFillColor_AppliesOpacity()
        {
            var s = new GridHighlightStyle
            {
                fillColor = new Color(1f, 1f, 1f, 0.8f),
                opacity = 0.5f
            };
            Assert.AreEqual(0.4f, s.GetFillColor().a, 0.0001f);
        }

        [Test]
        public void Validate_Clamps()
        {
            var s = new GridHighlightStyle { outlineWidth = -1f, opacity = 5f, outlineDashLength = 0f, outlineDashGap = -2f };
            s.Validate();
            Assert.GreaterOrEqual(s.outlineWidth, 0f);
            Assert.GreaterOrEqual(s.outlineDashLength, 0.1f);
            Assert.GreaterOrEqual(s.outlineDashGap, 0.1f);
            Assert.AreEqual(1f, s.opacity);
        }

        [Test]
        public void Validate_ReplacesNaN()
        {
            var s = new GridHighlightStyle
            {
                outlineWidth = float.NaN,
                outlineCornerRadius = float.NaN,
                outlineDashLength = float.NaN,
                outlineDashGap = float.NaN,
                opacity = float.NaN
            };
            s.Validate();
            Assert.IsFalse(float.IsNaN(s.outlineWidth));
            Assert.IsFalse(float.IsNaN(s.outlineCornerRadius));
            Assert.IsFalse(float.IsNaN(s.outlineDashLength));
            Assert.IsFalse(float.IsNaN(s.outlineDashGap));
            Assert.IsFalse(float.IsNaN(s.opacity));
        }
    }
}