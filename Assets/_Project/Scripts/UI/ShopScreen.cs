using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using Game.Upgrades;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Shop side rooms (stretch #9): every time the player walks into a Shop room, this opens (paused) with that room's
    /// stock: Upgrade Choices upgrades the run can still take (from the UpgradeManager's pool) at Upgrade Price, and a
    /// patch that heals Heal Fraction of max HP at Heal Price. Paid with credits (SaveSystem.TrySpend, the same credits as
    /// the Hub's upgrades). Each item sells once per room; the stock is rolled the first time the room is entered.
    /// leave() (or Esc) closes it. While the player is still in the room, the interact key (E, gamepad Y) at the room's
    /// ShopKiosk opens it again (S5 playtest); a prompt shows while they're in range.
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        private enum Kind
        {
            Upgrade,
            Heal,
        }

        private class Item
        {
            public Kind Kind;
            public UpgradeData Upgrade;
            public int Price;
            public bool Sold;
        }

        [SerializeField] private GameObject root;
        [SerializeField] private UpgradeManager upgrades;
        [SerializeField] private List<Button> itemButtons = new List<Button>();
        [SerializeField] private List<Text> itemTexts = new List<Text>();
        [SerializeField] private Text creditsText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button leaveButton;

        [Header("Stock")]
        [SerializeField, Min(0)] private int upgradeChoices = 2;
        [Tooltip("S12: 55 (was 35), so a run buys about one upgrade every other shop without Heat.")]
        [SerializeField, Min(0)] private int upgradePrice = 55;

        [SerializeField, Min(0)] private int healPrice = 20;
        [SerializeField, Range(0f, 1f)] private float healFraction = 0.4f;

        [Header("Wording")]
        [SerializeField] private string upgradeFormat = "{0}  <color=#6A9955>// {1}: {2}</color>\n<color=#B5CEA8>{3} credits</color>";
        [SerializeField] private string healFormat = "hp += maxHP * {0:0.##};  <color=#6A9955>// a patch: heals {1:0}% of max HP</color>\n<color=#B5CEA8>{2} credits</color>";
        [SerializeField] private string soldFormat = "<color=#6A9955>// sold</color>";
        [SerializeField] private string creditsFormat = "credits = {0};";
        [SerializeField] private string readyText = "// buy(): pick one. leave() when done.";
        [SerializeField] private string boughtFormat = "// bought: {0}";
        [SerializeField] private string tooPoorFormat = "// not enough credits ({0} needed)";
        [SerializeField] private string fullHealthText = "// hp is already full";

        [Header("Kiosk (S5 playtest): interact at the kiosk opens the shop again")]
        [Tooltip("Player/Interact from the project-wide InputSystem_Actions asset (E, gamepad Y).")]
        [SerializeField] private InputActionReference interactAction;
        [Tooltip("How close (world units) the player has to be to the shop room's kiosk.")]
        [SerializeField, Min(0f)] private float kioskRange = 2.5f;
        [SerializeField] private GameObject kioskPromptPanel;
        [SerializeField] private Text kioskPromptText;
        [SerializeField] private string kioskPrompt = "[E] shop.open();";

        private readonly Dictionary<GameObject, List<Item>> stock = new Dictionary<GameObject, List<Item>>();
        private List<Item> shown;
        private bool open;

        public bool IsOpen => open;

        private InputAction interact;
        private ShopKiosk nearKiosk;   // the kiosk the player is at (shop closed, nothing paused), or null
        private GameObject kioskRoom;  // the room kioskInRoom belongs to
        private ShopKiosk kioskInRoom;

        /// <summary>The player is at the kiosk of the shop room they're in (the prompt shows; E opens the shop).</summary>
        public bool KioskInRange => nearKiosk != null;
        /// <summary>The kiosk prompt on screen right now ("" when hidden).</summary>
        public string KioskPromptShown =>
            kioskPromptPanel != null && kioskPromptPanel.activeSelf && kioskPromptText != null ? kioskPromptText.text : "";

        private GameObject currentRoom; // the room the player last entered (GameEvents.RoomEntered)
        private GameObject waitingFor;  // a shop waiting for the game to unpause before it opens
        public int ItemCount => shown != null ? shown.Count : 0;
        public string Status => statusText != null ? statusText.text : "";
        public int UpgradePrice => upgradePrice;
        public int HealPrice => healPrice;
        public float HealFraction => healFraction;
        public bool IsUpgrade(int index) => shown != null && index >= 0 && index < shown.Count && shown[index].Kind == Kind.Upgrade;
        public bool IsSold(int index) => shown != null && index >= 0 && index < shown.Count && shown[index].Sold;
        public UpgradeData UpgradeAt(int index) => IsUpgrade(index) ? shown[index].Upgrade : null;
        public int PriceAt(int index) => shown != null && index >= 0 && index < shown.Count ? shown[index].Price : 0;

        private void Awake()
        {
            for (int i = 0; i < itemButtons.Count; i++)
            {
                int index = i;
                if (itemButtons[i] != null)
                    itemButtons[i].onClick.AddListener(() => Buy(index));
            }
            if (leaveButton != null)
                leaveButton.onClick.AddListener(Leave);
            if (root != null)
                root.SetActive(false);
            interact = Game.Player.InputLookup.Resolve(interactAction, "Player/Interact");
            if (kioskPromptPanel != null)
                kioskPromptPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.RoomEntered += HandleRoomEntered;
            GameEvents.CreditsChanged += HandleCreditsChanged;
            Game.Player.InputLookup.EnableIfNeeded(interact);
        }

        private void OnDisable()
        {
            GameEvents.RoomEntered -= HandleRoomEntered;
            GameEvents.CreditsChanged -= HandleCreditsChanged;
            if (open)
                Leave();
            nearKiosk = null;
            Game.Player.InteractFocus.Release(this);
        }


        private void HandleCreditsChanged(int total, int delta) => ShowCredits();

        private void HandleRoomEntered(GameObject room)
        {
            currentRoom = room;
            if (room == null || !room.TryGetComponent(out Room r) || r.Type != RoomType.Shop || waitingFor == room)
                return;
            StartCoroutine(OpenWhenFree(room));
        }

        /// <summary>
        /// Waits for anything else that has the game paused (an upgrade pick when the room before it clears) before
        /// opening, and only opens if the player is still in that shop by then. One wait per shop at a time.
        /// </summary>
        private IEnumerator OpenWhenFree(GameObject room)
        {
            waitingFor = room;
            while (GamePause.IsPaused)
                yield return null;
            waitingFor = null;
            if (currentRoom == room)
                Open(room);
        }

        /// <summary>Opens on a shop room's stock (rolled the first time). False if already open.</summary>
        public bool Open(GameObject room)
        {
            if (open || root == null || room == null)
                return false;
            if (!stock.TryGetValue(room, out shown))
            {
                shown = Roll();
                stock[room] = shown;
            }
            open = true;
            GamePause.Pause(this);
            root.SetActive(true);
            Refresh();
            SetStatus(readyText);
            Button first = itemButtons.Find(b => b != null && b.gameObject.activeSelf && b.interactable) ?? leaveButton;
            if (EventSystem.current != null && first != null)
                EventSystem.current.SetSelectedGameObject(first.gameObject);
            return true;
        }

        private List<Item> Roll()
        {
            var items = new List<Item>();
            var pool = upgrades != null ? upgrades.EligibleUpgrades() : new List<UpgradeData>();
            for (int i = 0; i < upgradeChoices && pool.Count > 0; i++)
            {
                int k = Random.Range(0, pool.Count);
                items.Add(new Item { Kind = Kind.Upgrade, Upgrade = pool[k], Price = upgradePrice });
                pool.RemoveAt(k);
            }
            items.Add(new Item { Kind = Kind.Heal, Price = healPrice });
            return items;
        }

        /// <summary>Buys the item: pays its price and applies it. False (with a status line) if it can't.</summary>
        public bool Buy(int index)
        {
            if (!open || shown == null || index < 0 || index >= shown.Count || shown[index].Sold)
                return false;
            Item item = shown[index];
            Health playerHealth = Game.Combat.PlayerLocator.PlayerHealth;
            if (item.Kind == Kind.Heal && playerHealth != null && playerHealth.Current >= playerHealth.Max)
            {
                SetStatus(fullHealthText);
                return false;
            }
            if (!SaveSystem.TrySpend(item.Price))
            {
                SetStatus(string.Format(tooPoorFormat, item.Price));
                return false;
            }
            if (item.Kind == Kind.Upgrade)
            {
                upgrades.Apply(item.Upgrade);
                SetStatus(string.Format(boughtFormat, item.Upgrade.DisplayName));
            }
            else
            {
                if (playerHealth != null)
                    playerHealth.Heal(playerHealth.Max * healFraction);
                SetStatus(string.Format(boughtFormat, "a patch"));
            }
            item.Sold = true;
            Refresh();
            return true;
        }

        public void Leave()
        {
            if (!open)
                return;
            open = false;
            root.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            GamePause.Resume(this);
        }

        private void Refresh()
        {
            for (int i = 0; i < itemButtons.Count; i++)
            {
                bool used = shown != null && i < shown.Count;
                if (itemButtons[i] != null)
                    itemButtons[i].gameObject.SetActive(used);
                if (!used)
                    continue;
                Item item = shown[i];
                itemButtons[i].interactable = !item.Sold;
                if (i < itemTexts.Count && itemTexts[i] != null)
                    itemTexts[i].text = item.Sold ? soldFormat
                        : item.Kind == Kind.Upgrade
                            ? string.Format(upgradeFormat, item.Upgrade.CodeLine, item.Upgrade.DisplayName, item.Upgrade.Description, item.Price)
                            : string.Format(healFormat, healFraction, healFraction * 100f, item.Price);
            }
            ShowCredits();
        }

        private void ShowCredits()
        {
            if (creditsText != null)
                creditsText.text = string.Format(creditsFormat, SaveSystem.Data.credits);
        }

        private void SetStatus(string text)
        {
            if (statusText != null)
                statusText.text = text;
        }

        private void Update()
        {
            if (open && Game.Controls.MenuInput.BackPressed)
                Leave();
            UpdateKiosk();
        }

        /// <summary>
        /// While the player is at the kiosk of the shop room they're in, the shop is closed and nothing is paused: shows
        /// the prompt and claims the interact key (so E doesn't drink the flask); the key opens the shop again.
        /// </summary>
        private void UpdateKiosk()
        {
            ShopKiosk kiosk = open || GamePause.IsPaused || GamePause.PlayerInputLocked ? null : KioskNearPlayer();
            if (kiosk != nearKiosk)
            {
                if (kiosk != null)
                    Game.Player.InteractFocus.Claim(this);
                else
                    Game.Player.InteractFocus.Release(this);
                nearKiosk = kiosk;
            }
            bool show = kiosk != null;
            if (kioskPromptPanel != null && kioskPromptPanel.activeSelf != show)
                kioskPromptPanel.SetActive(show);
            if (!show)
                return;
            if (kioskPromptText != null && kioskPromptText.text != kioskPrompt)
                kioskPromptText.text = kioskPrompt;
            if (Game.Player.InputLookup.Pressed(interact))
                UseKiosk();
        }

        /// <summary>What the interact key does at the kiosk: opens the shop of the room the player is in (same stock).</summary>
        public bool UseKiosk() => nearKiosk != null && currentRoom != null && Open(currentRoom);

        private ShopKiosk KioskNearPlayer()
        {
            GameObject player = Game.Combat.PlayerLocator.Player;
            if (player == null || currentRoom == null)
                return null;
            if (kioskRoom != currentRoom)
            {
                kioskRoom = currentRoom;
                kioskInRoom = currentRoom.TryGetComponent(out Room r) && r.Type == RoomType.Shop
                    ? currentRoom.GetComponentInChildren<ShopKiosk>() : null;
            }
            return kioskInRoom != null && Vector2.Distance(player.transform.position, kioskInRoom.transform.position) <= kioskRange
                ? kioskInRoom : null;
        }
    }
}
