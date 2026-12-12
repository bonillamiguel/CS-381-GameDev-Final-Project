using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Hub
{
    /// <summary>
    /// S22: the Hub's objective line for a new player ("// the archive is on your desk. [E] desk.open();"), under the
    /// credits. Shown whenever nothing is paused (no dialogue, no screen) until the desk menu has been opened once (save
    /// flag deskOpened). Text from the `hub-desk-hint` DialogueData (docs/story.md; its first line), or
    /// `hub-desk-hint-gamepad` while a gamepad is in use (it switches live).
    /// </summary>
    public class DeskHint : MonoBehaviour
    {
        [SerializeField] private DialogueData hint;
        [Tooltip("The same line for a gamepad (`hub-desk-hint-gamepad`). Optional.")]
        [SerializeField] private DialogueData gamepadHint;
        [SerializeField] private Text hintText;
        [Tooltip("Opening this menu once ends the hint for good.")]
        [SerializeField] private DeskMenu deskMenu;

        /// <summary>The line is on screen.</summary>
        public bool Shown => hintText != null && hintText.gameObject.activeSelf;
        public string ShownText => hintText != null ? hintText.text : "";

        /// <summary>The line for keyboard and mouse or for a gamepad (smoke test).</summary>
        public string TextFor(bool gamepad)
        {
            DialogueData data = gamepad && gamepadHint != null ? gamepadHint : hint;
            return data != null && data.Lines.Count > 0 && data.Lines[0] != null ? data.Lines[0].text : "";
        }

        private bool Wanted => hint != null && !SaveSystem.Data.deskOpened && !GamePause.IsPaused;

        private void OnEnable()
        {
            if (deskMenu != null)
                deskMenu.Opened += HandleDeskOpened;
        }

        private void OnDisable()
        {
            if (deskMenu != null)
                deskMenu.Opened -= HandleDeskOpened;
        }

        private void HandleDeskOpened()
        {
            if (SaveSystem.Data.deskOpened)
                return;
            SaveSystem.Data.deskOpened = true;
            SaveSystem.Save();
            Apply();
        }

        private void Start() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            if (hintText == null)
                return;
            bool show = Wanted;
            if (hintText.gameObject.activeSelf != show)
                hintText.gameObject.SetActive(show);
            if (show)
            {
                string text = TextFor(Game.Controls.ControlScheme.UsingGamepad);
                if (hintText.text != text)
                    hintText.text = text;
            }
        }
    }
}
