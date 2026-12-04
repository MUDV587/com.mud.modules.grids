
using System;
using UnityEngine;

namespace MUD.Modules.Grids
{
    [Serializable]
    public sealed class GridHighlightStyle
    {
        [Header("Fill")]
        public bool fillEnabled = true;
        public Color fillColor = new Color(0.2f, 0.65f, 1f, 0.25f);

        [Header("Outline")]
        public bool outlineEnabled = true;
        public Color outlineColor = new Color(0.2f, 0.65f, 1f, 1f);

        [Tooltip("Outline width in screen pixels.")]
        [Min(0f)]
        public float outlineWidth = 2f;

        [Tooltip("Outline rendering mode: MaskLocal (fast), Sdf (smooth edge), GeometryArcLength (arc-length dash, best for dashed outlines).")]
        public GridHighlightOutlineRenderMode outlineRenderMode = GridHighlightOutlineRenderMode.MaskLocal;

        [Tooltip("Corner style for SDF outline mode. Ignored by MaskLocal/Arc.")]
        public GridHighlightOutlineCornerStyle outlineCornerStyle = GridHighlightOutlineCornerStyle.Round;

        [Tooltip("Corner radius in screen pixels for SDF Round/Chamfer. 0 = auto (uses outline width). Larger values make corners rounder/chamfered; clamped by outline width.")]
        [Min(0f)]
        public float outlineCornerRadius = 0f;

        [Header("Outline Dash")]
        public bool outlineDashEnabled = false;
        [Min(0.1f)] public float outlineDashLength = 6f;
        [Min(0.1f)] public float outlineDashGap = 4f;
        public float outlineDashOffset = 0f;
        public bool outlineDashAnimate = false;
        public float outlineDashSpeed = 12f;
        public bool outlineDashClockwise = true;

        [Header("Rendering")]
        [Range(0f, 1f)]
        public float opacity = 1f;

        public GridHighlightStyle Clone()
        {
            return new GridHighlightStyle
            {
                fillEnabled = fillEnabled,
                fillColor = fillColor,
                outlineEnabled = outlineEnabled,
                outlineColor = outlineColor,
                outlineWidth = outlineWidth,
                outlineRenderMode = outlineRenderMode,
                outlineCornerStyle = outlineCornerStyle,
                outlineCornerRadius = outlineCornerRadius,
                outlineDashEnabled = outlineDashEnabled,
                outlineDashLength = outlineDashLength,
                outlineDashGap = outlineDashGap,
                outlineDashOffset = outlineDashOffset,
                outlineDashAnimate = outlineDashAnimate,
                outlineDashSpeed = outlineDashSpeed,
                outlineDashClockwise = outlineDashClockwise,
                opacity = opacity
            };
        }

        public Color GetFillColor()
        {
            Color color = fillColor;
            color.a *= opacity;
            return color;
        }

        public Color GetOutlineColor()
        {
            Color color = outlineColor;
            color.a *= opacity;
            return color;
        }

        public void Validate()
        {
            outlineWidth = Mathf.Max(0f, outlineWidth);
            outlineCornerRadius = Mathf.Max(0f, outlineCornerRadius);
            outlineDashLength = Mathf.Max(0.1f, outlineDashLength);
            outlineDashGap = Mathf.Max(0.1f, outlineDashGap);
            opacity = Mathf.Clamp01(opacity);
        }
    }
}
