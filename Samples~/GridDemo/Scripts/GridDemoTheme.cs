using UnityEngine;

namespace MUD.Modules.Grids.Samples
{
    internal static class GridDemoTheme
    {
        // Slate + Grass (light technical doc)
        public static readonly Color Background = Hex("#FCFCFD");      // Slate 1
        public static readonly Color PanelBackground = Hex("#F9F9FB"); // Slate 2
        public static readonly Color PanelSubtle = Hex("#F1F3F5");    // Slate 3
        public static readonly Color BorderSubtle = Hex("#ECEEF0");    // Slate 4
        public static readonly Color Border = Hex("#DFE3E6");          // Slate 6
        public static readonly Color Text = Hex("#11181C");            // Slate 12
        public static readonly Color TextMuted = Hex("#687076");       // Slate 11
        public static readonly Color Accent = Hex("#46A758");          // Grass 9
        public static readonly Color AccentText = Hex("#2A7E3B");      // Grass 11
        public static readonly Color AccentSoft = Hex("#E9F6E9");      // Grass 3

        // Grid
        public static readonly Color MinorLine = new Color(0.42f, 0.50f, 0.45f, 0.20f);
        public static readonly Color MajorLine = new Color(0.27f, 0.46f, 0.32f, 0.45f);
        public static readonly Color Boundary = new Color(0.16f, 0.49f, 0.23f, 0.95f);

        // Highlights
        public static readonly Color HoverFill = new Color(0.27f, 0.65f, 0.35f, 0.10f);
        public static readonly Color HoverOutline = new Color(0.27f, 0.65f, 0.35f, 0.90f);

        public static readonly Color SelectionFill = new Color(0.27f, 0.65f, 0.35f, 0.20f);
        public static readonly Color SelectionOutline = new Color(0.16f, 0.49f, 0.23f, 0.98f);

        public static readonly Color AreaFill = new Color(0.91f, 0.96f, 0.91f, 0.75f);
        public static readonly Color AreaOutline = new Color(0.27f, 0.65f, 0.35f, 0.95f);

        public static readonly Color StaticFill = new Color(0.58f, 0.72f, 0.61f, 0.16f);
        public static readonly Color StaticOutline = new Color(0.35f, 0.55f, 0.39f, 0.85f);

        private static Color Hex(string hex)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return Color.magenta;
        }
    }
}