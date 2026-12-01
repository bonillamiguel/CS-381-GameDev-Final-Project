using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using Game.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Hub
{
    /// <summary>
    /// The Hub terminal: lists ProgressionData.PermanentUpgrades (one row each: code line, level owned / max, next
    /// cost, buy button) and the credits. Buying spends credits and saves (PermanentUpgrades.TryBuy), then he reacts with
    /// that upgrade's line (the Buy Lines entry whose id is "shop-buy-" + the upgrade's Id). After the very first purchase
    /// ever (save flag firstPurchaseSeen) ASSIST follows with First Purchase. Pauses while open; Esc or close() closes it.
    /// </summary>
    public class UpgradeShopScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private ProgressionData progression;
        [SerializeField] private List<Text> rowTexts = new List<Text>();
        [SerializeField] private List<Button> rowButtons = new List<Button>();
        [SerializeField] private Text creditsText;
        [SerializeField] private Button closeButton;
        [SerializeField] private DialogueRunner runner;
        [Tooltip("His reaction per upgrade: the one whose id is Buy Line Prefix + the upgrade's Id (docs/story.md).")]
        [SerializeField] private List<DialogueData> buyLines = new List<DialogueData>();
        [SerializeField] private string buyLinePrefix = "shop-buy-";
        [Tooltip("ASSIST, after his line, only after the first purchase ever.")]
        [SerializeField] private DialogueData firstPurchase;

        [Header("Wording")]
        [SerializeField] private string creditsFormat = "credits = {0};";
        [SerializeField] private string rowFormat = "{0}  <color=#6A9955>// {1}</color>\n<color=#9CDCFE>level</color> = {2}/{3};  {4}";
        [SerializeField] private string costFormat = "<color=#CE9178>cost = {0}</color>";
        [SerializeField] private string maxedText = "<color=#6A9955>// maxed</color>";
        [SerializeField] private string buyLabel = "buy();";
        [SerializeField] private string maxedLabel = "--";

        private bool open;

        public bool IsOpen => open;
        public IReadOnlyList<MetaUpgradeData> Upgrades =>
            progression != null ? progression.PermanentUpgrades : (IReadOnlyList<MetaUpgradeData>)new List<MetaUpgradeData>();

        private void Awake()
        {
            for (int i = 0; i < rowButtons.Count; i++)
            {
                int index = i;
                if (rowButtons[i] != null)
                    rowButtons[i].onClick.AddListener(() => BuyAt(index));
            }
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable() => GameEvents.CreditsChanged += HandleCredits;

        private void OnDisable()
        {
            GameEvents.CreditsChanged -= HandleCredits;
            if (open)
                Close();
        }

        private void HandleCredits(int total, int delta) => Refresh();

        public bool Open()
        {
            if (open || root == null || GamePause.IsPaused)
                return false;
            open = true;
            GamePause.Pause(this);
            root.SetActive(true);
            Refresh();
            if (EventSystem.current != null && rowButtons.Count > 0 && rowButtons[0] != null)
                EventSystem.current.SetSelectedGameObject(rowButtons[0].gameObject);
            return true;
        }

        public void Close()
        {
            if (!open)
                return;
            open = false;
            if (root != null)
                root.SetActive(false);
            GamePause.Resume(this);
        }

        private void Update()
        {
            if (open && (runner == null || !runner.IsPlaying) && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Close();
        }

        public bool BuyAt(int index) => index >= 0 && index < Upgrades.Count && Buy(Upgrades[index]);

        /// <summary>Buys the next level of an upgrade. False if maxed or not enough credits.</summary>
        public bool Buy(MetaUpgradeData upgrade)
        {
            if (!PermanentUpgrades.TryBuy(upgrade))
                return false;
            Refresh();
            DialogueData assist = null;
            if (!SaveSystem.Data.firstPurchaseSeen)
            {
                SaveSystem.Data.firstPurchaseSeen = true;
                SaveSystem.Save();
                assist = firstPurchase;
            }
            if (runner != null && open)
                StartCoroutine(React(LineFor(upgrade), assist)); // the dialogue shows over the shop
            return true;
        }

        /// <summary>His line for this upgrade, or null.</summary>
        public DialogueData LineFor(MetaUpgradeData upgrade)
        {
            if (upgrade == null)
                return null;
            foreach (DialogueData d in buyLines)
                if (d != null && d.Id == buyLinePrefix + upgrade.Id)
                    return d;
            return null;
        }

        private System.Collections.IEnumerator React(DialogueData his, DialogueData assist)
        {
            foreach (DialogueData line in new[] { his, assist })
            {
                if (line == null)
                    continue;
                while (runner.IsPlaying)
                    yield return null;
                runner.Play(line);
            }
        }

        public void Refresh()
        {
            if (creditsText != null)
                creditsText.text = string.Format(creditsFormat, SaveSystem.Data.credits);
            for (int i = 0; i < rowTexts.Count; i++)
            {
                bool used = i < Upgrades.Count && Upgrades[i] != null;
                if (rowTexts[i] != null)
                    rowTexts[i].transform.parent.gameObject.SetActive(used);
                if (!used)
                    continue;
                MetaUpgradeData u = Upgrades[i];
                int level = PermanentUpgrades.LevelOf(u);
                int cost = PermanentUpgrades.NextCost(u);
                string price = cost < 0 ? maxedText : string.Format(costFormat, cost);
                if (rowTexts[i] != null)
                    rowTexts[i].text = string.Format(rowFormat, u.CodeLine, u.DisplayName, level, u.MaxLevel, price);
                if (i < rowButtons.Count && rowButtons[i] != null)
                {
                    rowButtons[i].interactable = PermanentUpgrades.CanBuy(u);
                    Text label = rowButtons[i].GetComponentInChildren<Text>();
                    if (label != null)
                        label.text = cost < 0 ? maxedLabel : buyLabel;
                }
            }
        }
    }
}
