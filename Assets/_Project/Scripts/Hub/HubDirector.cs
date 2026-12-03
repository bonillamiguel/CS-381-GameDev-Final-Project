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

        [Header("Level select (#42)")]
        [Tooltip("Shown at the desk once a boss has been beaten: one button per level, the later ones only when unlocked.")]
        [SerializeField] private GameObject levelSelect;
        [SerializeField] private List<Button> levelButtons = new List<Button>();
        [SerializeField] private Button levelSelectBack;
        [SerializeField] private Text levelSelectNote;
        [SerializeField] private string levelSelectNoteFormat = "// starting later: +{0} free upgrade picks per level skipped";
        [Tooltip("Label of a level that can't be started here: {0} = level number, {1} = the reason (e.g. full game only).")]
        [SerializeField] private string lockedLevelFormat = "<color=#6E6E6E>> level_{0}();  // {1}</color>";

        private int levelCap = int.MaxValue;
        private string lockedNote = "";
        private readonly List<string> levelLabels = new List<string>();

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
            for (int i = 0; i < levelButtons.Count; i++)
            {
                int level = i + 1;
                Text label = levelButtons[i] != null ? levelButtons[i].GetComponentInChildren<Text>() : null;
                levelLabels.Add(label != null ? label.text : "");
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

        /// <summary>
        /// Levels above maxLevel show in the level select as locked (with the note) and can't be started, whatever the save
        /// has unlocked. Used by the playtest (Level 1 only).
        /// </summary>
        public void LockLevelsAbove(int maxLevel, string note)
        {
            levelCap = Mathf.Max(1, maxLevel);
            lockedNote = note ?? "";
        }

        public bool IsLevelLocked(int level) => level > levelCap && !LaunchFlags.UnlockAll;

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
            bool capped = levelCap < int.MaxValue;
            for (int i = 0; i < levelButtons.Count; i++)
            {
                Button b = levelButtons[i];
                if (b == null)
                    continue;
                int level = i + 1;
                bool locked = IsLevelLocked(level);
                // Capped (playtest): every level shows, the ones above the cap locked. Otherwise only unlocked levels show.
                b.gameObject.SetActive(capped || level <= UnlockedLevels);
                b.interactable = !locked;
                Text label = b.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = locked ? string.Format(lockedLevelFormat, level, lockedNote) : levelLabels[i];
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
            if (LevelSelectOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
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

        /// <summary>The desk: a run at Level 1, or the level select once a boss has been beaten.</summary>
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
            if (level < 1 || level > UnlockedLevels || IsLevelLocked(level))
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
