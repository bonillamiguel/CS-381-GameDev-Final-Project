using Game.Core;
using Game.Dungeon;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The tutorial room (#50): the first room of the first run only (save flag tutorialDone; skipped when the run was
    /// started from the level select, or doesn't start at Level 1). Shows one prompt at a time from the `tutorial-prompts`
    /// DialogueData (speaker = the action, text = the prompt; docs/story.md), in order; each goes away once the player
    /// does it. Leaving the first room, or doing the last one, ends the tutorial and saves the flag.
    /// Actions: move, shoot, dash, special (RMB), swap (Q), flask (E), build (Tab), pause (Esc).
    /// </summary>
    public class TutorialPrompts : MonoBehaviour
    {
        [SerializeField] private DialogueData prompts;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text promptText;
        [Tooltip("Move input above this (0..1) counts as moving.")]
        [SerializeField, Range(0.1f, 1f)] private float moveThreshold = 0.5f;

        private int step = -1;
        private GameObject startRoom;
        private InputAction move;

        public bool Running => step >= 0 && prompts != null && step < prompts.Lines.Count;
        /// <summary>The action the current prompt waits for (e.g. "move"), or empty.</summary>
        public string CurrentAction => Running ? prompts.Lines[step].speaker : "";
        public string CurrentText => Running ? prompts.Lines[step].text : "";

        /// <summary>Should a run with these stats show the tutorial?</summary>
        public static bool ShouldRun(SaveData save, RunStats run) =>
            save != null && !save.tutorialDone && run != null && !run.FromLevelSelect && run.StartLevel <= 1;

        private void Awake()
        {
            move = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
            if (panel != null)
                panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.PlayerAttacked += HandleAttacked;
            GameEvents.PlayerDashed += HandleDashed;
            GameEvents.PlayerWeaponChanged += HandleWeaponChanged;
            GameEvents.RoomEntered += HandleRoomEntered;
            GameEvents.DialogueStarted += HandleDialogueStarted;
            GameEvents.DialogueEnded += HandleDialogueEnded;
        }

        private void OnDisable()
        {
            GameEvents.PlayerAttacked -= HandleAttacked;
            GameEvents.PlayerDashed -= HandleDashed;
            GameEvents.PlayerWeaponChanged -= HandleWeaponChanged;
            GameEvents.RoomEntered -= HandleRoomEntered;
            GameEvents.DialogueStarted -= HandleDialogueStarted;
            GameEvents.DialogueEnded -= HandleDialogueEnded;
        }

        private void Start()
        {
            if (prompts == null || prompts.Lines.Count == 0 || !ShouldRun(SaveSystem.Data, RunStats.Current))
                return;
            step = 0;
            Show();
        }

        private void HandleAttacked(WeaponData weapon) => Notify("shoot");
        private void HandleDashed(Vector2 direction) => Notify("dash");
        private void HandleWeaponChanged(WeaponData weapon)
        {
            if (Running && Time.timeSinceLevelLoad > 0.5f) // the first equip on spawn doesn't count
                Notify("swap");
        }

        private void HandleRoomEntered(GameObject room)
        {
            if (!Running || room == null)
                return;
            if (startRoom == null && room.TryGetComponent(out Room r) && r.Type == RoomType.Start)
            {
                startRoom = room;
                return;
            }
            if (room != startRoom)
                Finish(); // first room only
        }

        private void HandleDialogueStarted(DialogueData _) { if (panel != null) panel.SetActive(false); }
        private void HandleDialogueEnded(DialogueData _) => Show();

        private void Update()
        {
            if (!Running)
                return;
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (move != null && move.enabled && move.ReadValue<Vector2>().magnitude >= moveThreshold)
                Notify("move");
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                Notify("special");
            if (kb == null)
                return;
            if (kb.eKey.wasPressedThisFrame)
                Notify("flask");
            if (kb.tabKey.wasPressedThisFrame)
                Notify("build");
            if (kb.escapeKey.wasPressedThisFrame)
                Notify("pause");
        }

        /// <summary>The player did 'action': if it's the current prompt, it goes away and the next one shows.</summary>
        public void Notify(string action)
        {
            if (!Running || action != CurrentAction)
                return;
            step++;
            if (Running)
                Show();
            else
                Finish();
        }

        private void Show()
        {
            if (!Running)
                return;
            if (promptText != null)
                promptText.text = CurrentText;
            if (panel != null)
                panel.SetActive(true);
        }

        private void Finish()
        {
            step = prompts != null ? prompts.Lines.Count : 0;
            if (panel != null)
                panel.SetActive(false);
            SaveSystem.Data.tutorialDone = true;
            SaveSystem.Save();
        }
    }
}
