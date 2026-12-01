using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.UI
{
    /// <summary>
    /// The build screen: Tab opens it (BuildPanel: weapons, upgrades, stats), Tab or Esc closes it. The game is paused
    /// (GamePause) while it's open. It doesn't open while something else has paused the game (upgrade screen, code
    /// editor, dialogue), while a text field has focus, or after the run ended.
    /// </summary>
    public class BuildScreen : MonoBehaviour
    {
        [Tooltip("The whole screen; switched on while open. Must be a child, not this object.")]
        [SerializeField] private GameObject root;
        [SerializeField] private BuildPanel panel;

        private bool open;
        private bool runOver;

        public bool IsOpen => open;
        public BuildPanel Panel => panel;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied += HandleRunOver;
            GameEvents.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= HandleRunOver;
            GameEvents.RunEnded -= HandleRunEnded;
            if (open)
                Close();
        }

        private void HandleRunOver()
        {
            runOver = true;
            if (open)
                Close();
        }

        private void HandleRunEnded(RunResult result) => HandleRunOver();

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (open)
            {
                if (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                    Close();
            }
            else if (keyboard.tabKey.wasPressedThisFrame)
            {
                Open();
            }
        }

        /// <summary>True if Open() would open it now.</summary>
        public bool CanOpen => !open && !runOver && root != null && !GamePause.IsPaused && !TextFieldFocused();

        /// <summary>Opens the screen (pauses). False if it can't open right now (see CanOpen).</summary>
        public bool Open()
        {
            if (!CanOpen)
                return false;
            open = true;
            GamePause.Pause(this);
            root.SetActive(true);
            if (panel != null)
                panel.Refresh();
            return true;
        }

        public void Close()
        {
            if (!open)
                return;
            open = false;
            if (root != null)
                root.SetActive(false);
            GamePause.Resume(this);
        }

        public void Toggle()
        {
            if (open)
                Close();
            else
                Open();
        }

        /// <summary>A text field (legacy or TMP) is selected: Tab belongs to it.</summary>
        private static bool TextFieldFocused()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null &&
                   (selected.GetComponent<UnityEngine.UI.InputField>() != null || selected.GetComponent<TMPro.TMP_InputField>() != null);
        }
    }
}
