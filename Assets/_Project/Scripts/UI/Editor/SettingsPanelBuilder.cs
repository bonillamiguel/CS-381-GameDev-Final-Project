using Game.Tools.EditorTools;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.EditorTools
{
    /// <summary>
    /// Builds the settings() window (SettingsPanel) for the Title screen and the pause menu, so both are the same:
    /// a "settings.cfg" tab, three volume rows (label left, slider right: master, music, sound effects), a fullscreen
    /// toggle and a back button. Layout in 1920x1080 reference pixels; colours from the UiTheme.
    /// </summary>
    public static class SettingsPanelBuilder
    {
        public static readonly Vector2 WindowSize = new Vector2(1100f, 620f);
        private const float TabHeight = 52f;
        private const float FirstRowY = -140f;
        private const float RowStep = 84f;
        private const float LeftX = -490f;   // left edge of the labels and the toggle, from the window's centre
        private const float SliderX = 260f;  // centre of the sliders, from the window's centre
        private static readonly Vector2 LabelSize = new Vector2(500f, 50f);
        private static readonly Vector2 SliderSize = new Vector2(440f, 36f);

        /// <summary>
        /// Adds the window (centred) under <paramref name="parent"/>. The SettingsPanel sits on the window's GameObject.
        /// </summary>
        public static SettingsPanel Build(Transform parent, UiTheme theme, Color windowColor, out Button back)
        {
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(parent, "SettingsPanel", center, center, center, Vector2.zero, WindowSize);
            UiFactory.Image(window, windowColor, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  settings.cfg", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);

            Text masterText = RowLabel(window, "MasterText", 0, "master_volume = 100%;", theme);
            Slider master = Slider(window, "MasterSlider", 0, theme);
            Text musicText = RowLabel(window, "MusicText", 1, "music_volume = 100%;", theme);
            Slider music = Slider(window, "MusicSlider", 1, theme);
            Text sfxText = RowLabel(window, "SfxText", 2, "sfx_volume = 100%;", theme);
            Slider sfx = Slider(window, "SfxSlider", 2, theme);
            Toggle fullscreen = Toggle(window, "FullscreenToggle", 3, "fullscreen", theme);

            back = UiFactory.Button(window, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);

            var panel = window.gameObject.AddComponent<SettingsPanel>();
            EditorAssetUtil.Set(panel,
                ("masterSlider", master),
                ("musicSlider", music),
                ("sfxSlider", sfx),
                ("fullscreenToggle", fullscreen),
                ("masterText", masterText),
                ("musicText", musicText),
                ("sfxText", sfxText));
            return panel;
        }

        private static float RowY(int row) => FirstRowY - row * RowStep;

        private static Text RowLabel(RectTransform window, string name, int row, string text, UiTheme theme)
        {
            var top = new Vector2(0.5f, 1f);
            return UiFactory.Label(
                UiFactory.Rect(window, name, top, top, new Vector2(0f, 0.5f), new Vector2(LeftX, RowY(row)), LabelSize),
                text, theme.bodySize, theme.text, TextAnchor.MiddleLeft);
        }

        /// <summary>A horizontal 0..1 slider: dark track, coloured fill, square handle.</summary>
        private static Slider Slider(RectTransform window, string name, int row, UiTheme theme)
        {
            var top = new Vector2(0.5f, 1f);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform root = UiFactory.Rect(window, name, top, top, center, new Vector2(SliderX, RowY(row)), SliderSize);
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

        /// <summary>A checkbox with a label: "[x] fullscreen;".</summary>
        private static Toggle Toggle(RectTransform window, string name, int row, string label, UiTheme theme)
        {
            var top = new Vector2(0.5f, 1f);
            RectTransform root = UiFactory.Rect(window, name, top, top, new Vector2(0f, 0.5f), new Vector2(LeftX, RowY(row)),
                new Vector2(460f, 56f));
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
