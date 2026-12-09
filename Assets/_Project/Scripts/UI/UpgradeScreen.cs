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
    /// Pick-1-of-3 upgrade screen, styled like a code editor. Opens on GameEvents.RoomCleared for Combat (twice in a
    /// row after an elite room: EliteRoom.BonusPicks)
    /// rooms (not the boss room, not after the run ended), pauses the game (GamePause) while open, and uses
    /// the UpgradeManager API: CreateOffer, Reroll, Pick. Choose with the mouse, the 1/2/3 keys, or
    /// arrows + Enter; R or the reroll button rerolls.
    /// An offer shows as many cards as there are eligible upgrades (up to 3). When none is left (every upgrade owned
    /// or at its max), it shows one fallback card instead (UpgradeManager.TakeFallback: heal to full).
    /// </summary>
    public class UpgradeScreen : MonoBehaviour
    {
        [SerializeField] private UpgradeManager upgrades;
        [Tooltip("The whole screen; switched on while open. Must be a child, not this object.")]
        [SerializeField] private GameObject root;
        [SerializeField] private List<UpgradeChoiceView> choices = new List<UpgradeChoiceView>();
        [SerializeField] private Button rerollButton;
        [SerializeField] private Text rerollText;
        [SerializeField] private string rerollFormat = "reroll();  // {0} left  [R]";
        [SerializeField] private string noRerollText = "// no rerolls left";

        [Header("Fallback card (nothing left to offer)")]
        [SerializeField] private string fallbackCode = "hp = maxHP;";
        [SerializeField] private string fallbackName = "Restore Defaults";
        [SerializeField] private string fallbackDescription = "// Nothing left to install. Heals you to full.";
        [SerializeField] private string fallbackRerollText = "// nothing to reroll";

        [Header("Timing (real seconds)")]
        [Tooltip("Wait after the room is cleared, so the last kill and the doors opening can be seen.")]
        [SerializeField, Min(0f)] private float openDelay = 0.6f;
        [Tooltip("Ignore input for a moment after opening, so a held fire button can't pick by accident.")]
        [SerializeField, Min(0f)] private float inputGrace = 0.35f;

        private bool open;
        private bool fallback;
        private int picksLeft; // stretch #9: an elite room gives more than one pick in a row
        private float openedAt;
        private bool runOver;

        public bool IsOpen => open;
        /// <summary>Open with the fallback card (no upgrade was left to offer).</summary>
        public bool ShowingFallback => open && fallback;
        /// <summary>Cards shown right now.</summary>
        public int VisibleCards
        {
            get
            {
                int n = 0;
                foreach (UpgradeChoiceView c in choices)
                    if (c != null && c.gameObject.activeSelf)
                        n++;
                return n;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                if (choices[i] != null && choices[i].Button != null)
                    choices[i].Button.onClick.AddListener(() => Pick(index));
            }
            if (rerollButton != null)
                rerollButton.onClick.AddListener(Reroll);
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.RoomCleared += HandleRoomCleared;
            GameEvents.PlayerDied += HandleRunOver;
            GameEvents.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            GameEvents.RoomCleared -= HandleRoomCleared;
            GameEvents.PlayerDied -= HandleRunOver;
            GameEvents.RunEnded -= HandleRunEnded;
            if (open)
                Close();
        }

        private void HandleRunOver() => runOver = true;

        private void HandleRunEnded(RunResult result)
        {
            runOver = true;
            if (open)
                Close();
        }

        private void HandleRoomCleared(GameObject roomObject)
        {
            Room room = roomObject != null ? roomObject.GetComponent<Room>() : null;
            if (room == null || room.Type != RoomType.Combat || runOver || upgrades == null)
                return;
            picksLeft = 1 + (room.TryGetComponent(out EliteRoom elite) ? elite.BonusPicks : 0);
            StartCoroutine(OpenAfterDelay());
        }

        private IEnumerator OpenAfterDelay()
        {
            yield return new WaitForSecondsRealtime(openDelay);
            if (!runOver && !open)
                Open();
        }

        // ---------- Open / close ----------

        public void Open()
        {
            IReadOnlyList<UpgradeData> offer = upgrades.CreateOffer();
            fallback = offer.Count == 0;
            if (fallback && !upgrades.HasFallback)
            {
                Debug.LogWarning("[UpgradeScreen] Nothing to offer (empty pool, fallback off).", this);
                return;
            }
            open = true;
            openedAt = Time.unscaledTime;
            GamePause.Pause(this);
            root.SetActive(true);
            Refresh();
        }

        private void Close()
        {
            open = false;
            fallback = false;
            root.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            GamePause.Resume(this);
            // An elite room's bonus pick: the next offer opens after the usual delay.
            if (--picksLeft > 0 && !runOver)
                StartCoroutine(OpenAfterDelay());
        }

        /// <summary>Picks still to come from the last cleared room, the one showing included (smoke test).</summary>
        public int PicksLeft => Mathf.Max(0, picksLeft);

        private void Refresh()
        {
            IReadOnlyList<UpgradeData> offer = upgrades.CurrentOffer;
            for (int i = 0; i < choices.Count; i++)
            {
                if (fallback && i == 0)
                    choices[i].BindFallback(fallbackCode, fallbackName, fallbackDescription, i);
                else
                    choices[i].Bind(!fallback && i < offer.Count ? offer[i] : null, i);
            }

            int rerolls = fallback ? 0 : upgrades.RerollsLeft;
            if (rerollButton != null)
                rerollButton.interactable = rerolls > 0;
            if (rerollText != null)
                rerollText.text = fallback ? fallbackRerollText
                    : rerolls > 0 ? string.Format(rerollFormat, rerolls) : noRerollText;

            if (EventSystem.current != null && choices.Count > 0 && choices[0].gameObject.activeSelf)
                EventSystem.current.SetSelectedGameObject(choices[0].Button.gameObject);
        }

        // ---------- Actions ----------

        public void Pick(int index)
        {
            if (!open || Time.unscaledTime < openedAt + inputGrace)
                return;
            if (fallback)
            {
                if (index == 0)
                {
                    upgrades.TakeFallback();
                    Close();
                }
                return;
            }
            IReadOnlyList<UpgradeData> offer = upgrades.CurrentOffer;
            if (index < 0 || index >= offer.Count)
                return;
            upgrades.Pick(offer[index]);
            Close();
        }

        public void Reroll()
        {
            if (!open || fallback || Time.unscaledTime < openedAt + inputGrace)
                return;
            if (upgrades.Reroll())
                Refresh();
        }

        private void Update()
        {
            if (!open)
                return;
            // A gamepad picks the selected card with A (the EventSystem's submit).
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)) Pick(0);
            else if (keyboard != null && (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)) Pick(1);
            else if (keyboard != null && (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)) Pick(2);
            else if (Game.Controls.MenuInput.RerollPressed) Reroll();
        }
    }
}
