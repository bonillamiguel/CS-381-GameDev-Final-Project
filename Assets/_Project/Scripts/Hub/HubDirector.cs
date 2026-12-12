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
    /// The Hub scene (#41): his apartment. The desk starts a run, the terminal opens the permanent-upgrade shop, the
    /// LeetGrind workstation opens the coding problems.
    /// While he stands at one, the prompt shows and the interact key (Player/Interact, E) uses it.
    /// Arriving (script v2): the first evening plays once (the copy to the old laptop); after a work day, the "Evening."
    /// card. The Hub itself stays quiet: ASSIST's escalation happens at work (WorkplaceSequence).
    /// Shows the credits from the save.
    /// </summary>
    public class HubDirector : MonoBehaviour
    {
        [SerializeField] private ProgressionData progression;
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private HubInteractable desk;
        [SerializeField] private HubInteractable terminal;
        [SerializeField] private UpgradeShopScreen shop;
        [Tooltip("What the desk opens: start_run() and Employee 4472's notes. Without it the desk starts a run directly.")]
        [SerializeField] private DeskMenu deskMenu;
        [Tooltip("The LeetGrind workstation (coding problems for credits) and the list it opens.")]
        [SerializeField] private HubInteractable leetGrind;
        [SerializeField] private Game.LeetGrind.LeetGrindTerminalScreen leetGrindScreen;

        [Header("Level select (#42)")]
        [Tooltip("Shown at the desk once a boss has been beaten: one button per level, the later ones only when unlocked.")]
        [SerializeField] private GameObject levelSelect;
        [SerializeField] private List<Button> levelButtons = new List<Button>();
        [SerializeField] private Button levelSelectBack;
        [SerializeField] private Text levelSelectNote;
        [SerializeField] private string levelSelectNoteFormat = "// starting later: +{0} free upgrade picks per level skipped";

        [Header("UI")]
        [SerializeField] private GameObject promptPanel;
        [SerializeField] private Text promptText;
        [SerializeField] private Text creditsText;
        [SerializeField] private string creditsFormat = "credits = {0};";

        [Header("Arriving (docs/story.md)")]
        [Tooltip("Once per save, the first time he's home after the first morning at work: the copy to the old laptop.")]
        [SerializeField] private DialogueData firstEvening;
        [Tooltip("After every later work day: the \"Evening.\" card.")]
        [SerializeField] private DialogueData evening;

        private InputAction interact;

        /// <summary>The conversation played on arriving (null if none).</summary>
        public DialogueData ArrivalLine { get; private set; }
        public UpgradeShopScreen Shop => shop;
        public HubInteractable Desk => desk;
        public HubInteractable Terminal => terminal;
        public DeskMenu DeskMenu => deskMenu;
        public HubInteractable LeetGrind => leetGrind;
        public Game.LeetGrind.LeetGrindTerminalScreen LeetGrindScreen => leetGrindScreen;

        private void Awake()
        {
            interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
            for (int i = 0; i < levelButtons.Count; i++)
            {
                int level = i + 1;
                if (levelButtons[i] != null)
                    levelButtons[i].onClick.AddListener(() => StartRun(level, fromLevelSelect: true));
            }
            if (levelSelectBack != null)
                levelSelectBack.onClick.AddListener(CloseLevelSelect);
            if (levelSelect != null)
                levelSelect.SetActive(false);
        }

        public bool LevelSelectOpen => levelSelect != null && levelSelect.activeSelf;

        /// <summary>Levels the desk offers: 1 up to the save's highest unlocked level (every level in a build started with -unlockAll).</summary>
        public int UnlockedLevels => Mathf.Clamp(LaunchFlags.UnlockAll ? int.MaxValue : SaveSystem.Data.highestUnlockedLevel,
                                                 1, progression != null ? progression.LevelCount : 1);

        /// <summary>How many level buttons can be started right now.</summary>
        public int PlayableLevelChoices
        {
            get
            {
                int n = 0;
                foreach (Button b in levelButtons)
                    if (b != null && b.gameObject.activeSelf && b.interactable)
                        n++;
                return n;
            }
        }

        /// <summary>The label shown on a level's button (smoke test).</summary>
        public string LevelLabel(int level)
        {
            Button b = level >= 1 && level <= levelButtons.Count ? levelButtons[level - 1] : null;
            Text t = b != null ? b.GetComponentInChildren<Text>() : null;
            return t != null ? t.text : "";
        }

        /// <summary>How many level buttons are showing.</summary>
        public int LevelChoices
        {
            get
            {
                int n = 0;
                foreach (Button b in levelButtons)
                    if (b != null && b.gameObject.activeSelf)
                        n++;
                return n;
            }
        }

        public void OpenLevelSelect()
        {
            if (levelSelect == null || LevelSelectOpen)
                return;
            for (int i = 0; i < levelButtons.Count; i++)
            {
                Button b = levelButtons[i];
                if (b == null)
                    continue;
                // Only unlocked levels show (all of them with -unlockAll).
                b.gameObject.SetActive(i + 1 <= UnlockedLevels);
                b.interactable = true;
            }
            if (levelSelectNote != null && progression != null)
                levelSelectNote.text = string.Format(levelSelectNoteFormat, progression.FreePicksPerSkippedLevel);
            levelSelect.SetActive(true);
            GamePause.Pause(this);
            if (UnityEngine.EventSystems.EventSystem.current != null && levelButtons.Count > 0)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(levelButtons[0].gameObject);
        }

        public void CloseLevelSelect()
        {
            if (!LevelSelectOpen)
                return;
            levelSelect.SetActive(false);
            GamePause.Resume(this);
        }

        private void OnEnable()
        {
            GameEvents.CreditsChanged += HandleCredits;
            if (desk != null) desk.Used += HandleUsed;
            if (terminal != null) terminal.Used += HandleUsed;
            if (leetGrind != null) leetGrind.Used += HandleUsed;
            if (deskMenu != null) deskMenu.StartRunChosen += UseDesk;
        }

        private void OnDisable()
        {
            GameEvents.CreditsChanged -= HandleCredits;
            if (desk != null) desk.Used -= HandleUsed;
            if (terminal != null) terminal.Used -= HandleUsed;
            if (leetGrind != null) leetGrind.Used -= HandleUsed;
            if (deskMenu != null) deskMenu.StartRunChosen -= UseDesk;
        }

        private void Start()
        {
            GamePause.ResetAll();
            ShowCredits();
            RunStats.Current.HubReturnHandled = true;
            SaveData save = SaveSystem.Data;
            if (!save.firstEveningSeen)
            {
                save.firstEveningSeen = true;
                ArrivalLine = firstEvening;
            }
            else if (DayCycle.ArrivingFromWork)
            {
                save.hubReturns++;
                ArrivalLine = evening;
            }
            DayCycle.ArrivingFromWork = false;
            SaveSystem.Save();
            if (runner != null && ArrivalLine != null)
                runner.Play(ArrivalLine);
        }

        private void HandleCredits(int total, int delta) => ShowCredits();

        private void ShowCredits()
        {
            if (creditsText != null)
                creditsText.text = string.Format(creditsFormat, SaveSystem.Data.credits);
        }

        private void Update()
        {
            if (LevelSelectOpen && Game.Controls.MenuInput.BackPressed)
                CloseLevelSelect();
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
            desk != null && desk.PlayerInRange ? desk : terminal != null && terminal.PlayerInRange ? terminal
            : leetGrind != null && leetGrind.PlayerInRange ? leetGrind : null;

        private void HandleUsed(HubInteractable used)
        {
            if (GamePause.IsPaused)
                return;
            if (used == desk && deskMenu != null)
                deskMenu.Open();
            else if (used == desk)
                UseDesk();
            else if (used == terminal && shop != null)
                shop.Open();
            else if (used == leetGrind && leetGrindScreen != null)
                leetGrindScreen.Open();
        }

        /// <summary>start_run() at the desk: a run at Level 1, or the level select once a boss has been beaten.</summary>
        public void UseDesk()
        {
            if (UnlockedLevels > 1 && levelSelect != null)
                OpenLevelSelect();
            else
                StartRun(1, fromLevelSelect: false);
        }

        /// <summary>Starts a run at a level (only an unlocked one). From the level select the tutorial is skipped.</summary>
        public void StartRun(int level, bool fromLevelSelect)
        {
            if (level < 1 || level > UnlockedLevels)
                return;
            if (LevelSelectOpen)
            {
                levelSelect.SetActive(false);
                GamePause.Resume(this);
            }
            RunLauncher.Begin(progression, level, fromLevelSelect);
        }
    }
}
