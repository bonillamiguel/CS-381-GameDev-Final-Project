using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.EditorTools
{
    /// <summary>
    /// Builds the playtest UI into the open scene. Called by Tools > Playtest > Build Playable Scenes.
    /// Layout numbers are in 1920x1080 reference pixels; colours and fonts come from the UiTheme asset.
    /// </summary>
    public static class PlaytestUiBuilder
    {
        // Canvas sorting: HUD below menus.
        public const int HudOrder = 0;
        public const int MenuOrder = 10;

        private const float Margin = 32f;
        private const int AbilityRows = 4;
        private const float AbilityRowHeight = 44f;
        private const float SpecialWidth = 300f;

        // ---------- HUD (#21) ----------

        public static HudController BuildHud(UiTheme theme)
        {
            Canvas canvas = UiFactory.Canvas("HUD", HudOrder, theme);
            Transform root = canvas.transform;
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);
            var bottomRight = new Vector2(1f, 0f);

            // Health: bar with the text on top, top-left.
            RectTransform healthFill = UiFactory.Bar(root, "HealthBar", topLeft, topLeft, new Vector2(Margin, -Margin),
                new Vector2(460f, 40f), theme.health, theme.barBack);
            Text healthText = UiFactory.Label(healthFill.parent, "HealthText", "hp = 100/100", theme.bodySize, Color.white,
                TextAnchor.MiddleLeft, inset: 12f);

            // Dash: text and a thin recharge bar under the health bar.
            RectTransform dashFill = UiFactory.Bar(root, "DashBar", topLeft, topLeft, new Vector2(Margin, -Margin - 92f),
                new Vector2(260f, 10f), theme.dash, theme.barBack);
            Text dashText = UiFactory.Label(
                UiFactory.Rect(root, "DashText", topLeft, topLeft, topLeft, new Vector2(Margin, -Margin - 48f), new Vector2(460f, 40f)),
                "dash = 1/1", theme.smallSize + 2, theme.dash, TextAnchor.MiddleLeft);

            // Level: top-right.
            Text levelText = UiFactory.Label(
                UiFactory.Rect(root, "LevelText", topRight, topRight, topRight, new Vector2(-Margin, -Margin), new Vector2(800f, 44f)),
                "level 1", theme.bodySize, theme.comment, TextAnchor.UpperRight);

            // Vitals timer (final fight only): top centre.
            var topCenter = new Vector2(0.5f, 1f);
            Text vitalsText = UiFactory.Label(
                UiFactory.Rect(root, "VitalsText", topCenter, topCenter, topCenter, new Vector2(0f, -Margin), new Vector2(1000f, 56f)),
                "vitals = 3:00;", theme.headingSize, theme.text, TextAnchor.UpperCenter, FontStyle.Bold);
            vitalsText.gameObject.SetActive(false);

            // Toast: top centre, under the vitals timer.
            Text toastText = UiFactory.Label(
                UiFactory.Rect(root, "ToastText", topCenter, topCenter, topCenter, new Vector2(0f, -Margin - 70f), new Vector2(1400f, 44f)),
                "", theme.bodySize, theme.stringColor, TextAnchor.UpperCenter);

            // Cooldown rows under dash (flask, upgrade timers): text + thin bar each, hidden until used.
            var abilityTexts = new List<Text>();
            var abilityFills = new List<RectTransform>();
            for (int i = 0; i < AbilityRows; i++)
            {
                float y = -Margin - 110f - i * AbilityRowHeight;
                abilityTexts.Add(UiFactory.Label(
                    UiFactory.Rect(root, $"AbilityText{i}", topLeft, topLeft, topLeft, new Vector2(Margin, y), new Vector2(560f, 30f)),
                    "flask = 1/1 [E]", theme.smallSize, theme.function, TextAnchor.MiddleLeft));
                abilityFills.Add(UiFactory.Bar(root, $"AbilityBar{i}", topLeft, topLeft, new Vector2(Margin, y - 32f),
                    new Vector2(200f, 6f), theme.function, theme.barBack));
            }

            // Weapon and ammo: bottom-right. The special's cooldown sits right of the weapon name, the reload bar
            // under the ammo.
            Text weaponText = UiFactory.Label(
                UiFactory.Rect(root, "WeaponText", bottomRight, bottomRight, bottomRight, new Vector2(-Margin - SpecialWidth - 20f, Margin + 52f), new Vector2(900f, 40f)),
                "Debugger", theme.smallSize + 2, theme.function, TextAnchor.LowerRight);
            Text specialText = UiFactory.Label(
                UiFactory.Rect(root, "SpecialText", bottomRight, bottomRight, bottomRight, new Vector2(-Margin, Margin + 60f), new Vector2(SpecialWidth, 34f)),
                "special = ready", theme.smallSize + 2, theme.function, TextAnchor.LowerRight);
            RectTransform specialFill = UiFactory.Bar(root, "SpecialBar", bottomRight, bottomRight, new Vector2(-Margin, Margin + 52f),
                new Vector2(SpecialWidth, 6f), theme.function, theme.barBack);
            Text ammoText = UiFactory.Label(
                UiFactory.Rect(root, "AmmoText", bottomRight, bottomRight, bottomRight, new Vector2(-Margin, Margin), new Vector2(900f, 52f)),
                "ammo = 12/12", theme.headingSize, Color.white, TextAnchor.LowerRight);
            RectTransform reloadFill = UiFactory.Bar(root, "ReloadBar", bottomRight, bottomRight, new Vector2(-Margin, Margin - 18f),
                new Vector2(SpecialWidth, 8f), theme.danger, theme.barBack);

            var hud = canvas.gameObject.AddComponent<HudController>();
            EditorAssetUtil.Set(hud,
                ("healthFill", healthFill),
                ("healthText", healthText),
                ("dashFill", dashFill),
                ("dashText", dashText),
                ("weaponText", weaponText),
                ("ammoText", ammoText),
                ("specialText", specialText),
                ("specialFill", specialFill),
                ("reloadFill", reloadFill),
                ("abilityTexts", abilityTexts),
                ("abilityFills", abilityFills),
                ("readyColor", theme.function),
                ("coolingColor", theme.dimText),
                ("activeColor", theme.dash),
                ("normalAmmoColor", theme.text),
                ("lowAmmoColor", theme.danger),
                ("levelText", levelText),
                ("toastText", toastText),
                ("vitalsText", vitalsText),
                ("vitalsColor", theme.text),
                ("vitalsWarningColor", theme.danger));
            return hud;
        }

        // ---------- Upgrade screen (#20) ----------

        private static readonly Vector2 WindowSize = new Vector2(1240f, 780f);
        private const float TabHeight = 52f;
        private const float GutterWidth = 76f;
        private const float CardWidth = 1080f;
        private const float CardHeight = 150f;
        private const float CardGap = 22f;

        public static UpgradeScreen BuildUpgradeScreen(UiTheme theme, Game.Upgrades.UpgradeManager upgrades)
        {
            Canvas canvas = UiFactory.Canvas("UpgradeScreen", MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true); // dims the game and blocks clicks

            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, WindowSize);
            UiFactory.Image(window, theme.background, raycast: true);

            // Tab bar
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(tabBar, theme.panel);
            RectTransform tab = UiFactory.Rect(tabBar, "Tab", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(300f, 0f));
            UiFactory.Image(tab, theme.background);
            UiFactory.Label(tab, "Label", $"<color={UiTheme.Hex(theme.keyword)}>C#</color>  upgrades.cs   ×", theme.smallSize,
                theme.text, TextAnchor.MiddleLeft, inset: 16f);
            UiFactory.Label(tabBar, "Status", "// ROOM CLEARED", theme.smallSize, theme.comment, TextAnchor.MiddleRight, inset: 20f);

            // Gutter with line numbers
            RectTransform gutter = UiFactory.Rect(window, "Gutter", Vector2.zero, new Vector2(0f, 1f), Vector2.zero,
                Vector2.zero, new Vector2(GutterWidth, -TabHeight));
            var lines = new System.Text.StringBuilder();
            for (int i = 1; i <= 22; i++)
                lines.Append(i).Append('\n');
            Text lineNumbers = UiFactory.Label(gutter, "LineNumbers", lines.ToString(), theme.smallSize, theme.gutter,
                TextAnchor.UpperRight, inset: 14f);
            lineNumbers.lineSpacing = 1.25f;

            float left = GutterWidth + 40f;
            UiFactory.Label(
                UiFactory.Rect(window, "Header", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(left, -TabHeight - 22f), new Vector2(CardWidth, 44f)),
                $"<color={UiTheme.Hex(theme.keyword)}>var</color> upgrade = <color={UiTheme.Hex(theme.function)}>Choose</color>(<color={UiTheme.Hex(theme.number)}>1</color>, options);  <color={UiTheme.Hex(theme.comment)}>// pick one</color>",
                theme.bodySize, theme.text, TextAnchor.MiddleLeft);

            // Cards
            var views = new List<UpgradeChoiceView>();
            for (int i = 0; i < 3; i++)
            {
                float y = -TabHeight - 90f - i * (CardHeight + CardGap);
                views.Add(BuildChoiceCard(window, i, new Vector2(left, y), theme));
            }

            // Reroll + hint
            Button reroll = UiFactory.Button(window, "RerollButton", "reroll();", Vector2.zero,
                new Vector2(left + 280f, 52f), new Vector2(560f, 64f), theme, theme.bodySize, TextAnchor.MiddleLeft);
            Text rerollText = reroll.GetComponentInChildren<Text>();
            rerollText.color = theme.function;
            UiFactory.Label(
                UiFactory.Rect(window, "Hint", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-40f, 36f), new Vector2(560f, 40f)),
                "// [1] [2] [3] or click to pick", theme.smallSize, theme.comment, TextAnchor.MiddleRight);

            var component = canvas.gameObject.AddComponent<UpgradeScreen>();
            EditorAssetUtil.Set(component,
                ("upgrades", upgrades),
                ("root", screen.gameObject),
                ("choices", views),
                ("rerollButton", reroll),
                ("rerollText", rerollText));
            screen.gameObject.SetActive(false);
            return component;
        }

        private static UpgradeChoiceView BuildChoiceCard(RectTransform window, int index, Vector2 position, UiTheme theme)
        {
            RectTransform card = UiFactory.Rect(window, $"Choice_{index + 1}", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), position, new Vector2(CardWidth, CardHeight));
            Image background = UiFactory.Image(card, Color.white, raycast: true);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = theme.panel;
            colors.highlightedColor = theme.panelHover;
            colors.selectedColor = theme.panelHover;
            colors.pressedColor = theme.keyword;
            colors.fadeDuration = 0.05f;
            button.colors = colors;

            RectTransform stripe = UiFactory.Rect(card, "RarityStripe", Vector2.zero, new Vector2(0f, 1f), Vector2.zero,
                Vector2.zero, new Vector2(8f, 0f));
            Image stripeImage = UiFactory.Image(stripe, theme.common);

            Text key = UiFactory.Label(
                UiFactory.Rect(card, "Key", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(24f, 0f), new Vector2(70f, 60f)),
                $"[{index + 1}]", theme.bodySize, theme.gutter, TextAnchor.MiddleLeft);

            const float textLeft = 104f;
            Text code = UiFactory.Label(
                UiFactory.Rect(card, "Code", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(textLeft, -14f), new Vector2(-textLeft - 20f, 48f)),
                "maxHP += 15;", theme.headingSize - 6, theme.keyword, TextAnchor.MiddleLeft);
            Text name = UiFactory.Label(
                UiFactory.Rect(card, "Name", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(textLeft, -64f), new Vector2(-textLeft - 20f, 36f)),
                "Upgrade name", theme.bodySize, theme.text, TextAnchor.MiddleLeft);
            Text description = UiFactory.Label(
                UiFactory.Rect(card, "Description", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(textLeft, -102f), new Vector2(-textLeft - 20f, 34f)),
                "// effect", theme.smallSize, theme.comment, TextAnchor.MiddleLeft);

            var view = card.gameObject.AddComponent<UpgradeChoiceView>();
            EditorAssetUtil.Set(view,
                ("button", button),
                ("codeText", code),
                ("nameText", name),
                ("descriptionText", description),
                ("keyText", key),
                ("rarityStripe", stripeImage),
                ("theme", theme));
            return view;
        }

        // ---------- Title + controls (#22) ----------

        private static readonly Vector2 MenuButtonSize = new Vector2(520f, 72f);

        public static TitleScreen BuildTitle(UiTheme theme, string firstLevelScene)
        {
            Canvas canvas = UiFactory.Canvas("TitleMenu", MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.background);
            var center = new Vector2(0.5f, 0.5f);

            UiFactory.Label(
                UiFactory.Rect(screen, "Comment", center, center, center, new Vector2(0f, 300f), new Vector2(1400f, 50f)),
                "// archive/assist/run_0.exe", theme.bodySize, theme.comment, TextAnchor.MiddleCenter);
            UiFactory.Label(
                UiFactory.Rect(screen, "Title", center, center, center, new Vector2(0f, 190f), new Vector2(1600f, 170f)),
                $"<color={UiTheme.Hex(theme.function)}>Unprompted</color><color={UiTheme.Hex(theme.text)}>()</color>",
                theme.titleSize, theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Label(
                UiFactory.Rect(screen, "Subtitle", center, center, center, new Vector2(0f, 80f), new Vector2(1400f, 50f)),
                $"<color={UiTheme.Hex(theme.stringColor)}>\"Three games. One assistant. No prompt.\"</color>",
                theme.bodySize, theme.text, TextAnchor.MiddleCenter);

            Button play = MenuButton(screen, "PlayButton", "> play();", new Vector2(0f, -40f), theme);
            Button controls = MenuButton(screen, "ControlsButton", "> controls();", new Vector2(0f, -130f), theme);
            Button quit = MenuButton(screen, "QuitButton", "> quit();", new Vector2(0f, -220f), theme);

            UiFactory.Label(
                UiFactory.Rect(screen, "Footer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 30f), new Vector2(1600f, 40f)),
                "// playtest build. mouse or arrows + enter", theme.smallSize, theme.dimText, TextAnchor.MiddleCenter);

            // Controls panel on top of the menu.
            RectTransform panel = UiFactory.Fill(canvas.transform, "ControlsPanel");
            UiFactory.Image(panel, theme.overlay, raycast: true);
            RectTransform window = UiFactory.Rect(panel, "Window", center, center, center, Vector2.zero, new Vector2(1240f, 640f));
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  controls.cfg", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            Text controlsText = UiFactory.Label(
                UiFactory.Rect(window, "ControlsText", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(60f, -TabHeight - 30f), new Vector2(-120f, 440f)),
                "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            controlsText.lineSpacing = 1.2f;
            Button back = UiFactory.Button(window, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);

            var title = canvas.gameObject.AddComponent<TitleScreen>();
            EditorAssetUtil.Set(title,
                ("firstLevelScene", firstLevelScene),
                ("playButton", play),
                ("controlsButton", controls),
                ("quitButton", quit),
                ("controlsPanel", panel.gameObject),
                ("controlsText", controlsText),
                ("controlsBackButton", back));
            panel.gameObject.SetActive(false);
            return title;
        }

        private static Button MenuButton(Transform parent, string name, string label, Vector2 position, UiTheme theme)
        {
            var center = new Vector2(0.5f, 0.5f);
            Button button = UiFactory.Button(parent, name, label, center, position, MenuButtonSize, theme, theme.headingSize - 6,
                TextAnchor.MiddleLeft);
            button.GetComponentInChildren<Text>().color = theme.function;
            return button;
        }
        // ---------- Death and win screens (#23) ----------

        public static RunEndScreen BuildRunEndScreen(UiTheme theme, string titleScene, string restartScene = "")
        {
            Canvas canvas = UiFactory.Canvas("RunEndScreen", MenuOrder + 5, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1240f, 760f));
            UiFactory.Image(window, theme.background, raycast: true);

            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  run_log.txt", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);

            var topLeft = new Vector2(0f, 1f);
            Text title = UiFactory.Label(
                UiFactory.Rect(window, "Title", topLeft, new Vector2(1f, 1f), topLeft, new Vector2(60f, -TabHeight - 30f), new Vector2(-120f, 70f)),
                "Unhandled exception: PlayerDied", theme.headingSize + 8, theme.danger, TextAnchor.MiddleLeft, FontStyle.Bold);
            Text subtitle = UiFactory.Label(
                UiFactory.Rect(window, "Subtitle", topLeft, new Vector2(1f, 1f), topLeft, new Vector2(60f, -TabHeight - 110f), new Vector2(-120f, 70f)),
                "// subtitle", theme.bodySize - 2, theme.comment, TextAnchor.UpperLeft);
            Text stats = UiFactory.Label(
                UiFactory.Rect(window, "Stats", topLeft, new Vector2(1f, 1f), topLeft, new Vector2(60f, -TabHeight - 200f), new Vector2(-120f, 330f)),
                "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            stats.lineSpacing = 1.15f;

            Button restart = UiFactory.Button(window, "RestartButton", "> restart();", new Vector2(0.5f, 0f), new Vector2(-220f, 70f),
                new Vector2(400f, 72f), theme, theme.headingSize - 8);
            restart.GetComponentInChildren<Text>().color = theme.function;
            Button menu = UiFactory.Button(window, "MainMenuButton", "> main_menu();", new Vector2(0.5f, 0f), new Vector2(220f, 70f),
                new Vector2(400f, 72f), theme, theme.headingSize - 8);
            menu.GetComponentInChildren<Text>().color = theme.function;

            var component = canvas.gameObject.AddComponent<RunEndScreen>();
            EditorAssetUtil.Set(component,
                ("root", screen.gameObject),
                ("titleText", title),
                ("subtitleText", subtitle),
                ("statsText", stats),
                ("restartButton", restart),
                ("mainMenuButton", menu),
                ("titleScene", titleScene),
                ("restartScene", restartScene ?? ""),
                ("deathColor", theme.danger),
                ("winColor", theme.win),
                ("keyColor", theme.keyword),
                ("commentColor", theme.comment));
            screen.gameObject.SetActive(false);
            return component;
        }
    }
}
