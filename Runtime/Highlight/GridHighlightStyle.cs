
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
            outlineDashLength = Mathf.Max(0.1f, outlineDashLength);
            outlineDashGap = Mathf.Max(0.1f, outlineDashGap);
            opacity = Mathf.Clamp01(opacity);
        }
    }
}
