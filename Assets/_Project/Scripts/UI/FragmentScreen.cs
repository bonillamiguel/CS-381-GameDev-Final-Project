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
    /// Fragment side rooms (#40): when the player enters a Reward room, this offers Choices imagination upgrades from the
    /// floor's Fragment Upgrades (only here, never after combat rooms), each shown as its short human line instead of
    /// code. Picking one applies it through the UpgradeManager (UpgradePicked + FragmentCollected, which raises
    /// suspicion). leave() closes it without picking and takes nothing: the room keeps its offer (rolled once) and opens
    /// again the next time the player walks in, until one is taken (S5 playtest). Pauses while open.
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
        private readonly HashSet<GameObject> taken = new HashSet<GameObject>();
        private readonly Dictionary<GameObject, List<UpgradeData>> offers = new Dictionary<GameObject, List<UpgradeData>>();
        private readonly List<UpgradeData> offer = new List<UpgradeData>();
        private bool open;
        private GameObject currentRoom; // the room the player last entered (GameEvents.RoomEntered)
        private GameObject openRoom;    // the fragment room the screen is showing
        private GameObject waitingFor;  // a fragment room waiting for the game to unpause before it opens

        public bool IsOpen => open;
        /// <summary>A fragment was taken in this room (it won't open again).</summary>
        public bool TakenIn(GameObject room) => room != null && taken.Contains(room);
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
            currentRoom = room;
            if (room == null || !room.TryGetComponent(out Room r) || r.Type != RoomType.Reward || taken.Contains(room) ||
                waitingFor == room)
                return;
            StartCoroutine(OpenWhenFree(room));
        }

        /// <summary>
        /// Waits for anything else that has the game paused (the upgrade screen, a line) before opening, and only opens if
        /// the player is still in that room by then. One wait per room at a time.
        /// </summary>
        private System.Collections.IEnumerator OpenWhenFree(GameObject room)
        {
            waitingFor = room;
            while (GamePause.IsPaused)
                yield return null;
            waitingFor = null;
            if (currentRoom == room)
                Open(room);
        }

        /// <summary>Opens on the room the player is in (see Open(room)).</summary>
        public bool Open() => Open(currentRoom);

        /// <summary>
        /// Shows the room's offer: rolled from the floor's imagination upgrades the run can still take the first time,
        /// the same one after that (less anything the run can no longer take). False if open or the room's fragment
        /// was taken.
        /// </summary>
        public bool Open(GameObject room)
        {
            if (open || root == null || (room != null && taken.Contains(room)))
                return false;
            offer.Clear();
            if (room != null && offers.TryGetValue(room, out List<UpgradeData> kept))
            {
                foreach (UpgradeData u in kept)
                    if (u != null && RunStats.Current.CountOf(u) < u.MaxStacks)
                        offer.Add(u);
            }
            else
            {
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
                if (room != null)
                    offers[room] = new List<UpgradeData>(offer);
            }
            openRoom = room;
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
            if (openRoom != null)
                taken.Add(openRoom);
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
