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
    /// Special speakers (docs/story.md) are never shown as a name:
    ///   card    a full-screen card (dark, centred text), e.g. "floor 2 of 3: Konbini Plaza." A press advances it, or it
    ///           advances by itself after Card Seconds;
    ///   title   a game's title card, "NAME | tagline": the name big, the tagline under it (timed like a card);
    ///   system  system text in the box, in System Color, with no speaker name;
    ///   choice  "A | B": the options as buttons in the box (click, or move and submit). The pick is LastChoice
    ///           (0-based); the advance press doesn't skip it, but Advance() from code picks the selected one.
    ///
    /// Editor only: F7 plays Debug Dialogue (placeholder lines).
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public const string CardSpeaker = "card";
        public const string TitleSpeaker = "title";
        public const string SystemSpeaker = "system";
        public const string ChoiceSpeaker = "choice";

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

        [Header("Cards and system text")]
        [Tooltip("The dialogue box itself (hidden while a card shows). Optional: without it cards show over the box.")]
        [SerializeField] private GameObject box;
        [Tooltip("Full-screen card for `card` and `title` lines. Optional: without it they show in the box.")]
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private Text cardText;
        [Tooltip("The big name on a `title` card.")]
        [SerializeField] private Text cardTitle;
        [Tooltip("Real seconds a card stays before it advances by itself.")]
        [SerializeField, Min(0.5f)] private float cardSeconds = 3.2f;
        [SerializeField, Min(0f)] private float cardFadeSeconds = 0.35f;
        [SerializeField] private Color systemColor = new Color(0.42f, 0.85f, 0.55f, 1f);
        [SerializeField] private Color lineColor = new Color(0.83f, 0.83f, 0.83f, 1f);

        [Header("Choices")]
        [Tooltip("Holds the option buttons; shown only on a `choice` line.")]
        [Header("Speaker colours (S8)")]
        [SerializeField] private SpeakerStyleData speakerStyles;
        [SerializeField] private Image boxImage;
        [SerializeField] private Image stripeImage;

        [SerializeField] private GameObject choiceRoot;
        [SerializeField] private System.Collections.Generic.List<Button> choiceButtons = new System.Collections.Generic.List<Button>();

        [Header("Debug (Editor only)")]
        [SerializeField] private DialogueData debugDialogue;
        [SerializeField] private Key debugPlayKey = Key.F7;

        private DialogueData dialogue;
        private int lineIndex;
        private int endLine; // one past the last line to show
        private float typedChars;
        private string fullText = "";
        private float openedAt;
        private float lineShownAt;
        private bool showingCard;
        private bool choosing;
        private string[] options = new string[0];

        public bool IsPlaying => dialogue != null;
        public DialogueData Current => dialogue;
        public int LineIndex => lineIndex;
        /// <summary>The current line is still being typed out (cards are never typed).</summary>
        public bool IsTyping => IsPlaying && !showingCard && VisibleCharacters < fullText.Length;
        public int VisibleCharacters => Mathf.Min(fullText.Length, Mathf.FloorToInt(typedChars));
        public string ShownText => showingCard ? ShownCard : lineText != null ? lineText.text : "";
        public string ShownSpeaker => showingCard ? "" : speakerText != null ? speakerText.text : "";
        /// <summary>A card (or title card) is on screen.</summary>
        public bool ShowingCard => IsPlaying && showingCard;
        /// <summary>The card's text: "NAME\ntagline" on a title card.</summary>
        public string ShownCard => !showingCard ? "" :
            (cardTitle != null && cardTitle.gameObject.activeSelf && cardTitle.text.Length > 0 ? cardTitle.text + "\n" : "") +
            (cardText != null ? cardText.text : "");
        /// <summary>The current line is system text.</summary>
        public bool ShowingSystem => IsPlaying && !showingCard && CurrentSpeaker == SystemSpeaker;
        public DialogueData DebugDialogue => debugDialogue;
        /// <summary>The line on screen (null when nothing plays).</summary>
        public DialogueLine CurrentLine => dialogue != null && lineIndex < dialogue.Lines.Count ? dialogue.Lines[lineIndex] : null;
        /// <summary>A `choice` line is waiting for a pick.</summary>
        public bool Choosing => IsPlaying && choosing;
        /// <summary>The options on screen (empty unless Choosing).</summary>
        public System.Collections.Generic.IReadOnlyList<string> Options => choosing ? options : new string[0];
        /// <summary>The last pick (0-based; -1 before any) and the conversation it was made in.</summary>
        public int LastChoice { get; private set; } = -1;
        public DialogueData LastChoiceDialogue { get; private set; }

        /// <summary>Raised each time a line (or card) comes on screen, after it's shown (the smoke test records them).</summary>
        public static event System.Action<DialogueRunner> LineShown;

        private string CurrentSpeaker =>
            dialogue != null && lineIndex < dialogue.Lines.Count ? dialogue.Lines[lineIndex]?.speaker ?? "" : "";

        public static bool IsCardSpeaker(string speaker) => speaker == CardSpeaker || speaker == TitleSpeaker;

        /// <summary>True for the special speakers (card, title, system, choice), which are never shown as a name.</summary>
        public static bool IsSpecialSpeaker(string speaker) =>
            IsCardSpeaker(speaker) || speaker == SystemSpeaker || speaker == ChoiceSpeaker;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
            if (cardRoot != null)
                cardRoot.SetActive(false);
            if (choiceRoot != null)
                choiceRoot.SetActive(false);
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                int index = i;
                if (choiceButtons[i] != null)
                    choiceButtons[i].onClick.AddListener(() => Choose(index));
            }
        }

        /// <summary>Picks an option of the `choice` line on screen and goes on. False if none is showing.</summary>
        public bool Choose(int index)
        {
            if (!Choosing || index < 0 || index >= options.Length)
                return false;
            LastChoice = index;
            LastChoiceDialogue = dialogue;
            choosing = false;
            if (choiceRoot != null)
                choiceRoot.SetActive(false);
            if (lineIndex + 1 < endLine)
                ShowLine(lineIndex + 1);
            else
                End();
            return true;
        }

        private int SelectedOption()
        {
            var system = UnityEngine.EventSystems.EventSystem.current;
            GameObject selected = system != null ? system.currentSelectedGameObject : null;
            for (int i = 0; i < choiceButtons.Count && i < options.Length; i++)
                if (choiceButtons[i] != null && choiceButtons[i].gameObject == selected)
                    return i;
            return 0;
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

        /// <summary>Closes the conversation now (e.g. a skipped scene). DialogueEnded is still raised.</summary>
        public void Stop()
        {
            if (IsPlaying)
                End();
        }

        /// <summary>The advance press: finishes the line being typed, else goes to the next line (or ends).</summary>
        public void Advance()
        {
            if (!IsPlaying)
                return;
            if (choosing)
            {
                Choose(SelectedOption());
                return;
            }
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
            lineShownAt = Time.unscaledTime;
            DialogueLine line = dialogue.Lines[index];
            string speaker = line?.speaker ?? "";
            fullText = line?.text ?? "";
            typedChars = 0f;
            choosing = speaker == ChoiceSpeaker;
            options = choosing ? SplitOptions(fullText) : new string[0];
            if (choosing)
                fullText = choiceButtons.Count > 0 && choiceRoot != null ? "" : string.Join("    ", options);
            ShowChoices();

            showingCard = IsCardSpeaker(speaker) && cardRoot != null;
            if (cardRoot != null)
                cardRoot.SetActive(showingCard);
            if (box != null)
                box.SetActive(!showingCard);
            if (showingCard)
            {
                ShowCard(speaker, fullText);
                typedChars = fullText.Length;
                Refresh();
                LineShown?.Invoke(this);
                return;
            }

            if (speakerText != null)
                speakerText.text = IsSpecialSpeaker(speaker) ? "" : speaker;
            ApplyStyle(speaker);
            if (lineText != null)
                lineText.color = speaker == SystemSpeaker ? systemColor : lineColor;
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
            LineShown?.Invoke(this);
        }

        private bool stylesSaved;
        private Color baseBox, baseStripe, baseName;

        public SpeakerStyleData SpeakerStyles => speakerStyles;

        /// <summary>The box's colour for the line on screen (smoke).</summary>
        public Color BoxColor => boxImage != null ? boxImage.color : Color.clear;
        public Color StripeColor => stripeImage != null ? stripeImage.color : Color.clear;

        private void ApplyStyle(string speaker)
        {
            if (!stylesSaved)
            {
                stylesSaved = true;
                baseBox = boxImage != null ? boxImage.color : Color.clear;
                baseStripe = stripeImage != null ? stripeImage.color : Color.clear;
                baseName = speakerText != null ? speakerText.color : Color.white;
            }
            SpeakerStyleData.Style style = speakerStyles != null ? speakerStyles.For(speaker) : null;
            if (boxImage != null) boxImage.color = style != null ? style.box : baseBox;
            if (stripeImage != null) stripeImage.color = style != null ? style.stripe : baseStripe;
            if (speakerText != null) speakerText.color = style != null ? style.name : baseName;
        }

        private static string[] SplitOptions(string text)
        {
            string[] parts = text.Split('|');
            for (int i = 0; i < parts.Length; i++)
                parts[i] = parts[i].Trim();
            return parts;
        }

        private void ShowChoices()
        {
            if (choiceRoot == null)
                return;
            choiceRoot.SetActive(choosing);
            if (!choosing)
                return;
            for (int i = 0; i < choiceButtons.Count; i++)
            {
                Button b = choiceButtons[i];
                if (b == null)
                    continue;
                bool used = i < options.Length;
                b.gameObject.SetActive(used);
                Text label = b.GetComponentInChildren<Text>();
                if (used && label != null)
                    label.text = $"> {options[i]}";
            }
            var system = UnityEngine.EventSystems.EventSystem.current;
            if (system != null && choiceButtons.Count > 0 && choiceButtons[0] != null)
                system.SetSelectedGameObject(choiceButtons[0].gameObject);
        }

        private void ShowCard(string speaker, string text)
        {
            string name = "", body = text;
            if (speaker == TitleSpeaker)
            {
                int bar = text.IndexOf('|');
                name = bar >= 0 ? text.Substring(0, bar).Trim() : text.Trim();
                body = bar >= 0 ? text.Substring(bar + 1).Trim() : "";
            }
            if (cardTitle != null)
            {
                cardTitle.text = name;
                cardTitle.gameObject.SetActive(name.Length > 0);
            }
            if (cardText != null)
                cardText.text = body;
            if (cardGroup != null)
                cardGroup.alpha = cardFadeSeconds > 0f ? 0f : 1f;
        }

        private void End()
        {
            DialogueData ended = dialogue;
            dialogue = null;
            fullText = "";
            showingCard = false;
            choosing = false;
            if (choiceRoot != null)
                choiceRoot.SetActive(false);
            if (cardRoot != null)
                cardRoot.SetActive(false);
            if (box != null)
                box.SetActive(true);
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

            if (showingCard)
            {
                float shown = Time.unscaledTime - lineShownAt;
                if (cardGroup != null)
                    cardGroup.alpha = cardFadeSeconds > 0f ? Mathf.Clamp01(shown / cardFadeSeconds) : 1f;
                if (shown >= cardSeconds)
                {
                    Advance();
                    return;
                }
            }
            else if (IsTyping)
            {
                typedChars += charactersPerSecond * Time.unscaledDeltaTime;
                Refresh();
            }
            // On a choice the buttons take the input (click, or move and submit); the advance press doesn't skip it.
            if (!choosing && Time.unscaledTime >= openedAt + inputGrace && Time.unscaledTime >= lineShownAt + inputGrace && AdvancePressed())
                Advance();
        }

        private void Refresh()
        {
            if (lineText != null && !showingCard)
                lineText.text = fullText.Substring(0, VisibleCharacters);
            if (continueHint != null)
                continueHint.SetActive(!IsTyping && !showingCard && !choosing);
        }

        private static bool AdvancePressed() => Game.Controls.MenuInput.AdvancePressed;
    }
}
