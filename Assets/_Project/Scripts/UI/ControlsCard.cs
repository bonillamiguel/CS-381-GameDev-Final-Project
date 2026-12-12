using System.Collections;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// S22: the first-run controls card. On the run that shows the tutorial (TutorialPrompts.ShouldRun: first run, from
    /// the desk, at Level 1) it opens once the level's opening beat has played, before the player can walk out of the
    /// start room, so nobody reaches a fight without seeing the basics. It pauses the game and lists the core controls
    /// from the `controls-card` DialogueData (docs/story.md; speaker = action, text = keys, a line with no speaker is a
    /// note), or `controls-card-gamepad` while a gamepad is in use (it switches live). Space / Enter / click / Esc, or
    /// A / B / Start, closes it; then the save flag controlsCardSeen keeps it from showing again. The full list stays in
    /// the pause menu's controls().
    /// </summary>
    public class ControlsCard : MonoBehaviour
    {
        [SerializeField] private DialogueData card;
        [Tooltip("The same card for a gamepad (`controls-card-gamepad`). Optional.")]
        [SerializeField] private DialogueData gamepadCard;
        [SerializeField] private GameObject root;
        [SerializeField] private Text cardText;
        [SerializeField] private Button closeButton;
        [Tooltip("Real seconds to wait for the level's opening beat to start; if none starts, the card opens anyway.")]
        [SerializeField, Min(0f)] private float waitForIntroSeconds = 3f;
        [Tooltip("Real seconds after opening during which keys don't close it (the key that ended the dialogue).")]
        [SerializeField, Min(0f)] private float inputDelay = 0.4f;

        private bool dialogueSeen;
        private float openedAt;

        public bool IsOpen => root != null && root.activeSelf;
        /// <summary>Waiting to open on this run (smoke test).</summary>
        public bool Pending { get; private set; }
        public string ShownText => cardText != null ? cardText.text : "";

        /// <summary>Should a run with this save and these stats show the card?</summary>
        public static bool ShouldShow(SaveData save, RunStats run) =>
            save != null && !save.controlsCardSeen && TutorialPrompts.ShouldRun(save, run);

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.DialogueStarted += HandleDialogueStarted;
            Game.Controls.ControlScheme.Changed += HandleControlsChanged;
        }

        private void OnDisable()
        {
            GameEvents.DialogueStarted -= HandleDialogueStarted;
            Game.Controls.ControlScheme.Changed -= HandleControlsChanged;
        }

        private void OnDestroy()
        {
            if (IsOpen)
                GamePause.Resume(this);
        }

        private void HandleDialogueStarted(DialogueData _) => dialogueSeen = true;
        private void HandleControlsChanged(bool _) => Refresh();

        private void Start()
        {
            if (card == null || card.Lines.Count == 0 || !ShouldShow(SaveSystem.Data, RunStats.Current))
                return;
            Pending = true;
            StartCoroutine(OpenWhenClear());
        }

        private IEnumerator OpenWhenClear()
        {
            // The level's opening beat starts a moment after the floor does: let it play first.
            float giveUp = Time.realtimeSinceStartup + waitForIntroSeconds;
            while (!dialogueSeen && Time.realtimeSinceStartup < giveUp)
                yield return null;
            // Then wait for it (and anything else that pauses) to finish.
            while (GamePause.IsPaused)
                yield return null;
            Pending = false;
            Open();
        }

        private void Refresh()
        {
            if (cardText != null)
                cardText.text = ControlsFormatter.Format(card, gamepadCard);
        }

        public bool Open()
        {
            if (root == null || IsOpen || GamePause.IsPaused)
                return false;
            Refresh();
            root.SetActive(true);
            openedAt = Time.realtimeSinceStartup;
            GamePause.Pause(this);
            if (closeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
            return true;
        }

        private void Update()
        {
            if (!IsOpen || Time.realtimeSinceStartup - openedAt < inputDelay)
                return;
            if (Game.Controls.MenuInput.AdvancePressed || Game.Controls.MenuInput.BackPressed)
                Close();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            root.SetActive(false);
            GamePause.Resume(this);
            SaveSystem.Data.controlsCardSeen = true;
            SaveSystem.Save();
        }
    }
}
