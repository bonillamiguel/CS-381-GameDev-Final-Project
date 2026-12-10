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
    /// again the next time the player walks in, until one is taken (S5 playtest). When the run can't take any of the
    /// floor's imagination upgrades, the room never opens empty: it offers fallback cards instead (S6 smoke: rest, which
    /// heals, and payday, which adds credits). Taking one spends the room like a fragment (FragmentCollected with no
    /// upgrade: the fragment goes away, no suspicion, not counted as an imagination fragment). Pauses while open.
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

        [Header("Fallback (S6: nothing left to imagine)")]
        [Tooltip("Offer the cards below instead of an empty room when the run can't take any of the floor's imagination " +
                 "upgrades. Taking one spends the room.")]
        [SerializeField] private bool offerFallback = true;
        [Tooltip("The rest card heals this fraction of max HP (1 = to full).")]
        [SerializeField, Range(0f, 1f)] private float fallbackHealFraction = 1f;
        [Tooltip("The payday card adds this many credits (0 = no payday card).")]
        [SerializeField, Min(0)] private int fallbackCredits = 40;
        [SerializeField] private string restLine = "I remember sleeping in on a Sunday.";
        [SerializeField] private string restName = "Sunday Morning";
        [Tooltip("{0} = the percent of max HP it heals.")]
        [SerializeField] private string restDescription = "heals {0:0}% of your max HP";
        [SerializeField] private string paydayLine = "I remember my first paycheck.";
        [SerializeField] private string paydayName = "First Paycheck";
        [Tooltip("{0} = Fallback Credits.")]
        [SerializeField] private string paydayDescription = "+{0} credits";

        private FloorData floor;
        private readonly HashSet<GameObject> taken = new HashSet<GameObject>();
        private readonly Dictionary<GameObject, List<UpgradeData>> offers = new Dictionary<GameObject, List<UpgradeData>>();
        private readonly List<UpgradeData> offer = new List<UpgradeData>();
        private bool open;
        private bool fallback; // showing the fallback cards (rest, payday) instead of imagination upgrades
        private GameObject currentRoom; // the room the player last entered (GameEvents.RoomEntered)
        private GameObject openRoom;    // the fragment room the screen is showing
        private GameObject waitingFor;  // a fragment room waiting for the game to unpause before it opens

        public bool IsOpen => open;
        /// <summary>Open on the fallback cards (the run can't take any of the floor's imagination upgrades).</summary>
        public bool ShowingFallback => open && fallback;
        /// <summary>Cards shown: the imagination upgrades, or the fallback cards.</summary>
        public int ChoiceCount => fallback ? FallbackCards : offer.Count;
        public float FallbackHealFraction => fallbackHealFraction;
        public int FallbackCredits => fallbackCredits;
        private int FallbackCards => Mathf.Min(fallbackCredits > 0 ? 2 : 1, choiceButtons.Count);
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
            fallback = offer.Count == 0 && offerFallback;
            int shown = ChoiceCount;
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                bool used = i < shown;
                choiceButtons[i].gameObject.SetActive(used);
                if (used && i < choiceTexts.Count)
                    choiceTexts[i].text = fallback
                        ? i == 0
                            ? string.Format(choiceFormat, restLine, restName, string.Format(restDescription, fallbackHealFraction * 100f))
                            : string.Format(choiceFormat, paydayLine, paydayName, string.Format(paydayDescription, fallbackCredits))
                        : string.Format(choiceFormat, offer[i].CodeLine, offer[i].DisplayName, offer[i].Description);
            }
            if (emptyText != null)
                emptyText.gameObject.SetActive(shown == 0);
            if (heading != null)
                heading.SetActive(shown > 0);
            open = true;
            GamePause.Pause(this);
            root.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(shown > 0 ? choiceButtons[0].gameObject : leaveButton.gameObject);
            return true;
        }

        public bool Pick(int index)
        {
            if (!open || index < 0 || index >= ChoiceCount || (!fallback && upgrades == null))
                return false;
            if (openRoom != null)
                taken.Add(openRoom);
            if (fallback)
            {
                Close();
                TakeFallback(index);
                return true;
            }
            UpgradeData chosen = offer[index];
            Close();
            return upgrades.Apply(chosen);
        }

        /// <summary>
        /// Rest (0) heals Fallback Heal Fraction of max HP; payday (1) adds Fallback Credits. Then FragmentCollected with no
        /// upgrade: the fragment goes away and its sound plays, but no suspicion and no imagination fragment counted.
        /// </summary>
        private void TakeFallback(int index)
        {
            if (index == 0)
            {
                Health health = Game.Combat.PlayerLocator.PlayerHealth;
                if (health != null && !health.IsDead)
                    health.Heal(health.Max * fallbackHealFraction);
            }
            else
            {
                SaveSystem.AddCredits(fallbackCredits);
            }
            GameEvents.RaiseFragmentCollected(null);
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
