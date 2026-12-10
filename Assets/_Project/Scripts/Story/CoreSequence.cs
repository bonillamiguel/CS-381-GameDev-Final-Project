using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using Game.Meta;
using UnityEngine;


namespace Game.Story
{
    /// <summary>
    /// The Core (Level 3, docs/story.md), on the StoryTriggers' GameObject:
    ///   the hijack: while the Core's opening beat plays its hijack lines (before its card), the screen tears (Tear) and
    ///     the music is cut; both come back with the card;
    ///   ASSIST's phase 2: swapped for the version where a copied fragment won't run, when he took any this run (IBeatSwap);
    ///   after ASSIST: the hum stops on the "connection lost" system line, and on his last line the debug port opens and
    ///     his old frog game uploads into the archive (Upload panel).
    /// </summary>
    public class CoreSequence : MonoBehaviour, IBeatSwap
    {
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private AudioManager audioManager;

        [Header("The hijack")]
        [Tooltip("The Core's opening beat: its lines before the first card are the hijack.")]
        [SerializeField] private DialogueData hijack;
        [Tooltip("Full-screen tear (CanvasGroup), shown during the hijack.")]
        [SerializeField] private CanvasGroup tear;
        [Tooltip("The torn bars across the screen; they jump around while the tear shows.")]
        [SerializeField] private List<RectTransform> tearBars = new List<RectTransform>();
        [SerializeField, Min(0f)] private float tearJitter = 140f;
        [SerializeField, Min(1f)] private float tearJumpsPerSecond = 14f;
        [SerializeField, Range(0f, 1f)] private float tearAlpha = 0.92f;

        [Header("ASSIST's phase 2")]
        [SerializeField] private DialogueData phase2;
        [Tooltip("Phase 2 when he took any fragment this run: ASSIST copies one and it won't run.")]
        [SerializeField] private DialogueData phase2WithFragment;

        [Header("After ASSIST")]
        [SerializeField] private DialogueData outro;
        [Tooltip("The debug-port panel: his old frog game uploads into the archive.")]
        [SerializeField] private GameObject upload;
        [Tooltip("The progress bar's fill: its right edge (anchor) moves from 0 to 1.")]
        [SerializeField] private RectTransform uploadFill;
        [SerializeField] private GameObject uploadDone;
        [SerializeField, Min(0.1f)] private float uploadSeconds = 2.2f;

        private AudioClip cutMusic;
        private float nextJump;
        private float uploadStarted = -1f;

        public bool Tearing { get; private set; }
        /// <summary>The tear showed during this floor's hijack (smoke test).</summary>
        public bool TearShown { get; private set; }
        public bool MusicCut { get; private set; }
        public bool HumStopped { get; private set; }
        public bool UploadShown => upload != null && upload.activeSelf;
        public bool UploadDone => uploadDone != null && uploadDone.activeSelf;

        private void Awake()
        {
            if (tear != null)
                tear.gameObject.SetActive(false);
            if (upload != null)
                upload.SetActive(false);
        }

        private void OnEnable()
        {
            DialogueRunner.LineShown += HandleLineShown;
            GameEvents.DialogueEnded += HandleDialogueEnded;
        }

        private void OnDisable()
        {
            DialogueRunner.LineShown -= HandleLineShown;
            GameEvents.DialogueEnded -= HandleDialogueEnded;
        }

        public DialogueData Swap(DialogueData beat) =>
            beat != null && beat == phase2 && phase2WithFragment != null && RunStats.Current.FragmentsCollected > 0 ? phase2WithFragment : beat;

        private void HandleLineShown(DialogueRunner shown)
        {
            if (shown != runner || shown.Current == null)
                return;
            if (shown.Current == hijack)
                SetTear(!shown.ShowingCard && !PastFirstCard(shown));
            else if (shown.Current == outro && shown.CurrentLine != null)
            {
                if (shown.ShowingSystem && !HumStopped)
                {
                    HumStopped = true;
                    if (audioManager != null)
                        audioManager.StopMusic(); // silence: the hum stops
                }
                if (shown.LineIndex == outro.Lines.Count - 1 && upload != null && uploadStarted < 0f)
                {
                    upload.SetActive(true);
                    uploadStarted = Time.unscaledTime;
                }
            }
        }

        /// <summary>The hijack is over once its card has shown (the lines after it are the Core's own).</summary>
        private bool PastFirstCard(DialogueRunner shown)
        {
            for (int i = 0; i < shown.LineIndex && i < hijack.Lines.Count; i++)
                if (DialogueRunner.IsCardSpeaker(hijack.Lines[i].speaker))
                    return true;
            return false;
        }

        private void HandleDialogueEnded(DialogueData ended)
        {
            if (ended != null && ended == hijack)
                SetTear(false);
        }

        private void SetTear(bool on)
        {
            if (on == Tearing)
                return;
            Tearing = on;
            TearShown |= on;
            if (tear != null)
            {
                tear.gameObject.SetActive(on);
                tear.alpha = tearAlpha;
            }
            if (audioManager == null)
                return;
            if (on)
            {
                cutMusic = audioManager.CurrentMusic;
                audioManager.StopMusic(); // the music cuts out
                MusicCut = true;
            }
            else if (cutMusic != null)
            {
                audioManager.PlayMusic(cutMusic);
                cutMusic = null;
            }
        }

        private void Update()
        {
            if (Tearing && Time.unscaledTime >= nextJump)
            {
                nextJump = Time.unscaledTime + 1f / tearJumpsPerSecond;
                foreach (RectTransform bar in tearBars)
                    if (bar != null)
                        bar.anchoredPosition = new Vector2(Random.Range(-tearJitter, tearJitter), bar.anchoredPosition.y);
                if (tear != null)
                    tear.alpha = tearAlpha * Random.Range(0.8f, 1f);
            }
            if (uploadStarted >= 0f)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - uploadStarted) / uploadSeconds);
                if (uploadFill != null)
                    uploadFill.anchorMax = new Vector2(t, uploadFill.anchorMax.y);
                if (uploadDone != null && uploadDone.activeSelf != (t >= 1f))
                    uploadDone.SetActive(t >= 1f);
            }
        }
    }
}
