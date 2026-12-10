using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The pause menu (#51), in every level scene and in the Hub. The Hub's has no build() or quit_to_hub() (those buttons
    /// are left empty there). Esc opens it, but never on the same press that closed something else
    /// (build screen, Java editor, dialogue): it only opens if the game wasn't paused on the previous frame either.
    ///   resume()       closes it (Esc too);
    ///   build()        closes it and opens the build screen (the same BuildScreen panel as Tab);
    ///   controls()     every key (the `controls` DialogueData, docs/story.md);
    ///   settings()     master, music and sound-effects volume, fullscreen (SettingsPanel, the same as the Title's;
    ///                  GameSettings, saved per machine);
    ///   archive.index  the bestiary (BestiaryScreen); Esc or back returns here;
    ///   quit_to_hub()  ends the run (Quit) and loads the Hub (credits are already saved); disabled in the Core
    ///                  (script v2: ASSIST has hijacked the session, "logout disabled");
    ///   quit_to_title() the same, to the Title.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Text controlsText;
        [SerializeField] private DialogueData controls;
        [Tooltip("The controls for a gamepad (`controls-gamepad`), shown while one is in use.")]
        [SerializeField] private DialogueData gamepadControls;
        [SerializeField] private ProgressionData progression;
        [SerializeField] private BuildScreen buildScreen;

        [Header("Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button buildButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitToHubButton;
        [SerializeField] private Button quitToTitleButton;
        [SerializeField] private Button controlsBackButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button archiveButton;

        [Header("archive.index")]
        [SerializeField] private BestiaryScreen bestiary;

        [Header("Settings")]
        [SerializeField] private SettingsPanel settings;

        [Header("The forced Core")]
        [Tooltip("From this level on, quit_to_hub() is disabled (logout disabled).")]
        [SerializeField, Min(1)] private int logoutDisabledFromLevel = 3;
        [SerializeField] private string logoutDisabledLabel = "// logout disabled";
        private bool logoutDisabled;

        /// <summary>quit_to_hub() is shown but disabled (the Core).</summary>
        public bool QuitToHubDisabled => logoutDisabled;

        private bool open;
        private bool pausedLastFrame;
        private bool runOver;
        private bool archiveOpen;

        public bool IsOpen => open;
        public bool ControlsShown => controlsPanel != null && controlsPanel.activeSelf;
        public bool SettingsShown => settingsPanel != null && settingsPanel.activeSelf;
        public string ControlsText => controlsText != null ? controlsText.text : "";
        /// <summary>The settings() panel (volumes, fullscreen).</summary>
        public SettingsPanel Settings => settings;
        /// <summary>build() is on this menu (not in the Hub).</summary>
        public bool HasBuild => buildButton != null && buildButton.gameObject.activeInHierarchy;
        /// <summary>quit_to_hub() is on this menu (not in the Hub).</summary>
        public bool HasQuitToHub => quitToHubButton != null && quitToHubButton.gameObject.activeInHierarchy;
        public bool HasQuitToTitle => quitToTitleButton != null && quitToTitleButton.gameObject.activeInHierarchy;
        public bool HasArchive => archiveButton != null && bestiary != null;
        /// <summary>archive.index is open from this menu.</summary>
        public bool ArchiveShown => archiveOpen && bestiary != null && bestiary.IsOpen;
        public BestiaryScreen Bestiary => bestiary;

        private void Awake()
        {
            resumeButton.onClick.AddListener(Close);
            if (buildButton != null)
                buildButton.onClick.AddListener(OpenBuild);
            controlsButton.onClick.AddListener(() => ShowPanel(controlsPanel, controlsBackButton));
            settingsButton.onClick.AddListener(() => ShowPanel(settingsPanel, settingsBackButton));
            if (quitToHubButton != null)
                quitToHubButton.onClick.AddListener(QuitToHub);
            quitToTitleButton.onClick.AddListener(QuitToTitle);
            controlsBackButton.onClick.AddListener(ShowMain);
            settingsBackButton.onClick.AddListener(ShowMain);
            if (archiveButton != null)
                archiveButton.onClick.AddListener(ShowArchive);
            if (bestiary != null && bestiary.BackButton != null)
                bestiary.BackButton.onClick.AddListener(() => { if (archiveOpen) ShowMain(); });
            RefreshControls();
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += HandleRunOver;
            GameEvents.RunEnded += HandleRunEnded;
            GameEvents.FloorStarted += HandleFloorStarted;
            Game.Controls.ControlScheme.Changed += HandleControlsChanged;
        }

        private void HandleControlsChanged(bool _) => RefreshControls();

        private void RefreshControls()
        {
            if (controlsText != null)
                controlsText.text = ControlsFormatter.Format(controls, gamepadControls);
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= HandleRunOver;
            GameEvents.RunEnded -= HandleRunEnded;
            GameEvents.FloorStarted -= HandleFloorStarted;
            Game.Controls.ControlScheme.Changed -= HandleControlsChanged;
            if (open)
                Close();
        }

        private void HandleRunEnded(RunResult _) => HandleRunOver();

        private void HandleRunOver()
        {
            runOver = true;
            if (open)
                Close();
        }

        private void Update()
        {
            if (open && Game.Controls.MenuInput.BackPressed)
            {
                if (ControlsShown || SettingsShown || ArchiveShown)
                    ShowMain();
                else
                    Close();
            }
            else if (!open && Game.Controls.MenuInput.PausePressed && CanOpen)
            {
                Open();
            }
        }

        // Read after every other Update, so a press that closed another screen this frame still sees "was paused".
        private void LateUpdate() => pausedLastFrame = GamePause.IsPaused;

        /// <summary>True if Esc would open it now: nothing else paused this frame or the one before, the run is going.</summary>
        public bool CanOpen => !open && !runOver && root != null && !GamePause.IsPaused && !pausedLastFrame;

        public bool Open()
        {
            if (!CanOpen)
                return false;
            open = true;
            GamePause.Pause(this);
            root.SetActive(true);
            ShowMain();
            return true;
        }

        public void Close()
        {
            if (!open)
                return;
            open = false;
            CloseArchive();
            root.SetActive(false);
            GamePause.Resume(this);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>build(): the build screen (Tab) over the game.</summary>
        public void OpenBuild()
        {
            Close();
            if (buildScreen != null)
                buildScreen.Open();
        }

        public void ShowControls() => ShowPanel(controlsPanel, controlsBackButton);
        public void ShowSettings() => ShowPanel(settingsPanel, settingsBackButton);

        private void ShowPanel(GameObject panel, Button back)
        {
            mainPanel.SetActive(false);
            controlsPanel.SetActive(panel == controlsPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            if (panel == settingsPanel && settings != null)
                settings.Refresh();
            if (panel == controlsPanel)
                RefreshControls();
            Select(back);
        }

        /// <summary>archive.index over the menu (the menu's panel hides until it closes).</summary>
        public void ShowArchive()
        {
            if (bestiary == null)
                return;
            mainPanel.SetActive(false);
            controlsPanel.SetActive(false);
            settingsPanel.SetActive(false);
            archiveOpen = true;
            bestiary.Open();
        }

        private void CloseArchive()
        {
            if (!archiveOpen)
                return;
            archiveOpen = false;
            bestiary?.Close();
        }

        public void ShowMain()
        {
            CloseArchive();
            mainPanel.SetActive(true);
            controlsPanel.SetActive(false);
            settingsPanel.SetActive(false);
            Select(resumeButton);
        }

        /// <summary>quit_to_hub(): the run ends like any other (script v2): he sleeps, works the next day, then the Hub.</summary>
        public void QuitToHub()
        {
            if (logoutDisabled)
                return;
            Leave(progression != null ? progression.WorkplaceScene : "Workplace");
        }

        private void HandleFloorStarted(FloorData floor)
        {
            logoutDisabled = floor != null && floor.LevelNumber >= logoutDisabledFromLevel;
            if (quitToHubButton == null)
                return;
            quitToHubButton.interactable = !logoutDisabled;
            Text label = quitToHubButton.GetComponentInChildren<Text>();
            if (label != null && logoutDisabled)
                label.text = logoutDisabledLabel;
        }
        public void QuitToTitle() => Leave(progression != null ? progression.TitleScene : "Title");

        private void Leave(string scene)
        {
            if (RunStats.Current.Started && !RunStats.Current.Ended)
                RunStats.Current.Result = RunResult.Quit; // leaving a run (in the Hub there's none going)
            Close();
            SceneFlow.Load(scene);
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null && button != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
