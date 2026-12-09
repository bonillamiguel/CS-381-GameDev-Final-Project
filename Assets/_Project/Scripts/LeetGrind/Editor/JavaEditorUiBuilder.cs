using Game.Tools.EditorTools;
using Game.UI;
using Game.UI.EditorTools;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.LeetGrind.EditorTools
{
    /// <summary>
    /// Builds the Java editor screen (JavaEditorScreen) into the open scene, for Build Playable Scenes. Layout numbers are
    /// 1920x1080 reference pixels; colours and fonts come from the UiTheme. The code box and its line numbers are TMP
    /// (needs TMP Essential Resources, in Assets/TextMesh Pro); everything else is legacy Text like the other screens.
    /// </summary>
    public static class JavaEditorUiBuilder
    {
        public const int SortingOrder = 20; // above the HUD, upgrade and build screens
        public const string FontShaderPath = "Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader";

        private static readonly Vector2 WindowSize = new Vector2(1840f, 1010f);
        private const float TabHeight = 52f;
        private const float Pad = 24f;
        private const float ProblemWidth = 560f;
        private const float CodeHeight = 560f;
        private const float ButtonRowHeight = 56f;
        private const float GutterWidth = 64f;
        private const float CodeInset = 10f;
        private const int CodeFontSize = 22;

        public static JavaEditorScreen Build(UiTheme theme, CodingProblem debugProblem)
        {
            Canvas canvas = UiFactory.Canvas("JavaEditor", SortingOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, WindowSize);
            UiFactory.Image(window, theme.background, raycast: true);

            // Tab bar
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(tabBar, theme.panel);
            RectTransform tab = UiFactory.Rect(tabBar, "Tab", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(320f, 0f));
            UiFactory.Image(tab, theme.background);
            // The language picker, beside the file tab: language = "java"; (click to switch, Java <-> Python).
            Button language = UiFactory.Button(tabBar, "LanguageButton", "language = \"java\";", new Vector2(0f, 0.5f), Vector2.zero,
                new Vector2(320f, TabHeight - 10f), theme, theme.smallSize, TextAnchor.MiddleCenter);
            var languageRect = (RectTransform)language.transform;
            languageRect.pivot = new Vector2(0f, 0.5f);
            languageRect.anchoredPosition = new Vector2(336f, 0f);
            language.GetComponentInChildren<Text>().color = theme.stringColor;
            Text tabLabel = UiFactory.Label(tab, "Label", $"<color={UiTheme.Hex(theme.stringColor)}>J</color>  Solution.java   ×", theme.smallSize,
                theme.text, TextAnchor.MiddleLeft, inset: 16f);
            UiFactory.Label(tabBar, "Hint", "// Tab indents   Esc exits   the game is paused", theme.smallSize, theme.comment,
                TextAnchor.MiddleRight, inset: 20f);

            // Problem (left)
            float top = -TabHeight - Pad;
            RectTransform problemPane = Column(window, "Problem", Pad, ProblemWidth, top, Pad);
            UiFactory.Image(problemPane, theme.panel);
            Text title = UiFactory.Label(
                UiFactory.Rect(problemPane, "Title", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                    new Vector2(0f, -16f), new Vector2(-40f, 48f)),
                "Problem", theme.headingSize - 8, theme.function, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform descriptionRect = UiFactory.Fill(problemPane, "Description");
            descriptionRect.offsetMin = new Vector2(20f, 20f);
            descriptionRect.offsetMax = new Vector2(-20f, -80f);
            Text description = UiFactory.Label(descriptionRect, "", theme.smallSize - 2, theme.text, TextAnchor.UpperLeft);
            description.verticalOverflow = VerticalWrapMode.Truncate;
            description.resizeTextForBestFit = true;
            description.resizeTextMinSize = 12;
            description.resizeTextMaxSize = theme.smallSize - 2;
            description.lineSpacing = 1.1f;

            // Right side: code box, buttons + status, output.
            float rightX = Pad + ProblemWidth + Pad;
            float rightWidth = WindowSize.x - rightX - Pad;
            RectTransform codeBox = UiFactory.Rect(window, "CodeBox", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(rightX, top), new Vector2(rightWidth, CodeHeight));
            UiFactory.Image(codeBox, theme.panel);
            (CodeInputField input, TMP_Text lineNumbers) = BuildCodeInput(codeBox, theme);

            float rowY = top - CodeHeight - 16f;
            Button run = RowButton(window, "RunButton", "run();", rightX, rowY, 170f, theme);
            Button submit = RowButton(window, "SubmitButton", "submit();", rightX + 182f, rowY, 190f, theme);
            Button reset = RowButton(window, "ResetButton", "reset();", rightX + 384f, rowY, 170f, theme);
            Button exit = RowButton(window, "ExitButton", "exit();  [Esc]", rightX + rightWidth - 280f, rowY, 280f, theme);
            const float statusLeft = 574f; // after the three buttons
            Text status = UiFactory.Label(
                UiFactory.Rect(window, "Status", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(rightX + statusLeft, rowY), new Vector2(rightWidth - statusLeft - 296f, ButtonRowHeight)),
                "", theme.smallSize - 2, theme.comment, TextAnchor.MiddleLeft);

            float outputTop = rowY - ButtonRowHeight - 16f;
            RectTransform outputPane = Column(window, "Output", rightX, rightWidth, outputTop, Pad);
            UiFactory.Image(outputPane, new Color(0f, 0f, 0f, 0.35f));
            (ScrollRect scroll, Text output) = BuildScroll(outputPane, theme);

            var screenComponent = canvas.gameObject.AddComponent<JavaEditorScreen>();
            EditorAssetUtil.Set(screenComponent,
                ("root", screen.gameObject),
                ("codeInput", input),
                ("lineNumbers", lineNumbers),
                ("titleText", title),
                ("descriptionText", description),
                ("outputText", output),
                ("outputScroll", scroll),
                ("statusText", status),
                ("runButton", run),
                ("submitButton", submit),
                ("resetButton", reset),
                ("closeButton", exit),
                ("languageButton", language),
                ("tabLabel", tabLabel),
                ("theme", theme),
                ("fontShader", AssetDatabase.LoadAssetAtPath<Shader>(FontShaderPath)),
                ("debugProblem", debugProblem));
            screen.gameObject.SetActive(false);
            return screenComponent;
        }

        /// <summary>A rect from 'top' (negative, from the window's top) down to 'bottom' pixels above the window's bottom.</summary>
        private static RectTransform Column(RectTransform window, string name, float x, float width, float top, float bottom)
        {
            RectTransform rt = UiFactory.Rect(window, name, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(x, bottom);
            rt.offsetMax = new Vector2(x + width, top);
            return rt;
        }

        private static Button RowButton(RectTransform window, string name, string label, float x, float y, float width, UiTheme theme)
        {
            Button b = UiFactory.Button(window, name, label, new Vector2(0f, 1f), Vector2.zero, new Vector2(width, ButtonRowHeight),
                theme, theme.bodySize - 2);
            var rt = (RectTransform)b.transform;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            b.GetComponentInChildren<Text>().color = theme.function;
            return b;
        }

        private static (CodeInputField, TMP_Text) BuildCodeInput(RectTransform codeBox, UiTheme theme)
        {
            // Gutter with line numbers: same top inset, font and size as the code, so the lines match.
            RectTransform gutter = UiFactory.Rect(codeBox, "Gutter", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(GutterWidth, 0f));
            UiFactory.Image(gutter, new Color(0f, 0f, 0f, 0.25f));
            RectTransform gutterArea = UiFactory.Fill(gutter, "Area");
            gutterArea.offsetMin = new Vector2(0f, CodeInset);
            gutterArea.offsetMax = new Vector2(-10f, -CodeInset);
            gutterArea.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI lineNumbers = Tmp(UiFactory.Fill(gutterArea, "LineNumbers"), "1", theme.gutter, TextAlignmentOptions.TopRight);

            // The input: root (graphic + CodeInputField) > Text Area (mask) > Placeholder, Text.
            RectTransform inputRoot = UiFactory.Fill(codeBox, "CodeInput");
            inputRoot.offsetMin = new Vector2(GutterWidth, 0f);
            inputRoot.offsetMax = Vector2.zero;
            Image background = UiFactory.Image(inputRoot, new Color(0f, 0f, 0f, 0f), raycast: true);
            RectTransform area = UiFactory.Fill(inputRoot, "Text Area");
            area.offsetMin = new Vector2(CodeInset, CodeInset);
            area.offsetMax = new Vector2(-CodeInset, -CodeInset);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = Tmp(UiFactory.Fill(area, "Placeholder"), "// write your Solution here", theme.dimText,
                TextAlignmentOptions.TopLeft);
            placeholder.fontStyle = FontStyles.Italic;
            TextMeshProUGUI text = Tmp(UiFactory.Fill(area, "Text"), "", theme.text, TextAlignmentOptions.TopLeft);
            text.richText = false;

            var input = inputRoot.gameObject.AddComponent<CodeInputField>();
            input.targetGraphic = background;
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = TMP_InputField.LineType.MultiLineNewline;
            input.richText = false;
            input.restoreOriginalTextOnEscape = false;
            input.onFocusSelectAll = false;
            input.resetOnDeActivation = false;
            input.scrollSensitivity = 2f;
            input.customCaretColor = true;
            input.caretColor = theme.function;
            input.caretWidth = 2;
            input.selectionColor = new Color(theme.keyword.r, theme.keyword.g, theme.keyword.b, 0.35f);
            input.pointSize = CodeFontSize;
            ColorBlock colors = input.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            input.colors = colors;
            Navigation none = input.navigation;
            none.mode = Navigation.Mode.None; // arrow keys move the caret, never the UI selection
            input.navigation = none;
            EditorUtility.SetDirty(input);
            return (input, lineNumbers);
        }

        private static TextMeshProUGUI Tmp(RectTransform rt, string value, Color color, TextAlignmentOptions alignment)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = value;
            t.fontSize = CodeFontSize;
            t.color = color;
            t.alignment = alignment;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>A vertical scroll view whose content is one rich-text label that grows with its text.</summary>
        private static (ScrollRect, Text) BuildScroll(RectTransform parent, UiTheme theme)
        {
            RectTransform viewport = UiFactory.Fill(parent, "Viewport", 12f);
            viewport.gameObject.AddComponent<RectMask2D>();
            UiFactory.Image(viewport, new Color(0f, 0f, 0f, 0f), raycast: true); // catches the scroll wheel
            RectTransform content = UiFactory.Rect(viewport, "Content", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero);
            Text label = UiFactory.Label(content, "", theme.smallSize - 2, theme.text, TextAnchor.UpperLeft);
            label.lineSpacing = 1.05f;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = parent.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return (scroll, label);
        }
    }
}
