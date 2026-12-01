using System.Text.RegularExpressions;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One choice card on the upgrade screen: the code line (Tech) or quoted human line (Imagination),
    /// the name with a rarity tag, and the effect text. UpgradeScreen fills it with Bind().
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
                nameText.text = $"{upgrade.DisplayName}  <color={UiTheme.Hex(rarityColor)}>[{upgrade.Rarity.ToString().ToUpperInvariant()}]</color>{pool}";
            }
            if (descriptionText != null)
                descriptionText.text = $"// {upgrade.Description}";
            if (keyText != null)
                keyText.text = $"[{index + 1}]";
            if (rarityStripe != null)
                rarityStripe.color = rarityColor;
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
