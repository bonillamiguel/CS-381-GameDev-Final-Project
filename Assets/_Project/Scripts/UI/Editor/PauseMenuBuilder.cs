using Game.Core;
using Game.Meta;
using Game.Tools.EditorTools;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.EditorTools
{
    /// <summary>
    /// Builds the pause menu (#51) into a level scene for Build Playable Scenes: a window with resume / build / controls /
    /// settings / archive.index (when a BestiaryScreen is given) / quit_to_hub / quit_to_title, a controls panel (every key) and the settings panel (SettingsPanelBuilder:
    /// master, music and sound-effects volume, fullscreen; the same as the Title's). Layout in 1920x1080 reference pixels;
    /// colours from the UiTheme.
    /// </summary>
    public static class PauseMenuBuilder
    {
        public const int SortingOrder = PlaytestUiBuilder.MenuOrder + 3; // over the HUD, upgrade and build screens

        private static readonly Vector2 WindowSize = new Vector2(900f, 820f);
        private static readonly Vector2 ButtonSize = new Vector2(560f, 76f);

        /// <param name="inHub">The Hub's menu: no build() and no quit_to_hub().</param>
        public static PauseMenu Build(UiTheme theme, BuildScreen buildScreen, ProgressionData progression, DialogueData controls,
                                      bool inHub = false, BestiaryScreen bestiary = null)
        {
            Canvas canvas = UiFactory.Canvas("PauseMenu", SortingOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);

            // Main panel.
            // Slots: resume, build, controls, settings, archive, quit_to_hub, quit_to_title (the Hub skips build and quit_to_hub).
            string[] labels = { "> resume();  [Esc]", "> build();  [Tab]", "> controls();", "> settings();", "> archive.index();",
                                "> quit_to_hub();", "> quit_to_title();" };
            bool[] used = { true, !inHub, true, true, bestiary != null, !inHub, true };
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
                buttons[i].GetComponentInChildren<Text>().color = i >= 5 ? theme.stringColor : theme.function;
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

            // Settings panel (the same window as the Title's).
            SettingsPanel settings = SettingsPanelBuilder.Build(screen, theme, theme.background, out Button settingsBack);
            GameObject settingsPanel = settings.gameObject;

            var menu = canvas.gameObject.AddComponent<PauseMenu>();
            EditorAssetUtil.Set(menu,
                ("root", screen.gameObject),
                ("mainPanel", main.gameObject),
                ("controlsPanel", controlsPanel.gameObject),
                ("settingsPanel", settingsPanel),
                ("controlsText", controlsText),
                ("controls", controls),
                ("gamepadControls", Game.Story.EditorTools.StoryImporter.Get("controls-gamepad")), // stretch #10
                ("progression", progression),
                ("buildScreen", buildScreen),
                ("resumeButton", buttons[0]),
                ("buildButton", buttons[1]),
                ("controlsButton", buttons[2]),
                ("settingsButton", buttons[3]),
                ("archiveButton", buttons[4]),
                ("bestiary", bestiary),
                ("quitToHubButton", buttons[5]),
                ("quitToTitleButton", buttons[6]),
                ("controlsBackButton", controlsBack),
                ("settingsBackButton", settingsBack),
                ("settings", settings));
            controlsPanel.gameObject.SetActive(false);
            settingsPanel.SetActive(false);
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
    }
}
