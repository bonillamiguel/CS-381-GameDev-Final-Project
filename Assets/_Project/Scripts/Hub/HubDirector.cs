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
    /// card. The Hub itself stays quiet: ASSIST's escalation happens at work (WorkplaceSequence); at home it says one
    /// line an evening at most (after a LeetGrind solve, or about a new thing in the apartment), each once.
    /// Things in the apartment (ApartmentObject) show as the story moves on; E plays his line about each once.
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

        [Header("The apartment (docs/story.md)")]
        [SerializeField] private List<ApartmentObject> apartment = new List<ApartmentObject>();
        [Tooltip("ASSIST, once, after he solves a LeetGrind problem at home.")]
        [SerializeField] private DialogueData assistLeetGrind;

        private InputAction interact;

        /// <summary>The conversation played on arriving (null if none).</summary>
        public DialogueData ArrivalLine { get; private set; }
        /// <summary>ASSIST's line at home this evening (null if none yet): one at most.</summary>
        public DialogueData AssistHomeLine { get; private set; }
        public IReadOnlyList<ApartmentObject> Apartment => apartment;
        private DialogueData pendingAssist;
        private bool solvedThisEvening;

        public ApartmentObject Thing(string id)
        {
            foreach (ApartmentObject a in apartment)
                if (a != null && a.Id == id)
                    return a;
            return null;
        }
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

        [Tooltip("The last level the desk offers (script v2: the Core is never chosen, ASSIST forces him in after Godrick). " +
                 "-unlockAll still offers every level.")]
        [SerializeField, Min(1)] private int deskMaxLevel = 2;

        /// <summary>
        /// Levels the desk offers: 1 up to the save's highest unlocked level, at most Desk Max Level (every level in a build
        /// started with -unlockAll).
        /// </summary>
        public int UnlockedLevels => LaunchFlags.UnlockAll
            ? Mathf.Max(1, progression != null ? progression.LevelCount : 1)
            : Mathf.Clamp(SaveSystem.Data.highestUnlockedLevel, 1, Mathf.Min(deskMaxLevel, progression != null ? progression.LevelCount : 1));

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
            if (leetGrindScreen != null) leetGrindScreen.Solved += HandleSolved;
            foreach (ApartmentObject a in apartment)
                if (a != null && a.Interactable != null)
                    a.Interactable.Used += HandleUsed;
        }

        private void OnDisable()
        {
            GameEvents.CreditsChanged -= HandleCredits;
            if (desk != null) desk.Used -= HandleUsed;
            if (terminal != null) terminal.Used -= HandleUsed;
            if (leetGrind != null) leetGrind.Used -= HandleUsed;
            if (deskMenu != null) deskMenu.StartRunChosen -= UseDesk;
            if (leetGrindScreen != null) leetGrindScreen.Solved -= HandleSolved;
            foreach (ApartmentObject a in apartment)
                if (a != null && a.Interactable != null)
                    a.Interactable.Used -= HandleUsed;
        }

        private void HandleSolved(Game.LeetGrind.CodingProblem problem, int paid) => solvedThisEvening = true;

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
            foreach (ApartmentObject a in apartment)
                if (a != null)
                    a.Refresh();
            // ASSIST about a new thing in the apartment (the dragon drawing), after the arrival line.
            foreach (ApartmentObject a in apartment)
                if (a != null && a.Available && a.AssistLine != null && !save.HasAssistHomeSeen(a.AssistLine.Id))
                {
                    pendingAssist = a.AssistLine;
                    break;
                }
            if (runner != null && ArrivalLine != null)
                runner.Play(ArrivalLine);
        }

        /// <summary>Plays ASSIST's line at home once nothing else is going on (one an evening, each once per save).</summary>
        private void UpdateAssistAtHome()
        {
            if (AssistHomeLine != null || runner == null)
                return;
            if (pendingAssist == null && solvedThisEvening && assistLeetGrind != null && !SaveSystem.Data.HasAssistHomeSeen(assistLeetGrind.Id))
                pendingAssist = assistLeetGrind;
            if (pendingAssist == null || runner.IsPlaying || GamePause.IsPaused || (leetGrindScreen != null && leetGrindScreen.InUse))
                return;
            AssistHomeLine = pendingAssist;
            pendingAssist = null;
            SaveSystem.Data.AddAssistHomeSeen(AssistHomeLine.Id);
            SaveSystem.Save();
            runner.Play(AssistHomeLine);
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
            UpdateAssistAtHome();
            HubInteractable near = Nearby();
            bool show = near != null && !GamePause.IsPaused && (runner == null || !runner.IsPlaying);
            if (promptPanel != null && promptPanel.activeSelf != show)
                promptPanel.SetActive(show);
            if (show && promptText != null)
                promptText.text = near.Prompt;
            if (show && interact != null && interact.WasPressedThisFrame())
                near.Use();
        }

        /// <summary>The closest thing he's in range of (the dice sit on the desk, the drawing on the fridge).</summary>
        private HubInteractable Nearby()
        {
            HubInteractable best = null;
            void Consider(HubInteractable h)
            {
                if (h != null && h.isActiveAndEnabled && h.PlayerInRange && (best == null || h.DistanceToPlayer < best.DistanceToPlayer))
                    best = h;
            }
            Consider(desk);
            Consider(terminal);
            Consider(leetGrind);
            foreach (ApartmentObject a in apartment)
                if (a != null && a.Usable)
                    Consider(a.Interactable);
            return best;
        }

        /// <summary>E on a thing in the apartment: his line about it, once.</summary>
        public bool UseThing(ApartmentObject thing)
        {
            if (thing == null || !thing.Usable || thing.Line == null || runner == null || runner.IsPlaying || GamePause.IsPaused)
                return false;
            thing.MarkSeen();
            runner.Play(thing.Line);
            return true;
        }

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
            else
                foreach (ApartmentObject a in apartment)
                    if (a != null && used == a.Interactable)
                    {
                        UseThing(a);
                        break;
                    }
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
