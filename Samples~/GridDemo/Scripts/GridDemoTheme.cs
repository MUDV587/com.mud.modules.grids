using UnityEngine;

namespace MUD.Modules.Grids.Samples
{
    internal static class GridDemoTheme
    {
        // Background / camera
        public static readonly Color Background = new Color(0.91f, 0.93f, 0.90f, 1f);      // warm mist
        public static readonly Color PanelBackground = new Color(0.96f, 0.97f, 0.95f, 0.92f);
        public static readonly Color PanelBorder = new Color(0.55f, 0.62f, 0.56f, 0.55f);
        public static readonly Color Text = new Color(0.20f, 0.24f, 0.22f, 1f);
        public static readonly Color TextMuted = new Color(0.35f, 0.42f, 0.38f, 1f);
        public static readonly Color Accent = new Color(0.24f, 0.56f, 0.42f, 1f);

        // Grid
        public static readonly Color MinorLine = new Color(0.55f, 0.63f, 0.58f, 0.28f);
        public static readonly Color MajorLine = new Color(0.36f, 0.48f, 0.41f, 0.55f);
        public static readonly Color Boundary = new Color(0.18f, 0.38f, 0.28f, 0.95f);

        // Highlights
        public static readonly Color HoverFill = new Color(0.35f, 0.72f, 0.78f, 0.16f);
        public static readonly Color HoverOutline = new Color(0.20f, 0.58f, 0.66f, 0.95f);

        public static readonly Color SelectionFill = new Color(0.42f, 0.76f, 0.50f, 0.22f);
        public static readonly Color SelectionOutline = new Color(0.22f, 0.58f, 0.33f, 0.98f);

        public static readonly Color AreaFill = new Color(0.95f, 0.74f, 0.45f, 0.20f);
        public static readonly Color AreaOutline = new Color(0.82f, 0.56f, 0.24f, 0.98f);

        public static readonly Color StaticFill = new Color(0.62f, 0.78f, 0.60f, 0.18f);
        public static readonly Color StaticOutline = new Color(0.38f, 0.60f, 0.40f, 0.85f);
    }
}
