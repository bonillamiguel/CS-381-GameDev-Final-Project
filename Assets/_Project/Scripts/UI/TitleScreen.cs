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
    ///   quit().
    /// (The playtest() button is owned by PlaytestMode, not this script.) Esc closes the controls or the confirm panel.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] private ProgressionData progression;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button controlsButton;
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

        public bool ConfirmOpen => confirmPanel != null && confirmPanel.activeSelf;
        public bool ContinueAvailable => continueButton != null && continueButton.gameObject.activeSelf;

        private void Awake()
        {
            continueButton.onClick.AddListener(Continue);
            newGameButton.onClick.AddListener(AskNewGame);
            controlsButton.onClick.AddListener(ShowControls);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            controlsBackButton.onClick.AddListener(HideControls);
            confirmYesButton.onClick.AddListener(NewGame);
            confirmNoButton.onClick.AddListener(HideConfirm);
            if (controlsText != null)
                controlsText.text = ControlsFormatter.Format(controls);
        }

        private void Start()
        {
            GamePause.ResetAll(); // coming back from a run that ended paused
            SaveSystem.UseSlot(SaveSystem.MainSlot); // the title always starts on the real save (playtest switches)
            continueButton.gameObject.SetActive(SaveSystem.Exists(SaveSystem.MainSlot));
            controlsPanel.SetActive(false);
            confirmPanel.SetActive(false);
            Select(ContinueAvailable ? continueButton : newGameButton);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
                return;
            if (controlsPanel.activeSelf)
                HideControls();
            else if (confirmPanel.activeSelf)
                HideConfirm();
        }

        /// <summary>Loads the real save and goes to the Hub (or the Opening, if it was never seen).</summary>
        public void Continue()
        {
            SaveSystem.UseSlot(SaveSystem.MainSlot);
            RunStats.StartNew(); // nothing from an earlier session counts as "coming back from a run"
            SceneFlow.Load(SaveSystem.Data.openingSeen ? progression.HubScene : progression.OpeningScene);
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
            controlsPanel.SetActive(true);
            Select(controlsBackButton);
        }

        public void HideControls()
        {
            controlsPanel.SetActive(false);
            Select(ContinueAvailable ? continueButton : newGameButton);
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null && button != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
