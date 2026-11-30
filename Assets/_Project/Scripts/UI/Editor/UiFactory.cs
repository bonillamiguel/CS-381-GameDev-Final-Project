using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI.EditorTools
{
    /// <summary>
    /// Builds UGUI objects from code for the playtest scene builder: canvases, panels, labels, buttons, bars.
    /// Everything is styled from the UiTheme asset (Data/UI/UiTheme.asset).
    /// </summary>
    public static class UiFactory
    {
        public const string ThemePath = "Assets/_Project/Data/UI/UiTheme.asset";
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        private static Font builtinFont;

        public static UiTheme Theme() => EditorAssetUtil.LoadOrCreate<UiTheme>(ThemePath);

        private static Font BuiltinFont()
        {
            if (builtinFont == null)
                builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtinFont;
        }

        /// <summary>A screen-space canvas that scales with 1920x1080, with the OS font applier.</summary>
        public static Canvas Canvas(string name, int sortingOrder, UiTheme theme)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var fonts = go.AddComponent<UiFontApplier>();
            EditorAssetUtil.Set(fonts, ("theme", theme));
            return canvas;
        }

        /// <summary>An EventSystem using the Input System UI module (the project uses the new Input System only).</summary>
        public static EventSystem EventSystem()
        {
            var go = new GameObject("EventSystem");
            var system = go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            return system;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
                                         Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Stretches to fill the parent, with an inset in pixels.</summary>
        public static RectTransform Fill(Transform parent, string name, float inset = 0f)
        {
            RectTransform rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Image(RectTransform rt, Color color, bool raycast = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static Text Label(RectTransform rt, string text, int size, Color color, TextAnchor alignment,
                                 FontStyle style = FontStyle.Normal)
        {
            var label = rt.gameObject.AddComponent<Text>();
            label.font = BuiltinFont();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>A label stretched over a new child of the parent.</summary>
        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor alignment,
                                 float inset = 0f, FontStyle style = FontStyle.Normal) =>
            Label(Fill(parent, name, inset), text, size, color, alignment, style);

        /// <summary>A flat button (themed panel colours) with a label child. Returns the Button; label via GetComponentInChildren.</summary>
        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position,
                                    Vector2 size, UiTheme theme, int fontSize = 0, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rt = Rect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), position, size);
            Image background = Image(rt, Color.white, raycast: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = theme.panel;
            colors.highlightedColor = theme.panelHover;
            colors.selectedColor = theme.panelHover;
            colors.pressedColor = theme.keyword;
            colors.disabledColor = new Color(theme.panel.r, theme.panel.g, theme.panel.b, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            Label(rt, "Label", label, fontSize > 0 ? fontSize : theme.bodySize, theme.text, alignment, inset: 16f);
            return button;
        }

        /// <summary>A bar: dark back + coloured fill whose right anchor HudController moves. Returns the fill.</summary>
        public static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
                                        Vector2 size, Color fillColor, Color backColor)
        {
            RectTransform back = Rect(parent, name, anchor, anchor, pivot, position, size);
            Image(back, backColor);
            RectTransform fill = Fill(back, "Fill", 3f);
            fill.anchorMax = new Vector2(1f, 1f);
            Image(fill, fillColor);
            return fill;
        }

        public static void MarkDirty(Object o) => EditorUtility.SetDirty(o);
    }
}
