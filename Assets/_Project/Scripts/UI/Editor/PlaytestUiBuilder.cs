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

            // Weapon and ammo: bottom-right.
            Text weaponText = UiFactory.Label(
                UiFactory.Rect(root, "WeaponText", bottomRight, bottomRight, bottomRight, new Vector2(-Margin, Margin + 52f), new Vector2(900f, 40f)),
                "Debugger", theme.smallSize + 2, theme.function, TextAnchor.LowerRight);
            Text ammoText = UiFactory.Label(
                UiFactory.Rect(root, "AmmoText", bottomRight, bottomRight, bottomRight, new Vector2(-Margin, Margin), new Vector2(900f, 52f)),
                "ammo = 12/12", theme.headingSize, Color.white, TextAnchor.LowerRight);

            var hud = canvas.gameObject.AddComponent<HudController>();
            EditorAssetUtil.Set(hud,
                ("healthFill", healthFill),
                ("healthText", healthText),
                ("dashFill", dashFill),
                ("dashText", dashText),
                ("weaponText", weaponText),
                ("ammoText", ammoText),
                ("normalAmmoColor", theme.text),
                ("lowAmmoColor", theme.danger),
                ("levelText", levelText));
            return hud;
        }
    }
}
