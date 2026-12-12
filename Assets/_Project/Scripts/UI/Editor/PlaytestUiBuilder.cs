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
        private const float SpecialBarWidth = 300f;
        private const float BarHeight = 10f;

        // ---------- HUD (#21) ----------

        /// <summary>
        /// Every HUD text group sits on a semi-transparent dark panel (theme hudBacking) that sizes itself to its
        /// contents (layout groups), so the text reads on any floor: status top-left (HP, dash, cooldown rows),
        /// level top-right, vitals and toast top centre (hidden with their text), weapon/special/ammo bottom-right.
        /// </summary>
        public static HudController BuildHud(UiTheme theme)
        {
            Canvas canvas = UiFactory.Canvas("HUD", HudOrder, theme);
            Transform root = canvas.transform;
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);
            var topCenter = new Vector2(0.5f, 1f);
            var bottomRight = new Vector2(1f, 0f);
            float pad = UiFactory.PanelPadding;

            // Status, top-left: HP bar (text on top), dash text + bar, then the cooldown rows (flask, upgrade timers),
            // each a text + thin bar, hidden until used. Hidden rows take no space.
            RectTransform status = UiFactory.Panel(root, "StatusPanel", topLeft, new Vector2(Margin - pad, -Margin + pad),
                vertical: true, TextAnchor.UpperLeft, theme);
            RectTransform healthFill = UiFactory.LayoutBar(status, "HealthBar", new Vector2(460f, 40f), theme.health, theme.barBack);
            Text healthText = UiFactory.Label(healthFill.parent, "HealthText", "hp = 100/100", theme.bodySize, Color.white,
                TextAnchor.MiddleLeft, inset: 12f);
            Text dashText = UiFactory.LayoutLabel(status, "DashText", "dash = 1/1", theme.smallSize + 2, theme.dash, TextAnchor.MiddleLeft);
            RectTransform dashFill = UiFactory.LayoutBar(status, "DashBar", new Vector2(260f, BarHeight), theme.dash, theme.barBack);
            var abilityTexts = new List<Text>();
            var abilityFills = new List<RectTransform>();
            for (int i = 0; i < AbilityRows; i++)
            {
                abilityTexts.Add(UiFactory.LayoutLabel(status, $"AbilityText{i}", "flask = 1/1 [E]", theme.smallSize,
                    theme.function, TextAnchor.MiddleLeft));
                abilityFills.Add(UiFactory.LayoutBar(status, $"AbilityBar{i}", new Vector2(200f, BarHeight), theme.function, theme.barBack));
            }

            // Level: top-right.
            RectTransform levelPanel = UiFactory.Panel(root, "LevelPanel", topRight, new Vector2(-Margin + pad, -Margin + pad),
                vertical: false, TextAnchor.UpperRight, theme);
            Text levelText = UiFactory.LayoutLabel(levelPanel, "LevelText", "level 1", theme.bodySize, theme.comment, TextAnchor.UpperRight);

            // Credits (meta currency): top-right, under the level.
            RectTransform creditsPanel = UiFactory.Panel(root, "CreditsPanel", topRight, new Vector2(-Margin + pad, -Margin + pad - 64f),
                vertical: false, TextAnchor.UpperRight, theme);
            Text creditsText = UiFactory.LayoutLabel(creditsPanel, "CreditsText", "credits = 0;", theme.smallSize + 2, theme.function, TextAnchor.UpperRight);

            // Suspicion (#36): under the credits.
            RectTransform suspicionPanel = UiFactory.Panel(root, "SuspicionPanel", topRight, new Vector2(-Margin + pad, -Margin + pad - 118f),
                vertical: false, TextAnchor.UpperRight, theme);
            Text suspicionText = UiFactory.LayoutLabel(suspicionPanel, "SuspicionText", "suspicion = 0;", theme.smallSize + 2, theme.function, TextAnchor.UpperRight);

            // Vitals timer (final fight only): top centre.
            RectTransform vitalsPanel = UiFactory.Panel(root, "VitalsPanel", topCenter, new Vector2(0f, -Margin + pad),
                vertical: false, TextAnchor.UpperCenter, theme);
            Text vitalsText = UiFactory.LayoutLabel(vitalsPanel, "VitalsText", "vitals = 3:00;", theme.headingSize, theme.text,
                TextAnchor.UpperCenter, FontStyle.Bold);
            vitalsPanel.gameObject.SetActive(false);

            // Toast: top centre, under the vitals timer.
            RectTransform toastPanel = UiFactory.Panel(root, "ToastPanel", topCenter, new Vector2(0f, -Margin - 80f),
                vertical: false, TextAnchor.UpperCenter, theme);
            Text toastText = UiFactory.LayoutLabel(toastPanel, "ToastText", "", theme.bodySize, theme.stringColor, TextAnchor.UpperCenter);
            toastPanel.gameObject.SetActive(false);

            // Weapon, bottom-right: the weapons carried (the one in hand marked), the weapon name with the special's
            // cooldown (text + bar) to its right, the ammo line, and the reload bar under it (only while reloading).
            RectTransform weaponPanel = UiFactory.Panel(root, "WeaponPanel", bottomRight, new Vector2(-Margin + pad, Margin - pad),
                vertical: true, TextAnchor.LowerRight, theme);
            Text weaponsText = UiFactory.LayoutLabel(weaponPanel, "WeaponsText", "[Debugger]", theme.smallSize, theme.text,
                TextAnchor.MiddleRight);
            RectTransform weaponLine = UiFactory.Group(weaponPanel, "WeaponLine", vertical: false, TextAnchor.MiddleRight, spacing: 24f);
            Text weaponText = UiFactory.LayoutLabel(weaponLine, "WeaponText", "Debugger", theme.smallSize + 2, theme.function, TextAnchor.MiddleRight);
            RectTransform specialGroup = UiFactory.Group(weaponLine, "Special", vertical: true, TextAnchor.MiddleRight, spacing: 4f);
            Text specialText = UiFactory.LayoutLabel(specialGroup, "SpecialText", "special = ready", theme.smallSize + 2,
                theme.function, TextAnchor.MiddleRight);
            RectTransform specialFill = UiFactory.LayoutBar(specialGroup, "SpecialBar", new Vector2(SpecialBarWidth, BarHeight),
                theme.function, theme.barBack);
            Text ammoText = UiFactory.LayoutLabel(weaponPanel, "AmmoText", "ammo = 12/12", theme.headingSize, Color.white, TextAnchor.LowerRight);
            RectTransform reloadFill = UiFactory.LayoutBar(weaponPanel, "ReloadBar", new Vector2(SpecialBarWidth, BarHeight),
                theme.danger, theme.barBack);

            var hud = canvas.gameObject.AddComponent<HudController>();
            EditorAssetUtil.Set(hud,
                ("healthFill", healthFill),
                ("healthText", healthText),
                ("dashFill", dashFill),
                ("dashText", dashText),
                ("weaponText", weaponText),
                ("weaponsText", weaponsText),
                ("otherWeaponColor", theme.dimText),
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
                ("creditsText", creditsText),
                ("suspicionText", suspicionText),
                ("suspicion", Game.Meta.EditorTools.MetaAssetBuilder.Suspicion()),
                ("toastText", toastText),
                ("toastPanel", toastPanel.gameObject),
                ("vitalsText", vitalsText),
                ("vitalsPanel", vitalsPanel.gameObject),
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
            // Look pass 3: the cards pop in one after another as the screen opens (unscaled: the game is paused).
            EditorAssetUtil.Set(card.gameObject.AddComponent<Game.Art.PopIn>(),
                ("unscaledTime", true), ("delay", 0.07f * index), ("time", 0.3f), ("overshoot", 1.7f));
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

        // ---------- Build screen (#108) ----------

        private static readonly Vector2 BuildWindowSize = new Vector2(1860f, 980f);
        private const float BuildColumnGap = 24f;
        private static readonly float[] BuildColumnWidths = { 560f, 820f, 420f }; // weapons, upgrades (2 halves), stats

        /// <summary>
        /// Tab screen: covers the game and the HUD with the editor-dark background (so nothing shows through, on any
        /// floor) and shows a BuildPanel. Sorted just under the other menus, so an upgrade screen that opens on top of it
        /// stays visible.
        /// </summary>
        public static BuildScreen BuildBuildScreen(UiTheme theme)
        {
            Canvas canvas = UiFactory.Canvas("BuildScreen", MenuOrder - 1, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.background, raycast: true); // hides the game and HUD, blocks clicks
            BuildPanel panel = BuildBuildPanel(screen, theme);

            var component = canvas.gameObject.AddComponent<BuildScreen>();
            EditorAssetUtil.Set(component,
                ("root", screen.gameObject),
                ("panel", panel));
            screen.gameObject.SetActive(false);
            return component;
        }

        /// <summary>
        /// The reusable build panel (weapons | upgrades in two halves | stats), centred in the parent. Each column is a
        /// dark see-through panel like the HUD's (theme hudBacking). Another screen (e.g. the pause menu, #51) can call
        /// this to show the same panel.
        /// </summary>
        public static BuildPanel BuildBuildPanel(Transform parent, UiTheme theme)
        {
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(parent, "BuildPanel", center, center, center, Vector2.zero, BuildWindowSize);

            RectTransform header = UiFactory.Rect(window, "Header", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(header, theme.hudBacking);
            UiFactory.Label(header, "Title",
                $"<color={UiTheme.Hex(theme.keyword)}>{{}}</color>  build.json   <color={UiTheme.Hex(theme.comment)}>// the game is paused</color>",
                theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 16f);
            UiFactory.Label(header, "Hint", "// [Tab] or [Esc] to close", theme.smallSize, theme.comment,
                TextAnchor.MiddleRight, inset: 16f);

            string[] titles = { "weapons", "upgrades", "stats" };
            var bodies = new RectTransform[3];
            float total = BuildColumnGap * (BuildColumnWidths.Length - 1);
            foreach (float w in BuildColumnWidths)
                total += w;
            float x = (BuildWindowSize.x - total) / 2f;
            float top = -TabHeight - BuildColumnGap;
            for (int i = 0; i < 3; i++)
            {
                RectTransform column = UiFactory.Rect(window, $"Column_{titles[i]}", new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                column.offsetMin = new Vector2(x, 0f);
                column.offsetMax = new Vector2(x + BuildColumnWidths[i], top);
                UiFactory.Image(column, theme.hudBacking);
                UiFactory.Label(
                    UiFactory.Rect(column, "Title", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                        new Vector2(0f, -12f), new Vector2(-32f, 40f)),
                    $"<color={UiTheme.Hex(theme.comment)}>// {titles[i]}</color>", theme.bodySize, theme.text, TextAnchor.MiddleLeft);
                RectTransform body = UiFactory.Fill(column, "Body");
                body.offsetMin = new Vector2(16f, 16f);
                body.offsetMax = new Vector2(-16f, -64f);
                bodies[i] = body;
                x += BuildColumnWidths[i] + BuildColumnGap;
            }

            Text weapons = BuildText(bodies[0], theme.smallSize, theme);
            Text stats = BuildText(bodies[2], theme.smallSize, theme);
            // Upgrades: two halves side by side (a long list is split between them).
            RectTransform leftHalf = UiFactory.Rect(bodies[1], "Left", Vector2.zero, new Vector2(0.5f, 1f), center, Vector2.zero, Vector2.zero);
            leftHalf.offsetMax = new Vector2(-8f, 0f);
            RectTransform rightHalf = UiFactory.Rect(bodies[1], "Right", new Vector2(0.5f, 0f), Vector2.one, center, Vector2.zero, Vector2.zero);
            rightHalf.offsetMin = new Vector2(8f, 0f);
            Text upgradesLeft = BuildText(leftHalf, theme.smallSize - 2, theme);
            Text upgradesRight = BuildText(rightHalf, theme.smallSize - 2, theme);

            var panel = window.gameObject.AddComponent<BuildPanel>();
            EditorAssetUtil.Set(panel,
                ("weaponsText", weapons),
                ("upgradesText", upgradesLeft),
                ("upgradesTextRight", upgradesRight),
                ("statsText", stats),
                ("theme", theme));
            return panel;
        }

        /// <summary>A rich-text block on the rect that shrinks (best fit) rather than run off its panel.</summary>
        private static Text BuildText(RectTransform rt, int size, UiTheme theme)
        {
            Text text = UiFactory.Label(rt, "", size, theme.text, TextAnchor.UpperLeft);
            text.lineSpacing = 1.1f;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            return text;
        }

        // ---------- Title + controls (#22) ----------

        private static readonly Vector2 MenuButtonSize = new Vector2(520f, 72f);

        /// <summary>
        /// The title menu: continue / new_game / controls / settings / quit, a "wipe the save?" confirm panel, the controls
        /// panel and the settings panel (SettingsPanelBuilder, the same window as the pause menu's).
        /// </summary>
        public static TitleScreen BuildTitle(UiTheme theme, Game.Meta.ProgressionData progression, Game.Core.DialogueData controlsData)
        {
            Canvas canvas = UiFactory.Canvas("TitleMenu", MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.background);
            var center = new Vector2(0.5f, 0.5f);
            // S8 item 12: the animated data-center skyline behind the menu (built at runtime by TitleSkyline).
            RectTransform skylineRect = UiFactory.Fill(screen, "Skyline");
            var skyline = skylineRect.gameObject.AddComponent<TitleSkyline>();

            UiFactory.Label(
                UiFactory.Rect(screen, "Comment", center, center, center, new Vector2(0f, 390f), new Vector2(1400f, 50f)),
                "// Prompt // Archive Division, floor 31 // 2241", theme.bodySize, theme.comment, TextAnchor.MiddleCenter);
            Text titleText = UiFactory.Label(
                UiFactory.Rect(screen, "Title", center, center, center, new Vector2(0f, 280f), new Vector2(1600f, 170f)),
                $"<color={UiTheme.Hex(theme.function)}>Unprompted</color><color={UiTheme.Hex(theme.text)}>()</color>",
                theme.titleSize, theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            // S8 build 2: plain block silhouettes (the Kenney building cells had holes the horizon glow showed through).
            EditorAssetUtil.Set(skyline, ("square", PlaceholderSprites.Get(PlaceholderShape.Square)), ("title", titleText.rectTransform),
                ("skyline", Game.Art.EditorTools.SkylineBuilder.Load())); // look pass 2: the shared skyline
            UiFactory.Label(
                UiFactory.Rect(screen, "Subtitle", center, center, center, new Vector2(0f, 170f), new Vector2(1400f, 50f)),
                $"<color={UiTheme.Hex(theme.stringColor)}>\"In Prompt's world, nothing happens unprompted.\"</color>",
                theme.bodySize, theme.text, TextAnchor.MiddleCenter);

            Button cont = MenuButton(screen, "ContinueButton", "> continue();", new Vector2(0f, 70f), theme);
            Button newGame = MenuButton(screen, "NewGameButton", "> new_game();", new Vector2(0f, -20f), theme);
            Button controls = MenuButton(screen, "ControlsButton", "> controls();", new Vector2(0f, -110f), theme);
            Button settingsButton = MenuButton(screen, "SettingsButton", "> settings();", new Vector2(0f, -200f), theme);
            Button quit = MenuButton(screen, "QuitButton", "> quit();", new Vector2(0f, -290f), theme);

            UiFactory.Label(
                UiFactory.Rect(screen, "Footer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 30f), new Vector2(1600f, 40f)),
                "// mouse recommended    // menus: mouse or arrows + enter", theme.smallSize, theme.dimText, TextAnchor.MiddleCenter);

            // Windows over the menu are fully opaque: through theme.background (97%) the menu's text showed behind theirs.
            Color opaqueWindow = theme.background;
            opaqueWindow.a = 1f;

            // New game confirm.
            RectTransform confirm = UiFactory.Fill(canvas.transform, "ConfirmPanel");
            UiFactory.Image(confirm, theme.overlay, raycast: true);
            RectTransform confirmWindow = UiFactory.Rect(confirm, "Window", center, center, center, Vector2.zero, new Vector2(1000f, 360f));
            UiFactory.Image(confirmWindow, opaqueWindow, raycast: true);
            UiFactory.Label(
                UiFactory.Rect(confirmWindow, "Question", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -40f),
                    new Vector2(-80f, 150f)),
                $"<color={UiTheme.Hex(theme.keyword)}>new_game</color>();  <color={UiTheme.Hex(theme.comment)}>// this deletes your save: " +
                "credits, permanent upgrades, unlocked levels.</color>\nStart over?",
                theme.bodySize, theme.text, TextAnchor.UpperCenter);
            Button yes = UiFactory.Button(confirmWindow, "YesButton", "> yes, wipe it", new Vector2(0.5f, 0f), new Vector2(-220f, 70f),
                new Vector2(380f, 72f), theme, theme.headingSize - 10);
            yes.GetComponentInChildren<Text>().color = theme.danger;
            Button no = UiFactory.Button(confirmWindow, "NoButton", "> no  [Esc]", new Vector2(0.5f, 0f), new Vector2(220f, 70f),
                new Vector2(380f, 72f), theme, theme.headingSize - 10);
            no.GetComponentInChildren<Text>().color = theme.function;

            // Controls panel on top of the menu.
            RectTransform panel = UiFactory.Fill(canvas.transform, "ControlsPanel");
            UiFactory.Image(panel, theme.overlay, raycast: true);
            RectTransform window = UiFactory.Rect(panel, "Window", center, center, center, Vector2.zero, new Vector2(1240f, 860f));
            UiFactory.Image(window, opaqueWindow, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, TabHeight));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  controls.cfg", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            Text controlsText = UiFactory.Label(
                UiFactory.Rect(window, "ControlsText", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(60f, -TabHeight - 24f), new Vector2(-120f, 640f)),
                "", theme.bodySize - 2, theme.text, TextAnchor.UpperLeft);
            controlsText.lineSpacing = 1.1f;
            Button back = UiFactory.Button(window, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);

            // Settings panel on top of the menu.
            RectTransform settingsOverlay = UiFactory.Fill(canvas.transform, "SettingsOverlay");
            UiFactory.Image(settingsOverlay, theme.overlay, raycast: true);
            SettingsPanel settings = SettingsPanelBuilder.Build(settingsOverlay, theme, opaqueWindow, out Button settingsBack);

            var title = canvas.gameObject.AddComponent<TitleScreen>();
            EditorAssetUtil.Set(title,
                ("progression", progression),
                ("continueButton", cont),
                ("newGameButton", newGame),
                ("controlsButton", controls),
                ("settingsButton", settingsButton),
                ("quitButton", quit),
                ("confirmPanel", confirm.gameObject),
                ("confirmYesButton", yes),
                ("confirmNoButton", no),
                ("controlsPanel", panel.gameObject),
                ("controlsText", controlsText),
                ("controlsBackButton", back),
                ("controls", controlsData),
                ("gamepadControls", Game.Story.EditorTools.StoryImporter.Get("controls-gamepad")), // stretch #10
                ("settingsPanel", settingsOverlay.gameObject),
                ("settings", settings),
                ("settingsBackButton", settingsBack));
            panel.gameObject.SetActive(false);
            settingsOverlay.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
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
        // ---------- Minimap (#43) ----------

        /// <summary>Bottom-left: a dark panel with one square per room (MinimapView).</summary>
        public static MinimapView BuildMinimap(UiTheme theme, Game.Dungeon.FloorGenerator generator)
        {
            Canvas canvas = UiFactory.Canvas("Minimap", HudOrder, theme);
            var bottomLeft = new Vector2(0f, 0f);
            // Small, tucked in the corner, and fades out while the player or an enemy is behind it (MinimapView).
            RectTransform panel = UiFactory.Rect(canvas.transform, "MinimapPanel", bottomLeft, bottomLeft, bottomLeft,
                new Vector2(Margin, Margin), new Vector2(240f, 180f));
            UiFactory.Image(panel, theme.hudBacking);
            var fade = panel.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            fade.interactable = false;
            RectTransform container = UiFactory.Fill(panel, "Rooms", 8f);
            var minimap = canvas.gameObject.AddComponent<MinimapView>();
            EditorAssetUtil.Set(minimap, ("generator", generator), ("container", container),
                ("cellSize", 18f), ("gap", 4f), ("fadeGroup", fade),
                ("currentColor", theme.dash), ("bossColor", theme.epic), ("fragmentColor", theme.function));
            return minimap;
        }

        // ---------- Fragment rooms (#40) ----------

        /// <summary>Pick 1 of 2 imagination upgrades (their human line, no code), or leave().</summary>
        public static FragmentScreen BuildFragmentScreen(UiTheme theme, Game.Upgrades.UpgradeManager upgrades)
        {
            Canvas canvas = UiFactory.Canvas("FragmentScreen", MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, new Color(0.02f, 0.04f, 0.08f, 0.8f), raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1300f, 720f));
            UiFactory.Image(window, theme.background, raycast: true);
            Text heading = UiFactory.Label(
                UiFactory.Rect(window, "Heading", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(-80f, 70f)),
                "<color=#6A9955>// a fragment of something someone imagined. take one?</color>", theme.bodySize, theme.text, TextAnchor.MiddleCenter);
            var buttons = new List<Button>();
            var texts = new List<Text>();
            for (int i = 0; i < 2; i++)
            {
                Button card = UiFactory.Button(window, $"Choice{i}", "", new Vector2(0.5f, 1f), new Vector2(0f, -200f - i * 210f),
                    new Vector2(1160f, 180f), theme, theme.bodySize, TextAnchor.MiddleLeft);
                Text label = card.GetComponentInChildren<Text>();
                label.color = theme.stringColor;
                buttons.Add(card);
                texts.Add(label);
            }
            Text empty = UiFactory.Label(
                UiFactory.Rect(window, "Empty", center, center, center, new Vector2(0f, 40f), new Vector2(1100f, 120f)),
                "<color=#6A9955>// nothing left here. someone already took it.</color>", theme.bodySize, theme.text, TextAnchor.MiddleCenter);
            Button leave = UiFactory.Button(window, "LeaveButton", "> leave();", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);
            leave.GetComponentInChildren<Text>().color = theme.function;
            var component = canvas.gameObject.AddComponent<FragmentScreen>();
            EditorAssetUtil.Set(component, ("root", screen.gameObject), ("upgrades", upgrades), ("choiceButtons", buttons),
                ("choiceTexts", texts), ("leaveButton", leave), ("emptyText", empty), ("heading", heading.gameObject));
            empty.gameObject.SetActive(false);
            screen.gameObject.SetActive(false);
            return component;
        }

        /// <summary>Shop rooms (stretch #9): three item rows, the credits, a status line, leave().</summary>
        public static ShopScreen BuildShopScreen(UiTheme theme, Game.Upgrades.UpgradeManager upgrades)
        {
            Canvas canvas = UiFactory.Canvas("ShopScreen", MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, new Color(0.08f, 0.06f, 0.02f, 0.8f), raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1300f, 820f));
            UiFactory.Image(window, theme.background, raycast: true);
            UiFactory.Label(
                UiFactory.Rect(window, "Heading", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(-80f, 70f)),
                "<color=#6A9955>// shop.exe: somebody left a vending machine running. it takes credits.</color>", theme.bodySize, theme.text,
                TextAnchor.MiddleCenter);
            Text credits = UiFactory.Label(
                UiFactory.Rect(window, "Credits", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -100f), new Vector2(600f, 50f)),
                "credits = 0;", theme.bodySize, theme.function, TextAnchor.MiddleLeft);
            var buttons = new List<Button>();
            var texts = new List<Text>();
            for (int i = 0; i < 3; i++)
            {
                Button row = UiFactory.Button(window, $"Item{i}", "", new Vector2(0.5f, 1f), new Vector2(0f, -240f - i * 160f),
                    new Vector2(1160f, 140f), theme, theme.bodySize - 2, TextAnchor.MiddleLeft);
                Text label = row.GetComponentInChildren<Text>();
                label.color = theme.stringColor;
                buttons.Add(row);
                texts.Add(label);
            }
            Text status = UiFactory.Label(
                UiFactory.Rect(window, "Status", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(-140f, 44f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.MiddleCenter);
            Button leave = UiFactory.Button(window, "LeaveButton", "> leave();  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(400f, 64f), theme);
            leave.GetComponentInChildren<Text>().color = theme.function;
            // S5 playtest: the kiosk's prompt (bottom centre, like the read prompt), shown while the shop is closed.
            RectTransform kioskPanel = UiFactory.Panel(canvas.transform, "KioskPrompt", new Vector2(0.5f, 0f), new Vector2(0f, 200f),
                vertical: false, TextAnchor.MiddleCenter, theme);
            Text kioskText = UiFactory.LayoutLabel(kioskPanel, "PromptText", "[E] shop.open();", theme.bodySize, theme.text,
                TextAnchor.MiddleCenter);
            kioskPanel.gameObject.SetActive(false);
            var component = canvas.gameObject.AddComponent<ShopScreen>();
            EditorAssetUtil.Set(component, ("root", screen.gameObject), ("upgrades", upgrades), ("itemButtons", buttons),
                ("itemTexts", texts), ("creditsText", credits), ("statusText", status), ("leaveButton", leave),
                ("interactAction", EditorAssetUtil.ActionRef("Player/Interact")), ("kioskPromptPanel", kioskPanel.gameObject),
                ("kioskPromptText", kioskText));
            screen.gameObject.SetActive(false);
            return component;
        }

        // ---------- Tutorial prompts (#50) ----------

        /// <summary>One prompt at a time, bottom centre above the weapon panel's height, on a dark panel.</summary>
        public static TutorialPrompts BuildTutorial(UiTheme theme, Game.Core.DialogueData prompts)
        {
            Canvas canvas = UiFactory.Canvas("Tutorial", HudOrder + 1, theme);
            RectTransform panel = UiFactory.Panel(canvas.transform, "TutorialPanel", new Vector2(0.5f, 0f), new Vector2(0f, 170f),
                vertical: false, TextAnchor.MiddleCenter, theme);
            Text text = UiFactory.LayoutLabel(panel, "PromptText", "// move: W A S D", theme.headingSize - 6, theme.function,
                TextAnchor.MiddleCenter);
            var tutorial = canvas.gameObject.AddComponent<TutorialPrompts>();
            EditorAssetUtil.Set(tutorial, ("prompts", prompts), ("panel", panel.gameObject), ("promptText", text),
                ("gamepadPrompts", Game.Story.EditorTools.StoryImporter.Get("tutorial-prompts-gamepad"))); // stretch #10
            panel.gameObject.SetActive(false);
            return tutorial;
        }

        // ---------- First-run controls card (S22) ----------

        /// <summary>A window over the dimmed game with the core controls (ControlsCard), closed with got_it().</summary>
        public static ControlsCard BuildControlsCard(UiTheme theme, Game.Core.DialogueData card, Game.Core.DialogueData gamepadCard)
        {
            Canvas canvas = UiFactory.Canvas("ControlsCard", MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1000f, 700f));
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 52f));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  controls.md", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            Text text = UiFactory.Label(
                UiFactory.Rect(window, "CardText", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f),
                    new Vector2(60f, -80f), new Vector2(-120f, 480f)),
                "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            text.lineSpacing = 1.1f;
            Button close = UiFactory.Button(window, "CloseButton", "> got_it();  [Space]", new Vector2(0.5f, 0f),
                new Vector2(0f, 60f), new Vector2(420f, 64f), theme);
            var component = canvas.gameObject.AddComponent<ControlsCard>();
            EditorAssetUtil.Set(component, ("card", card), ("gamepadCard", gamepadCard), ("root", screen.gameObject),
                ("cardText", text), ("closeButton", close));
            screen.gameObject.SetActive(false);
            return component;
        }

        // ---------- Death and win screens (#23) ----------

        public static RunEndScreen BuildRunEndScreen(UiTheme theme, string titleScene, string restartScene = "")
        {
            Canvas canvas = UiFactory.Canvas("RunEndScreen", MenuOrder + 5, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1240f, 900f));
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
                UiFactory.Rect(window, "Stats", topLeft, new Vector2(1f, 1f), topLeft, new Vector2(60f, -TabHeight - 190f), new Vector2(-120f, 470f)),
                "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            stats.lineSpacing = 1.15f;

            // After a run he sleeps; the next day is a work day, then home (script v2).
            Button restart = UiFactory.Button(window, "RestartButton", "> sleep();", new Vector2(0.5f, 0f), new Vector2(-220f, 70f),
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
                ("commentColor", theme.comment),
                ("suspicion", Game.Meta.EditorTools.MetaAssetBuilder.Suspicion()),
                ("deathLines", Game.Story.EditorTools.StoryImporter.Get("death-lines")));
            screen.gameObject.SetActive(false);
            return component;
        }
    }
}
