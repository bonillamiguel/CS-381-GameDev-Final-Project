using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using Game.Upgrades;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Fragment side rooms (#40): the first time the player enters a Reward room, this offers Choices imagination
    /// upgrades from the floor's Fragment Upgrades (only here, never after combat rooms), each shown as its short human
    /// line instead of code. Picking one applies it through the UpgradeManager (UpgradePicked + FragmentCollected, which
    /// raises suspicion). leave() closes it without picking. Pauses while open.
    /// </summary>
    public class FragmentScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private UpgradeManager upgrades;
        [SerializeField] private List<Button> choiceButtons = new List<Button>();
        [SerializeField] private List<Text> choiceTexts = new List<Text>();
        [SerializeField] private Button leaveButton;
        [SerializeField] private Text emptyText;
        [Tooltip("The \"take one?\" heading: hidden when nothing is offered (emptyText shows instead).")]
        [SerializeField] private GameObject heading;
        [SerializeField, Min(1)] private int choices = 2;
        [SerializeField] private string choiceFormat = "<size=36>\"{0}\"</size>\n<color=#6A9955>// {1}: {2}</color>";

        private FloorData floor;
        private readonly HashSet<GameObject> visited = new HashSet<GameObject>();
        private readonly List<UpgradeData> offer = new List<UpgradeData>();
        private bool open;

        public bool IsOpen => open;
        /// <summary>The "take one?" heading is showing (smoke test: hidden when nothing is offered).</summary>
        public bool HeadingShown => heading != null && heading.activeSelf;
        public IReadOnlyList<UpgradeData> Offer => offer;

        private void Awake()
        {
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                int index = i;
                choiceButtons[i].onClick.AddListener(() => Pick(index));
            }
            if (leaveButton != null)
                leaveButton.onClick.AddListener(Leave);
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.FloorStarted += HandleFloorStarted;
            GameEvents.RoomEntered += HandleRoomEntered;
        }

        private void OnDisable()
        {
            GameEvents.FloorStarted -= HandleFloorStarted;
            GameEvents.RoomEntered -= HandleRoomEntered;
            if (open)
                Leave();
        }

        private void HandleFloorStarted(FloorData f) => floor = f;

        private void HandleRoomEntered(GameObject room)
        {
            if (room == null || !room.TryGetComponent(out Room r) || r.Type != RoomType.Reward || !visited.Add(room))
                return;
            StartCoroutine(OpenWhenFree());
        }

        /// <summary>Waits for anything else that has the game paused (the upgrade screen, a line) before opening.</summary>
        private System.Collections.IEnumerator OpenWhenFree()
        {
            while (GamePause.IsPaused)
                yield return null;
            Open();
        }

        /// <summary>Rolls an offer from the floor's imagination upgrades the run can still take, and shows it.</summary>
        public bool Open()
        {
            if (open || root == null)
                return false;
            offer.Clear();
            var pool = new List<UpgradeData>();
            if (floor != null)
                foreach (UpgradeData u in floor.FragmentUpgrades)
                    if (u != null && RunStats.Current.CountOf(u) < u.MaxStacks)
                        pool.Add(u);
            for (int i = 0; i < choices && pool.Count > 0; i++)
            {
                int k = Random.Range(0, pool.Count);
                offer.Add(pool[k]);
                pool.RemoveAt(k);
            }
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                bool used = i < offer.Count;
                choiceButtons[i].gameObject.SetActive(used);
                if (used && i < choiceTexts.Count)
                    choiceTexts[i].text = string.Format(choiceFormat, offer[i].CodeLine, offer[i].DisplayName, offer[i].Description);
            }
            if (emptyText != null)
                emptyText.gameObject.SetActive(offer.Count == 0);
            if (heading != null)
                heading.SetActive(offer.Count > 0);
            open = true;
            GamePause.Pause(this);
            root.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(offer.Count > 0 ? choiceButtons[0].gameObject : leaveButton.gameObject);
            return true;
        }

        public bool Pick(int index)
        {
            if (!open || index < 0 || index >= offer.Count || upgrades == null)
                return false;
            UpgradeData chosen = offer[index];
            Close();
            return upgrades.Apply(chosen);
        }

        public void Leave() => Close();

        private void Close()
        {
            if (!open)
                return;
            open = false;
            root.SetActive(false);
            GamePause.Resume(this);
        }
    }
}
