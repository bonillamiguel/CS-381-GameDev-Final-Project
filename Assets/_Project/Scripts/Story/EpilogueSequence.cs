using System.Collections;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Story
{
    /// <summary>
    /// The epilogue (script v2), after the credits. Some years later, a different employee (5119) sits at Daniel's old
    /// desk, the tiny six-legged dragon still scratched into its corner:
    ///   Card       `epilogue-card`;
    ///   Morning    ASSIST's good morning (`epilogue-morning`);
    ///   Files      their screen: the archive's files to tag, one nobody tagged: daniel_cho/frog_game;
    ///   FrogGame   they open it: the frog game's title screen (`epilogue-frog-game`: its title, then "made for fun. just
    ///              for fun.") and the text file next to it (`epilogue-note`); ASSIST asks about the labels
    ///              (`epilogue-labels`);
    ///   Hold       hold on the frog's title screen, cut to black, then the Title.
    /// Every text is a DialogueData (docs/story.md). Esc skips to the Title.
    /// </summary>
    public class EpilogueSequence : MonoBehaviour
    {
        public enum Phase { None, Card, Morning, Files, FrogGame, Hold, Done }

        [SerializeField] private ProgressionData progression;
        [SerializeField] private DialogueRunner runner;

        [Header("Lines (docs/story.md)")]
        [SerializeField] private DialogueData card;
        [SerializeField] private DialogueData morning;
        [SerializeField] private DialogueData labels;
        [Tooltip("Line 1: the frog game's title; line 2: what its title screen says.")]
        [SerializeField] private DialogueData frogGame;
        [Tooltip("The text file next to it (one line).")]
        [SerializeField] private DialogueData note;

        [Header("Screen")]
        [Tooltip("Their screen: the files to tag.")]
        [SerializeField] private GameObject files;
        [Tooltip("The row nobody tagged (blinks before it opens).")]
        [SerializeField] private Graphic untaggedRow;
        [SerializeField, Min(0f)] private float filesSeconds = 2.5f;
        [SerializeField] private GameObject frogTitle;
        [SerializeField] private Text frogName;
        [SerializeField] private Text frogTagline;
        [SerializeField] private GameObject noteWindow;
        [SerializeField] private Text noteText;
        [Tooltip("The frog on its title screen: hops while the title shows.")]
        [SerializeField] private RectTransform frog;
        [SerializeField, Min(0f)] private float readSeconds = 3.5f;
        [SerializeField, Min(0f)] private float holdSeconds = 3.5f;
        [SerializeField] private CanvasGroup blackout;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 1.2f;

        public Phase Current { get; private set; }
        public bool FrogTitleShown => frogTitle != null && frogTitle.activeSelf;
        public string FrogTitleText => (frogName != null ? frogName.text : "") + "\n" + (frogTagline != null ? frogTagline.text : "");
        public string NoteText => noteText != null && noteWindow != null && noteWindow.activeSelf ? noteText.text : "";
        public bool FilesShown => files != null && files.activeSelf;
        /// <summary>Smoke test: plays everything this many times faster.</summary>
        public float Speed { get; set; } = 1f;

        private float Wait(float seconds) => seconds / Mathf.Max(0.01f, Speed);

        private void Start()
        {
            GamePause.ResetAll();
            Set(files, false);
            Set(frogTitle, false);
            Set(noteWindow, false);
            if (blackout != null)
                blackout.alpha = 0f;
            if (frogName != null && frogGame != null && frogGame.Lines.Count > 0)
                frogName.text = frogGame.Lines[0].text;
            if (frogTagline != null && frogGame != null && frogGame.Lines.Count > 1)
                frogTagline.text = frogGame.Lines[1].text;
            if (noteText != null && note != null && note.Lines.Count > 0)
                noteText.text = note.Lines[0].text;
            StartCoroutine(Flow());
        }

        private static void Set(GameObject go, bool on)
        {
            if (go != null)
                go.SetActive(on);
        }

        private IEnumerator Say(DialogueData data)
        {
            if (runner == null || data == null || !runner.Play(data))
                yield break;
            while (runner.IsPlaying)
                yield return null;
        }

        private IEnumerator Flow()
        {
            Current = Phase.Card;
            yield return Say(card);
            Current = Phase.Morning;
            yield return Say(morning);

            Current = Phase.Files;
            Set(files, true);
            for (float t = 0f; t < Wait(filesSeconds); t += Time.unscaledDeltaTime)
            {
                if (untaggedRow != null)
                    untaggedRow.enabled = Mathf.Repeat(t * 3f, 1f) < 0.6f; // the one nobody tagged
                yield return null;
            }
            if (untaggedRow != null)
                untaggedRow.enabled = true;

            Current = Phase.FrogGame;
            Set(files, false);
            Set(frogTitle, true);
            Set(noteWindow, true);
            yield return Hop(Wait(readSeconds));
            yield return Say(labels);

            Current = Phase.Hold;
            Set(noteWindow, false); // hold on the frog's title screen
            yield return Hop(Wait(holdSeconds));
            for (float t = 0f; t < Wait(fadeSeconds); t += Time.unscaledDeltaTime)
            {
                if (blackout != null)
                    blackout.alpha = t / Wait(fadeSeconds);
                yield return null;
            }
            if (blackout != null)
                blackout.alpha = 1f;
            Current = Phase.Done;
            SceneFlow.Load(progression != null ? progression.TitleScene : "Title");
        }

        private IEnumerator Hop(float seconds)
        {
            Vector2 start = frog != null ? frog.anchoredPosition : Vector2.zero;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (frog != null)
                    frog.anchoredPosition = start + new Vector2(0f, Mathf.Max(0f, Mathf.Sin(t * 4f)) * 36f);
                yield return null;
            }
            if (frog != null)
                frog.anchoredPosition = start;
        }

        private void Update()
        {
            if (Current != Phase.Done && Game.Controls.MenuInput.BackPressed && (runner == null || !runner.IsPlaying))
            {
                StopAllCoroutines();
                Current = Phase.Done;
                SceneFlow.Load(progression != null ? progression.TitleScene : "Title");
            }
        }
    }
}
