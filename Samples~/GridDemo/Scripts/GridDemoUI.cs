using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MUD.Modules.Grids.Samples
{
    public sealed class GridDemoUI
    {
        private readonly Text titleText;
        private readonly Text bodyText;
        private readonly StringBuilder sb = new StringBuilder(512);

        public GridDemoUI(string title, Vector2 panelSize)
        {
            Font font = GetBuiltinFont();

            GameObject canvasGo = new GameObject("GridDemoCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject panelGo = CreateUIObject("Panel", canvasGo.transform);
            Image panelImage = panelGo.AddComponent<Image>();
            panelImage.color = GridDemoTheme.PanelBackground;
            RectTransform panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(16f, -16f);
            panelRect.sizeDelta = panelSize;

            VerticalLayoutGroup layout = panelGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            titleText = CreateText("Title", panelGo.transform, font, 20, FontStyle.Bold, GridDemoTheme.Accent);
            bodyText = CreateText("Body", panelGo.transform, font, 14, FontStyle.Normal, GridDemoTheme.Text);
            titleText.text = title;

            // Small spacer
            GameObject spacer = CreateUIObject("Spacer", panelGo.transform);
            LayoutElement le = spacer.AddComponent<LayoutElement>();
            le.minHeight = 4f;
            le.preferredHeight = 4f;
            spacer.transform.SetSiblingIndex(1);
        }

        public void Begin()
        {
            sb.Clear();
        }

        public void Line(string text)
        {
            Line(text, GridDemoTheme.Text, false);
        }

        public void Line(string text, Color color, bool bold = false)
        {
            string hex = ColorUtility.ToHtmlStringRGBA(color);
            if (bold)
                sb.Append("<b>");
            sb.Append("<color=#").Append(hex).Append('>').Append(text).Append("</color>");
            if (bold)
                sb.Append("</b>");
            sb.Append('\n');
        }

        public void Space(float pixels = 6f)
        {
            // Approximate spacing with a blank line; UGUI Text handles \n.
            sb.Append("<size=").Append(Mathf.RoundToInt(pixels)).Append("> </size>\n");
        }

        public void Flush()
        {
            bodyText.text = sb.ToString();
        }

        private static Text CreateText(string name, Transform parent, Font font, int fontSize, FontStyle style, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            return text;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.localScale = Vector3.one;
            return go;
        }

        private static Font GetBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }
    }
}