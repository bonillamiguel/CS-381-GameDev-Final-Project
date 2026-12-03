using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Colours, fonts and sizes for every screen, in one asset (Data/UI/UiTheme.asset).
    /// The UI builder reads it when it builds the canvases, and UiFontApplier reads the font names at runtime.
    /// To restyle: change this asset, then run Tools > Playtest > Build Playable Scenes again. See docs/ui.md.
    /// </summary>
    [CreateAssetMenu(fileName = "UiTheme", menuName = "Unprompted/UI Theme")]
    public class UiTheme : ScriptableObject
    {
        [Header("Fonts (installed OS fonts, first one found wins)")]
        [Tooltip("Used for all text. Monospace keeps the code-editor look.")]
        public string[] fontNames = { "Consolas", "Cascadia Mono", "Courier New" };
        public int smallSize = 22;
        public int bodySize = 28;
        public int headingSize = 40;
        public int titleSize = 120;

        [Header("Editor-style colours (dark theme)")]
        public Color background = new Color(0.118f, 0.118f, 0.118f, 0.97f);  // editor body
        public Color panel = new Color(0.145f, 0.145f, 0.149f, 1f);          // tab bar, cards
        public Color panelHover = new Color(0.2f, 0.22f, 0.26f, 1f);
        public Color gutter = new Color(0.52f, 0.52f, 0.52f, 1f);            // line numbers
        public Color overlay = new Color(0f, 0f, 0f, 0.65f);                 // dims the game behind menus
        public Color text = new Color(0.83f, 0.83f, 0.83f, 1f);
        public Color dimText = new Color(0.55f, 0.55f, 0.55f, 1f);
        public Color keyword = new Color(0.34f, 0.61f, 0.84f, 1f);           // blue
        public Color function = new Color(0.86f, 0.86f, 0.67f, 1f);          // yellow
        public Color stringColor = new Color(0.81f, 0.57f, 0.47f, 1f);       // orange
        public Color comment = new Color(0.42f, 0.6f, 0.33f, 1f);            // green
        public Color number = new Color(0.71f, 0.81f, 0.66f, 1f);

        [Header("Game colours")]
        public Color health = new Color(0.9f, 0.25f, 0.3f, 1f);
        public Color dash = new Color(0.3f, 0.85f, 1f, 1f);
        public Color barBack = new Color(0f, 0f, 0f, 0.55f);
        [Tooltip("The dark see-through panel behind every HUD text group, so it reads on light floors too.")]
        public Color hudBacking = new Color(0.08f, 0.08f, 0.09f, 0.88f);
        public Color danger = new Color(1f, 0.3f, 0.3f, 1f);
        public Color win = new Color(0.45f, 0.9f, 0.5f, 1f);

        [Header("Rarity")]
        public Color common = new Color(0.75f, 0.75f, 0.75f, 1f);
        public Color rare = new Color(0.35f, 0.65f, 1f, 1f);
        public Color epic = new Color(0.75f, 0.45f, 1f, 1f);

        public Color RarityColor(Game.Core.UpgradeRarity rarity)
        {
            switch (rarity)
            {
                case Game.Core.UpgradeRarity.Rare: return rare;
                case Game.Core.UpgradeRarity.Epic: return epic;
                default: return common;
            }
        }

        /// <summary>"#RRGGBB" for rich text.</summary>
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
