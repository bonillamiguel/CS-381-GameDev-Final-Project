using System.Text.RegularExpressions;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One choice card on the upgrade screen: the code line (Tech) or quoted human line (Imagination),
    /// the name with a rarity tag and how many you own ("// owned: 1 -> 2 (max 3)" for stackable upgrades,
    /// "// unique" otherwise), and the effect text. UpgradeScreen fills it with Bind(), or BindFallback() for the
    /// card offered when no upgrade is left (texts come from the UpgradeScreen's fields).
    /// </summary>
    public class UpgradeChoiceView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text codeText;
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text keyText;
        [SerializeField] private Image rarityStripe;
        [SerializeField] private UiTheme theme;
        [Tooltip("{0} = copies owned now, {1} = after taking this one, {2} = max copies.")]
        [SerializeField] private string ownedFormat = "// owned: {0} -> {1} (max {2})";
        [SerializeField] private string uniqueText = "// unique";

        // One pass, so the colour tags it inserts are never matched again.
        private static readonly Regex Tokens = new Regex(@"(?<num>(?<![\w.])\d+(\.\d+)?)|(?<op>\*=|\+=|-=|=)");

        public Button Button => button;
        public UpgradeData Upgrade { get; private set; }

        public void Bind(UpgradeData upgrade, int index)
        {
            Upgrade = upgrade;
            gameObject.SetActive(upgrade != null);
            if (upgrade == null || theme == null)
                return;

            Color rarityColor = theme.RarityColor(upgrade.Rarity);
            bool imagination = upgrade.Pool == UpgradePool.Imagination;

            if (codeText != null)
                codeText.text = imagination ? ImaginationLine(upgrade.CodeLine) : HighlightCode(upgrade.CodeLine);
            if (nameText != null)
            {
                string pool = imagination ? $"  <color={UiTheme.Hex(theme.stringColor)}>// imagination</color>" : "";
                nameText.text = $"{upgrade.DisplayName}  <color={UiTheme.Hex(rarityColor)}>[{upgrade.Rarity.ToString().ToUpperInvariant()}]</color>{pool}" +
                                $"  <color={UiTheme.Hex(theme.comment)}>{StackText(upgrade)}</color>";
            }
            if (descriptionText != null)
                descriptionText.text = $"// {upgrade.Description}";
            if (keyText != null)
                keyText.text = $"[{index + 1}]";
            if (rarityStripe != null)
                rarityStripe.color = rarityColor;
        }

        /// <summary>A card that isn't an upgrade (the fallback when nothing is left): code line, name, description.</summary>
        public void BindFallback(string code, string title, string description, int index)
        {
            Upgrade = null;
            gameObject.SetActive(true);
            if (theme == null)
                return;
            if (codeText != null)
                codeText.text = HighlightCode(code);
            if (nameText != null)
                nameText.text = title;
            if (descriptionText != null)
                descriptionText.text = description;
            if (keyText != null)
                keyText.text = $"[{index + 1}]";
            if (rarityStripe != null)
                rarityStripe.color = theme.win;
        }

        /// <summary>"// owned: 1 -> 2 (max 3)" for a stackable upgrade, "// unique" for a unique one.</summary>
        public string StackText(UpgradeData upgrade)
        {
            if (upgrade.IsUnique)
                return uniqueText;
            int owned = RunStats.Current.CountOf(upgrade);
            return string.Format(ownedFormat, owned, owned + 1, upgrade.MaxStacks);
        }

        private string HighlightCode(string code)
        {
            if (string.IsNullOrEmpty(code))
                return "";
            string result = Tokens.Replace(code, m => m.Groups["num"].Success
                ? $"<color={UiTheme.Hex(theme.number)}>{m.Value}</color>"
                : $"<color={UiTheme.Hex(theme.text)}>{m.Value}</color>");
            return $"<color={UiTheme.Hex(theme.keyword)}>{result}</color>";
        }

        private string ImaginationLine(string line) =>
            $"<color={UiTheme.Hex(theme.stringColor)}>\"{line}\"</color>";
    }
}
