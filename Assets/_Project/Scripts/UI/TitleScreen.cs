using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Title scene menu: Play (loads the first level), Controls (shows the controls panel), Quit.
    /// The controls text is a serialized field (data, not code). Esc or Back closes the controls panel.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [Tooltip("Scene loaded by Play. Must be in the build settings.")]
        [SerializeField] private string firstLevelScene = "Level1_Cyberjunk";
        [SerializeField] private Button playButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button quitButton;

        [Header("Controls panel")]
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private Text controlsText;
        [SerializeField] private Button controlsBackButton;
        [SerializeField, TextArea(6, 20)] private string controls =
            "// controls\n" +
            "move     = WASD / arrows;\n" +
            "aim      = mouse;\n" +
            "attack   = left click;      // hold to keep firing / swinging\n" +
            "special  = right click;     // Step Over (Debugger), Pounce (Knives)\n" +
            "dash     = space;           // invincible while dashing\n" +
            "reload   = R;\n" +
            "weapon   = 1 / 2 / Q;\n" +
            "upgrade  = 1 / 2 / 3 or click;  reroll = R;";

        private void Awake()
        {
            playButton.onClick.AddListener(Play);
            controlsButton.onClick.AddListener(ShowControls);
            quitButton.onClick.AddListener(SceneFlow.Quit);
            controlsBackButton.onClick.AddListener(HideControls);
            if (controlsText != null)
                controlsText.text = controls;
        }

        private void Start()
        {
            GamePause.ResetAll(); // coming back from a run that ended paused
            HideControls();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && controlsPanel.activeSelf)
                HideControls();
        }

        public void Play() => SceneFlow.Load(firstLevelScene);

        public void ShowControls()
        {
            controlsPanel.SetActive(true);
            Select(controlsBackButton);
        }

        public void HideControls()
        {
            controlsPanel.SetActive(false);
            Select(playButton);
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null && button != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
