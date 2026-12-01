using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using Game.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Hub
{
    /// <summary>
    /// The Hub scene (#41): his apartment. The desk starts a run, the terminal opens the permanent-upgrade shop.
    /// While he stands at one, the prompt shows and the interact key (Player/Interact, E) uses it.
    /// Coming back from a run, ASSIST says the first-return line once per save, then rotates through Return Lines.
    /// Shows the credits from the save.
    /// </summary>
    public class HubDirector : MonoBehaviour
    {
        [SerializeField] private ProgressionData progression;
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private HubInteractable desk;
        [SerializeField] private HubInteractable terminal;
        [SerializeField] private UpgradeShopScreen shop;

        [Header("UI")]
        [SerializeField] private GameObject promptPanel;
        [SerializeField] private Text promptText;
        [SerializeField] private Text creditsText;
        [SerializeField] private string creditsFormat = "credits = {0};";

        [Header("Lines (docs/story.md)")]
        [SerializeField] private DialogueData firstReturn;
        [SerializeField] private List<DialogueData> returnLines = new List<DialogueData>();

        private InputAction interact;

        /// <summary>The conversation played on arriving (null if none).</summary>
        public DialogueData ArrivalLine { get; private set; }
        public UpgradeShopScreen Shop => shop;
        public HubInteractable Desk => desk;
        public HubInteractable Terminal => terminal;

        private void Awake()
        {
            interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
        }

        private void OnEnable()
        {
            GameEvents.CreditsChanged += HandleCredits;
            if (desk != null) desk.Used += HandleUsed;
            if (terminal != null) terminal.Used += HandleUsed;
        }

        private void OnDisable()
        {
            GameEvents.CreditsChanged -= HandleCredits;
            if (desk != null) desk.Used -= HandleUsed;
            if (terminal != null) terminal.Used -= HandleUsed;
        }

        private void Start()
        {
            GamePause.ResetAll();
            ShowCredits();
            RunStats run = RunStats.Current;
            if (run.Started && !run.HubReturnHandled)
            {
                run.HubReturnHandled = true;
                SaveData save = SaveSystem.Data;
                if (!save.firstHubReturnSeen)
                {
                    save.firstHubReturnSeen = true;
                    ArrivalLine = firstReturn;
                }
                else if (returnLines.Count > 0)
                {
                    // hubReturns already counts the first return, so the second one gets line 1.
                    ArrivalLine = returnLines[Mathf.Max(0, save.hubReturns - 1) % returnLines.Count];
                }
                save.hubReturns++;
                SaveSystem.Save();
                if (runner != null && ArrivalLine != null)
                    runner.Play(ArrivalLine);
            }
        }

        private void HandleCredits(int total, int delta) => ShowCredits();

        private void ShowCredits()
        {
            if (creditsText != null)
                creditsText.text = string.Format(creditsFormat, SaveSystem.Data.credits);
        }

        private void Update()
        {
            HubInteractable near = Nearby();
            bool show = near != null && !GamePause.IsPaused;
            if (promptPanel != null && promptPanel.activeSelf != show)
                promptPanel.SetActive(show);
            if (show && promptText != null)
                promptText.text = near.Prompt;
            if (show && interact != null && interact.WasPressedThisFrame())
                near.Use();
        }

        private HubInteractable Nearby() =>
            desk != null && desk.PlayerInRange ? desk : terminal != null && terminal.PlayerInRange ? terminal : null;

        private void HandleUsed(HubInteractable used)
        {
            if (GamePause.IsPaused)
                return;
            if (used == desk)
                UseDesk();
            else if (used == terminal && shop != null)
                shop.Open();
        }

        /// <summary>The desk: start a run at Level 1.</summary>
        public void UseDesk() => StartRun(1);

        public void StartRun(int level) => RunLauncher.Begin(progression, level, fromLevelSelect: false);
    }
}
