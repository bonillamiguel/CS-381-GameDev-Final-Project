using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Story
{
    /// <summary>
    /// Plays a DialogueData in the dialogue box: speaker, text typed out letter by letter (unscaled time), and the
    /// portrait when the line has one. The advance input (Space, Enter or left click) first finishes the line being
    /// typed, and the next press goes to the next line; after the last line the box closes.
    ///
    /// Gameplay is paused (GamePause) while it plays. Raises GameEvents.DialogueStarted when it opens and
    /// DialogueEnded when it closes, with the DialogueData.
    ///
    ///   runner.Play(dialogue);   // false if a conversation is already playing
    ///   runner.PlayRange(dialogue, 3, 1);   // only line 3 (e.g. one message out of a list of them)
    ///
    /// Editor only: F7 plays Debug Dialogue (placeholder lines).
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        [Tooltip("The dialogue box; switched on while playing. Must be a child, not this object.")]
        [SerializeField] private GameObject root;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text lineText;
        [SerializeField] private Image portrait;
        [Tooltip("Hidden with the portrait when a line has none (e.g. the portrait's frame). Optional.")]
        [SerializeField] private GameObject portraitFrame;
        [Tooltip("Shown when the line is fully typed, e.g. \"[Space]\". Optional.")]
        [SerializeField] private GameObject continueHint;
        [Tooltip("Holds the speaker and the line; its left edge moves so the text uses the portrait's space when there is none.")]
        [SerializeField] private RectTransform textBlock;
        [SerializeField] private float textLeftWithPortrait = 270f;
        [SerializeField] private float textLeftWithoutPortrait = 40f;

        [Header("Typing")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 45f;
        [Tooltip("Presses are ignored for this long (real seconds) after the box opens, so the key that started it doesn't skip.")]
        [SerializeField, Min(0f)] private float inputGrace = 0.2f;

        [Header("Debug (Editor only)")]
        [SerializeField] private DialogueData debugDialogue;
        [SerializeField] private Key debugPlayKey = Key.F7;

        private DialogueData dialogue;
        private int lineIndex;
        private int endLine; // one past the last line to show
        private float typedChars;
        private string fullText = "";
        private float openedAt;

        public bool IsPlaying => dialogue != null;
        public DialogueData Current => dialogue;
        public int LineIndex => lineIndex;
        /// <summary>The current line is still being typed out.</summary>
        public bool IsTyping => IsPlaying && VisibleCharacters < fullText.Length;
        public int VisibleCharacters => Mathf.Min(fullText.Length, Mathf.FloorToInt(typedChars));
        public string ShownText => lineText != null ? lineText.text : "";
        public string ShownSpeaker => speakerText != null ? speakerText.text : "";
        public DialogueData DebugDialogue => debugDialogue;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnDisable()
        {
            if (IsPlaying)
                End();
        }

        /// <summary>Starts a conversation (pauses the game). False if one is playing or it has no lines.</summary>
        public bool Play(DialogueData data) => data != null && PlayRange(data, 0, data.Lines.Count);

        /// <summary>
        /// Plays count lines of a conversation from line first (DialogueStarted / Ended still carry the whole asset).
        /// False if one is playing, or the range has no lines.
        /// </summary>
        public bool PlayRange(DialogueData data, int first, int count)
        {
            if (IsPlaying || data == null || root == null || first < 0 || count <= 0 || first >= data.Lines.Count)
                return false;
            dialogue = data;
            endLine = Mathf.Min(data.Lines.Count, first + count);
            openedAt = Time.unscaledTime;
            GamePause.Pause(this);
            root.SetActive(true);
            ShowLine(first);
            GameEvents.RaiseDialogueStarted(data);
            return true;
        }

        /// <summary>The advance press: finishes the line being typed, else goes to the next line (or ends).</summary>
        public void Advance()
        {
            if (!IsPlaying)
                return;
            if (IsTyping)
            {
                typedChars = fullText.Length;
                Refresh();
            }
            else if (lineIndex + 1 < endLine)
            {
                ShowLine(lineIndex + 1);
            }
            else
            {
                End();
            }
        }

        private void ShowLine(int index)
        {
            lineIndex = index;
            DialogueLine line = dialogue.Lines[index];
            fullText = line?.text ?? "";
            typedChars = 0f;
            if (speakerText != null)
                speakerText.text = line?.speaker ?? "";
            bool hasPortrait = line != null && line.portrait != null;
            if (portrait != null)
            {
                portrait.sprite = hasPortrait ? line.portrait : null;
                portrait.gameObject.SetActive(hasPortrait);
            }
            if (portraitFrame != null)
                portraitFrame.SetActive(hasPortrait);
            if (textBlock != null)
                textBlock.offsetMin = new Vector2(hasPortrait ? textLeftWithPortrait : textLeftWithoutPortrait, textBlock.offsetMin.y);
            Refresh();
        }

        private void End()
        {
            DialogueData ended = dialogue;
            dialogue = null;
            fullText = "";
            if (root != null)
                root.SetActive(false);
            GamePause.Resume(this);
            GameEvents.RaiseDialogueEnded(ended);
        }

        private void Update()
        {
            if (!IsPlaying)
            {
#if UNITY_EDITOR
                Keyboard kb = Keyboard.current;
                if (debugDialogue != null && kb != null && kb[debugPlayKey].wasPressedThisFrame && !GamePause.IsPaused)
                    Play(debugDialogue);
#endif
                return;
            }

            if (IsTyping)
            {
                typedChars += charactersPerSecond * Time.unscaledDeltaTime;
                Refresh();
            }
            if (Time.unscaledTime >= openedAt + inputGrace && AdvancePressed())
                Advance();
        }

        private void Refresh()
        {
            if (lineText != null)
                lineText.text = fullText.Substring(0, VisibleCharacters);
            if (continueHint != null)
                continueHint.SetActive(!IsTyping);
        }

        private static bool AdvancePressed()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                                   kb.numpadEnterKey.wasPressedThisFrame)) ||
                   (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }
    }
}
