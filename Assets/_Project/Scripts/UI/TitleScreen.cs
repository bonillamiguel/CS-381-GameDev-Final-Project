using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Title scene menu:
    ///   continue()  only when the real save exists: loads the Hub (or the Opening if it was never finished);
    ///   new_game()  asks first, then wipes the real save and plays the Opening;
    ///   controls()  shows the controls panel (text from the `controls` DialogueData, docs/story.md);
    ///   settings()  master, music and sound-effects volume, fullscreen (SettingsPanel, the same as the pause menu's);
    ///   quit().
    /// Esc closes the controls, settings or confirm panel.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] private ProgressionData progression;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("New game confirm")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        [Header("Controls panel")]
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private Text controlsText;
        [SerializeField] private Button controlsBackButton;
        [SerializeField] private DialogueData controls;
        [Tooltip("The controls for a gamepad (`controls-gamepad`), shown while one is in use.")]
        [SerializeField] private DialogueData gamepadControls;

        [Header("Settings panel")]
        [Tooltip("The overlay that holds the settings window (shown and hidden as a whole).")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private Button settingsBackButton;

        public bool ConfirmOpen => confirmPanel != null && confirmPanel.activeSelf;
        public bool ContinueAvailable => continueButton != null && continueButton.gameObject.activeSelf;
        public bool SettingsShown => settingsPanel != null && settingsPanel.activeSelf;
        public bool ControlsShown => controlsPanel != null && controlsPanel.activeSelf;
        public string ControlsText => controlsText != null ? controlsText.text : "";
        /// <summary>The settings() panel (volumes, fullscreen).</summary>
        public SettingsPanel Settings => settings;

        private void Awake()
        {
            continueButton.onClick.AddListener(Continue);
            newGameButton.onClick.AddListener(AskNewGame);
            controlsButton.onClick.AddListener(ShowControls);
            settingsButton.onClick.AddListener(ShowSettings);
            settingsBackButton.onClick.AddListener(HideSettings);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            controlsBackButton.onClick.AddListener(HideControls);
            confirmYesButton.onClick.AddListener(NewGame);
            confirmNoButton.onClick.AddListener(HideConfirm);
            RefreshControls();
        }

        private void OnEnable() => Game.Controls.ControlScheme.Changed += HandleControlsChanged;
        private void OnDisable() => Game.Controls.ControlScheme.Changed -= HandleControlsChanged;
        private void HandleControlsChanged(bool _) => RefreshControls();

        private void RefreshControls()
        {
            if (controlsText != null)
                controlsText.text = ControlsFormatter.Format(controls, gamepadControls);
        }

        private void Start()
        {
            GamePause.ResetAll(); // coming back from a run that ended paused
            SaveSystem.UseSlot(SaveSystem.MainSlot);
            continueButton.gameObject.SetActive(SaveSystem.Exists(SaveSystem.MainSlot));
            controlsPanel.SetActive(false);
            settingsPanel.SetActive(false);
            confirmPanel.SetActive(false);
            Select(ContinueAvailable ? continueButton : newGameButton);
        }

        private void Update()
        {
            if (!Game.Controls.MenuInput.BackPressed)
                return;
            if (controlsPanel.activeSelf)
                HideControls();
            else if (settingsPanel.activeSelf)
                HideSettings();
            else if (confirmPanel.activeSelf)
                HideConfirm();
        }

        /// <summary>Loads the real save and goes to the Hub (or the Opening, if it was never seen).</summary>
        public void Continue()
        {
            SaveSystem.UseSlot(SaveSystem.MainSlot);
            RunStats.StartNew(); // nothing from an earlier session counts as "coming back from a run"
            SceneFlow.Load(DayCycle.ContinueScene(progression, SaveSystem.Data)); // the opening, the first morning, or home
        }

        /// <summary>Shows the "wipe the save?" prompt, or starts straight away if there's no save to lose.</summary>
        public void AskNewGame()
        {
            if (!SaveSystem.Exists(SaveSystem.MainSlot))
            {
                NewGame();
                return;
            }
            confirmPanel.SetActive(true);
            Select(confirmNoButton);
        }

        /// <summary>Wipes the real save and plays the Opening.</summary>
        public void NewGame()
        {
            SaveSystem.UseSlot(SaveSystem.MainSlot);
            SaveSystem.Wipe();
            RunStats.StartNew();
            SceneFlow.Load(progression.OpeningScene);
        }

        public void HideConfirm()
        {
            confirmPanel.SetActive(false);
            Select(newGameButton);
        }

        public void ShowControls()
        {
            RefreshControls();
            controlsPanel.SetActive(true);
            Select(controlsBackButton);
        }

        public void HideControls()
        {
            controlsPanel.SetActive(false);
            Select(ContinueAvailable ? continueButton : newGameButton);
        }

        public void ShowSettings()
        {
            settings.Refresh();
            settingsPanel.SetActive(true);
            Select(settingsBackButton);
        }

        public void HideSettings()
        {
            settingsPanel.SetActive(false);
            Select(settingsButton);
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null && button != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
