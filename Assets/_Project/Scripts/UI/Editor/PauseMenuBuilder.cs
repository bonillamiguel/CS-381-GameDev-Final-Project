using Game.Core;
using Game.Meta;
using Game.Tools.EditorTools;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.EditorTools
{
    /// <summary>
    /// Builds the pause menu (#51) into a level scene for Build Playable Scenes: a window with resume / build / controls /
    /// settings / quit_to_hub / quit_to_title, a controls panel (every key) and a settings panel (master volume slider,
    /// fullscreen toggle). Layout in 1920x1080 reference pixels; colours from the UiTheme.
    /// </summary>
    public static class PauseMenuBuilder
    {
        public const int SortingOrder = PlaytestUiBuilder.MenuOrder + 3; // over the HUD, upgrade and build screens

        private static readonly Vector2 WindowSize = new Vector2(900f, 820f);
        private static readonly Vector2 ButtonSize = new Vector2(560f, 76f);

        /// <param name="inHub">The Hub's menu: no build() and no quit_to_hub().</param>
        public static PauseMenu Build(UiTheme theme, BuildScreen buildScreen, ProgressionData progression, DialogueData controls,
                                      bool inHub = false)
        {
            Canvas canvas = UiFactory.Canvas("PauseMenu", SortingOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);

            // Main panel.
            // Slots: resume, build, controls, settings, quit_to_hub, quit_to_title (the Hub skips build and quit_to_hub).
            string[] labels = { "> resume();  [Esc]", "> build();  [Tab]", "> controls();", "> settings();", "> quit_to_hub();", "> quit_to_title();" };
            bool[] used = { true, !inHub, true, true, !inHub, true };
            int shown = 0;
            foreach (bool u in used)
                if (u)
                    shown++;
            float height = 110f + shown * (ButtonSize.y + 22f) + 20f;
            RectTransform main = Window(screen, "MainPanel", new Vector2(WindowSize.x, height), inHub ? "  menu.java" : "  paused.java", theme);
            var buttons = new Button[labels.Length];
            for (int i = 0, row = 0; i < labels.Length; i++)
            {
                if (!used[i])
                    continue;
                buttons[i] = UiFactory.Button(main, labels[i].Split('(')[0].Substring(2) + "Button", labels[i], new Vector2(0.5f, 1f),
                    new Vector2(0f, -110f - row * (ButtonSize.y + 22f)), ButtonSize, theme, theme.headingSize - 8, TextAnchor.MiddleLeft);
                buttons[i].GetComponentInChildren<Text>().color = i >= 4 ? theme.stringColor : theme.function;
                row++;
            }

            // Controls panel.
            RectTransform controlsPanel = Window(screen, "ControlsPanel", new Vector2(1240f, 900f), "  controls.cfg", theme);
            Text controlsText = UiFactory.Label(
                UiFactory.Rect(controlsPanel, "ControlsText", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f),
                    new Vector2(60f, -80f), new Vector2(-120f, 680f)),
                "", theme.bodySize - 2, theme.text, TextAnchor.UpperLeft);
            controlsText.lineSpacing = 1.1f;
            Button controlsBack = UiFactory.Button(controlsPanel, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f),
                new Vector2(0f, 60f), new Vector2(360f, 64f), theme);

            // Settings panel.
            RectTransform settingsPanel = Window(screen, "SettingsPanel", new Vector2(1000f, 560f), "  settings.cfg", theme);
            Text volumeText = UiFactory.Label(
                UiFactory.Rect(settingsPanel, "VolumeText", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f),
                    new Vector2(60f, -100f), new Vector2(-120f, 50f)),
                "master_volume = 100%;", theme.bodySize, theme.text, TextAnchor.MiddleLeft);
            Slider slider = Slider(settingsPanel, new Vector2(0f, 60f), new Vector2(760f, 36f), theme);
            Toggle toggle = Toggle(settingsPanel, new Vector2(-150f, -60f), "fullscreen", theme);
            Button settingsBack = UiFactory.Button(settingsPanel, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f),
                new Vector2(0f, 60f), new Vector2(360f, 64f), theme);

            var menu = canvas.gameObject.AddComponent<PauseMenu>();
            EditorAssetUtil.Set(menu,
                ("root", screen.gameObject),
                ("mainPanel", main.gameObject),
                ("controlsPanel", controlsPanel.gameObject),
                ("settingsPanel", settingsPanel.gameObject),
                ("controlsText", controlsText),
                ("controls", controls),
                ("progression", progression),
                ("buildScreen", buildScreen),
                ("resumeButton", buttons[0]),
                ("buildButton", buttons[1]),
                ("controlsButton", buttons[2]),
                ("settingsButton", buttons[3]),
                ("quitToHubButton", buttons[4]),
                ("quitToTitleButton", buttons[5]),
                ("controlsBackButton", controlsBack),
                ("settingsBackButton", settingsBack),
                ("volumeSlider", slider),
                ("fullscreenToggle", toggle),
                ("volumeText", volumeText));
            controlsPanel.gameObject.SetActive(false);
            settingsPanel.gameObject.SetActive(false);
            screen.gameObject.SetActive(false);
            return menu;
        }

        private static RectTransform Window(RectTransform parent, string name, Vector2 size, string tab, UiTheme theme)
        {
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(parent, name, center, center, center, Vector2.zero, size);
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 52f));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", tab, theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            return window;
        }

        /// <summary>A horizontal 0..1 slider: dark track, coloured fill, square handle.</summary>
        private static Slider Slider(RectTransform parent, Vector2 position, Vector2 size, UiTheme theme)
        {
            var center = new Vector2(0.5f, 0.5f);
            RectTransform root = UiFactory.Rect(parent, "VolumeSlider", center, center, center, position, size);
            UiFactory.Image(root, theme.barBack, raycast: true);
            RectTransform fillArea = UiFactory.Fill(root, "Fill Area", 4f);
            RectTransform fill = UiFactory.Fill(fillArea, "Fill");
            UiFactory.Image(fill, theme.function);
            RectTransform handleArea = UiFactory.Fill(root, "Handle Slide Area");
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            RectTransform handle = UiFactory.Rect(handleArea, "Handle", new Vector2(0f, 0f), new Vector2(0f, 1f), center,
                Vector2.zero, new Vector2(24f, 12f));
            Image handleImage = UiFactory.Image(handle, theme.text, raycast: true);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        /// <summary>A checkbox with a label: "[x] fullscreen".</summary>
        private static Toggle Toggle(RectTransform parent, Vector2 position, string label, UiTheme theme)
        {
            var center = new Vector2(0.5f, 0.5f);
            RectTransform root = UiFactory.Rect(parent, "FullscreenToggle", center, center, center, position, new Vector2(460f, 56f));
            RectTransform box = UiFactory.Rect(root, "Background", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(48f, 48f));
            Image boxImage = UiFactory.Image(box, theme.panel, raycast: true);
            RectTransform check = UiFactory.Fill(box, "Checkmark", 10f);
            Image checkImage = UiFactory.Image(check, theme.function);
            UiFactory.Label(UiFactory.Rect(root, "Label", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(70f, 0f),
                    new Vector2(-70f, 0f)), label + ";", theme.bodySize, theme.text, TextAnchor.MiddleLeft);
            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = boxImage;
            toggle.graphic = checkImage;
            toggle.isOn = true;
            return toggle;
        }
    }
}
