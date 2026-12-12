using Game.Core;
using Game.Tools.EditorTools;
using Game.UI;
using Game.UI.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Story.EditorTools
{
    /// <summary>
    /// Builds the dialogue box (DialogueRunner) into the open scene, for Build Playable Scenes: a dark box at the bottom
    /// centre with an optional portrait on the left, the speaker's name, the line, and a continue hint. Layout numbers are
    /// 1920x1080 reference pixels; colours and fonts come from the UiTheme.
    /// </summary>
    public static class DialogueUiBuilder
    {
        public const int SortingOrder = 15; // over the HUD and the upgrade/build screens, under the Java editor
        public const string DialogueFolder = "Assets/_Project/Data/Dialogue";
        public const string PlaceholderPath = DialogueFolder + "/Dialogue_Placeholder.asset";

        private static readonly Vector2 BoxSize = new Vector2(1500f, 270f);
        private const float BottomMargin = 40f;
        private const float PortraitSize = 210f;
        private const float Pad = 30f;

        public static DialogueRunner Build(UiTheme theme)
        {
            Canvas canvas = UiFactory.Canvas("DialogueBox", SortingOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, new Color(0f, 0f, 0f, 0.25f), raycast: true); // dims the game a little, blocks clicks

            var bottom = new Vector2(0.5f, 0f);
            RectTransform box = UiFactory.Rect(screen, "Box", bottom, bottom, bottom, new Vector2(0f, BottomMargin), BoxSize);
            Image boxImage = UiFactory.Image(box, theme.background, raycast: true);
            RectTransform stripe = UiFactory.Rect(box, "Stripe", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero,
                new Vector2(8f, 0f));
            Image stripeImage = UiFactory.Image(stripe, theme.keyword);

            // Portrait (left), hidden for lines without one.
            var left = new Vector2(0f, 0.5f);
            RectTransform frame = UiFactory.Rect(box, "PortraitFrame", left, left, left, new Vector2(Pad, 0f),
                new Vector2(PortraitSize, PortraitSize));
            UiFactory.Image(frame, theme.panel);
            RectTransform portraitRect = UiFactory.Fill(frame, "Portrait", 6f);
            Image portrait = UiFactory.Image(portraitRect, Color.white);
            portrait.preserveAspect = true;

            // Text block: right of the portrait; the runner moves its left edge to Pad when a line has no portrait.
            float withPortrait = Pad + PortraitSize + Pad;
            RectTransform textBlock = UiFactory.Fill(box, "TextBlock");
            textBlock.offsetMin = new Vector2(withPortrait, 50f);
            textBlock.offsetMax = new Vector2(-Pad, -22f);
            Text speaker = UiFactory.Label(
                UiFactory.Rect(textBlock, "Speaker", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f), Vector2.zero,
                    new Vector2(0f, 44f)),
                "SPEAKER", theme.bodySize, theme.function, TextAnchor.MiddleLeft, FontStyle.Bold);
            RectTransform lineRect = UiFactory.Fill(textBlock, "Line");
            lineRect.offsetMax = new Vector2(0f, -54f);
            Text line = UiFactory.Label(lineRect, "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            line.lineSpacing = 1.15f;
            Text hint = UiFactory.Label(
                UiFactory.Rect(box, "ContinueHint", Vector2.right, Vector2.right, Vector2.right, new Vector2(-Pad, 16f),
                    new Vector2(420f, 36f)),
                "// [Space] continue", theme.smallSize, theme.comment, TextAnchor.LowerRight);

            // Choices (`choice` lines): option buttons in a row across the box.
            RectTransform choices = UiFactory.Rect(box, "Choices", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(-2f * Pad, 90f));
            var choiceButtons = new System.Collections.Generic.List<Button>();
            for (int i = 0; i < 2; i++)
                choiceButtons.Add(UiFactory.Button(choices, $"Choice{i}", "> option", new Vector2(0.5f, 0.5f),
                    new Vector2((i - 0.5f) * 520f, 0f), new Vector2(460f, 76f), theme));
            choices.gameObject.SetActive(false);

            // Cards (`card` / `title` lines): full screen, over the box; the runner hides the box while one shows.
            var center = new Vector2(0.5f, 0.5f);
            RectTransform card = UiFactory.Fill(screen, "Card");
            UiFactory.Image(card, new Color(0.01f, 0.01f, 0.02f, 0.96f), raycast: true);
            var cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            Text cardTitle = UiFactory.Label(UiFactory.Rect(card, "Title", center, center, center, new Vector2(0f, 70f), new Vector2(1700f, 160f)),
                "", theme.titleSize - 20, theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Text cardText = UiFactory.Label(UiFactory.Rect(card, "Text", center, center, center, new Vector2(0f, -50f), new Vector2(1500f, 220f)),
                "", theme.headingSize, theme.text, TextAnchor.MiddleCenter);
            cardText.lineSpacing = 1.2f;
            card.gameObject.SetActive(false);

            var runner = canvas.gameObject.AddComponent<DialogueRunner>();
            EditorAssetUtil.Set(runner,
                ("root", screen.gameObject),
                ("speakerText", speaker),
                ("lineText", line),
                ("portrait", portrait),
                ("portraitFrame", frame.gameObject),
                ("continueHint", hint.gameObject),
                ("textBlock", textBlock),
                ("textLeftWithPortrait", withPortrait),
                ("textLeftWithoutPortrait", Pad),
                ("box", box.gameObject), ("cardRoot", card.gameObject), ("cardGroup", cardGroup),
                ("cardText", cardText), ("cardTitle", cardTitle),
                ("systemColor", theme.comment), ("lineColor", theme.text),
                ("choiceRoot", choices.gameObject), ("choiceButtons", choiceButtons),
                ("speakerStyles", SpeakerStyleBuilder.Build()), ("boxImage", boxImage), ("stripeImage", stripeImage),
                ("debugDialogue", AssetDatabase.LoadAssetAtPath<DialogueData>(PlaceholderPath)));
            screen.gameObject.SetActive(false);
            return runner;
        }
    }
}
