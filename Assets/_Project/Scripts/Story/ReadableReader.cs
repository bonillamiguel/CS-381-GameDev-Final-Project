using Game.Meta;
using Game.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Story
{
    /// <summary>
    /// One per level scene: while the player stands on a Readable, shows its prompt ("[E] read") at the bottom of the
    /// screen, and the interact key (Player/Interact) opens its lines in the dialogue box (paused, like any dialogue).
    /// </summary>
    public class ReadableReader : MonoBehaviour
    {
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private GameObject promptPanel;
        [SerializeField] private Text promptText;
        [Tooltip("Player/Interact from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference interactAction;

        private InputAction interact;

        /// <summary>The prompt on screen right now ("" when hidden).</summary>
        public string PromptShown => promptPanel != null && promptPanel.activeSelf && promptText != null ? promptText.text : "";

        private void Awake()
        {
            interact = InputLookup.Resolve(interactAction, "Player/Interact");
            if (promptPanel != null)
                promptPanel.SetActive(false);
        }

        private void OnEnable() => InputLookup.EnableIfNeeded(interact);

        private void Update()
        {
            Readable near = Readable.Current;
            bool usable = near != null && runner != null && !runner.IsPlaying && !GamePause.PlayerInputLocked;
            if (promptPanel != null && promptPanel.activeSelf != usable)
                promptPanel.SetActive(usable);
            if (!usable)
                return;
            if (promptText != null && promptText.text != near.Prompt)
                promptText.text = near.Prompt;
            if (InputLookup.Pressed(interact))
                TryRead(near);
        }

        /// <summary>Opens the readable's lines in the dialogue box. False if something else is playing.</summary>
        public bool TryRead(Readable readable)
        {
            if (readable == null || runner == null || readable.Source == null ||
                !runner.PlayRange(readable.Source, readable.FirstLine, readable.LineCount))
                return false;
            readable.MarkRead();
            return true;
        }
    }
}
