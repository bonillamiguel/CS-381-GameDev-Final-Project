using System.Collections.Generic;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// archive.index, the bestiary (opened from the Hub desk's menu and the pause menu, which close it with Esc): tabs for
    /// enemies, elites, bosses and fragments; a list of that kind's entries (locked ones show as not archived yet); the
    /// picked entry on the right: sprite, name, area, "archived from", "inspired by", ASSIST's note and his note.
    /// Entries and their text come from BestiaryData (docs/story.md); what's unlocked from the save.
    /// </summary>
    public class BestiaryScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private BestiaryData bestiary;
        [SerializeField] private List<Button> tabButtons = new List<Button>();
        [SerializeField] private List<Button> rowButtons = new List<Button>();
        [SerializeField] private Text countText;
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text metaText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button backButton;

        [Header("Wording")]
        [SerializeField] private List<string> areaNames = new List<string> { "unindexed files", "Cyberjunk 2177", "Elden Necklace", "the Core" };
        [SerializeField] private string lockedRow = "<color=#6A9955>// ???  not archived yet</color>";
        [SerializeField] private string countFormat = "// {0} of {1} archived";
        [SerializeField] private string metaFormat = "<color=#6A9955>// {0}, {1}</color>";
        [SerializeField] private string bodyFormat =
            "<color=#9CDCFE>archived_from</color> = \"{0}\";\n<color=#9CDCFE>inspired_by</color> = \"{1}\";\n\n" +
            "<color=#C586C0>ASSIST:</color> {2}\n\n<color=#4EC9B0>4471:</color> {3}";
        [Tooltip("Fragments (traces real people left in the files): what it is, and what it reminds him of.")]
        [SerializeField] private string fragmentBodyFormat =
            "<color=#9CDCFE>archived_from</color> = \"{0}\";\n<color=#9CDCFE>reminds_him_of</color> = \"{1}\";\n\n" +
            "<color=#C586C0>ASSIST:</color> {2}\n\n<color=#4EC9B0>4471:</color> {3}";
        [SerializeField] private string emptyText = "// pick an entry";

        private readonly List<BestiaryEntryData> shown = new List<BestiaryEntryData>();

        public bool IsOpen => root != null && root.activeSelf;
        public BestiaryKind Tab { get; private set; }
        public BestiaryEntryData Selected { get; private set; }
        public string ShownName => nameText != null ? nameText.text : "";
        public string ShownBody => bodyText != null ? bodyText.text : "";
        public string CountShown => countText != null ? countText.text : "";
        public BestiaryData Bestiary => bestiary;
        public Button BackButton => backButton;
        /// <summary>The tab's entries, in list order.</summary>
        public IReadOnlyList<BestiaryEntryData> Shown => shown;

        private void Awake()
        {
            for (int i = 0; i < tabButtons.Count; i++)
            {
                var kind = (BestiaryKind)i;
                if (tabButtons[i] != null)
                    tabButtons[i].onClick.AddListener(() => ShowTab(kind));
            }
            for (int i = 0; i < rowButtons.Count; i++)
            {
                int index = i;
                if (rowButtons[i] != null)
                    rowButtons[i].onClick.AddListener(() => Select(index));
            }
            if (root != null)
                root.SetActive(false);
        }

        public void Open()
        {
            if (root == null)
                return;
            root.SetActive(true);
            ShowTab(BestiaryKind.Enemy);
        }

        public void Close()
        {
            if (root != null)
                root.SetActive(false);
        }

        public void ShowTab(BestiaryKind kind)
        {
            Tab = kind;
            shown.Clear();
            if (bestiary != null)
                shown.AddRange(bestiary.OfKind(kind));
            for (int i = 0; i < rowButtons.Count; i++)
            {
                Button b = rowButtons[i];
                if (b == null)
                    continue;
                bool exists = i < shown.Count;
                b.gameObject.SetActive(exists);
                if (!exists)
                    continue;
                bool unlocked = bestiary.IsUnlocked(shown[i]);
                b.interactable = unlocked;
                Text label = b.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = unlocked ? $"{shown[i].DisplayName}  <color=#6A9955>// {AreaName(shown[i].Area)}</color>" : lockedRow;
            }
            for (int i = 0; i < tabButtons.Count; i++)
                if (tabButtons[i] != null)
                    tabButtons[i].GetComponent<Image>().color = i == (int)kind ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.55f);
            int found = 0, total = 0;
            if (bestiary != null)
                foreach (BestiaryEntryData e in bestiary.Entries)
                {
                    total++;
                    if (bestiary.IsUnlocked(e))
                        found++;
                }
            if (countText != null)
                countText.text = string.Format(countFormat, found, total);
            ShowEntry(null);
            Button first = rowButtons.Find(r => r != null && r.gameObject.activeSelf && r.interactable);
            Button tab = (int)kind < tabButtons.Count ? tabButtons[(int)kind] : null;
            if (EventSystem.current != null && (first ?? tab ?? backButton) != null)
                EventSystem.current.SetSelectedGameObject((first ?? tab ?? backButton).gameObject);
        }

        /// <summary>Shows the tab's entry at index. False if it's locked or missing.</summary>
        public bool Select(int index)
        {
            if (index < 0 || index >= shown.Count || !bestiary.IsUnlocked(shown[index]))
                return false;
            ShowEntry(shown[index]);
            return true;
        }

        private string AreaName(int area) => area >= 0 && area < areaNames.Count ? areaNames[area] : "";

        private void ShowEntry(BestiaryEntryData entry)
        {
            Selected = entry;
            if (icon != null)
            {
                icon.enabled = entry != null && entry.Sprite != null;
                icon.sprite = entry != null ? entry.Sprite : null;
                icon.color = entry != null ? entry.Tint : Color.white;
            }
            if (nameText != null)
                nameText.text = entry != null ? entry.DisplayName : "";
            if (metaText != null)
                metaText.text = entry != null ? string.Format(metaFormat, entry.Kind.ToString().ToLowerInvariant(), AreaName(entry.Area)) : "";
            if (bodyText != null)
                bodyText.text = entry != null
                    ? string.Format(entry.Kind == BestiaryKind.Fragment ? fragmentBodyFormat : bodyFormat,
                        entry.ArchivedFrom, entry.SecondField, entry.AssistNote, entry.PlayerNote)
                    : emptyText;
        }
    }
}
