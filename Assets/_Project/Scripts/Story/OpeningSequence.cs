using System.Collections;
using Game.Core;
using Game.LeetGrind;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Story
{
    public enum OpeningOutcome
    {
        None,
        Passed,     // a Submit was accepted
        Failed,     // closed after at least one failed Submit, or the Nth failed Submit
        GaveUp,     // closed with no Submit
        CouldntRun  // JDK missing, or a Run/Submit came back CouldNotRun
    }

    /// <summary>
    /// The Opening scene (#46, script v2): night at home. The 11:48 PM card and his intro lines -> the Java editor opens
    /// with Three Sum -> a branch conversation depending on how it went (passed / failed / gave up / couldn't run) ->
    /// "ASSIST, mute." -> the first morning at work (the Workplace scene). Sets the save's openingSeen flag. Every line is
    /// a DialogueData (docs/story.md).
    /// </summary>
    public class OpeningSequence : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private JavaEditorScreen editor;
        [SerializeField] private CodingProblem problem;
        [SerializeField] private ProgressionData progression;
        [Tooltip("Full-screen overlay tinted for the night (S19: light; the room's own lights make the night now).")]
        [SerializeField] private Image tint;
        [SerializeField] private Color nightTint = new Color(0.02f, 0.03f, 0.12f, 0.15f);

        [Header("Lines (docs/story.md)")]
        [SerializeField] private DialogueData intro;
        [SerializeField] private DialogueData passed;
        [SerializeField] private DialogueData failed;
        [SerializeField] private DialogueData gaveUp;
        [SerializeField] private DialogueData couldntRun;
        [Tooltip("\"ASSIST, mute.\" and ASSIST's answer, after the branch.")]
        [SerializeField] private DialogueData mute;

        [Header("Timing")]
        [Tooltip("The editor closes itself after this many failed Submits.")]
        [SerializeField, Min(1)] private int maxFailedSubmits = 3;
        [Tooltip("Real seconds the result stays on screen before the editor closes itself (accepted, or too many fails).")]
        [SerializeField, Min(0f)] private float autoCloseDelay = 2f;
        [SerializeField, Min(0f)] private float beatSeconds = 0.6f;

        private int submits, failedSubmits;
        private bool accepted, runnerError, jdkMissing;
        private JudgeResult lastSeen;
        private Coroutine flow;

        public OpeningOutcome Outcome { get; private set; }
        /// <summary>The flow is past the editor and the branch line ("ASSIST, mute.", then work).</summary>
        public bool PastBranch { get; private set; }
        public bool Finished { get; private set; }

        private void Start()
        {
            if (tint != null)
                tint.color = nightTint;
            flow = StartCoroutine(Flow());
        }

        private void OnEnable()
        {
            if (editor != null)
                editor.Submitted += ReportResult;
        }

        private void OnDisable()
        {
            if (editor != null)
                editor.Submitted -= ReportResult;
        }

        /// <summary>Counts a judge result (Submits come from the editor's Submitted event; Runs are watched each frame).</summary>
        public void ReportResult(JudgeResult result)
        {
            if (result == null)
                return;
            lastSeen = result;
            if (result.Verdict == JudgeVerdict.CouldNotRun)
            {
                runnerError = true;
                return;
            }
            if (!result.IncludedHidden)
                return; // a Run, not a Submit
            submits++;
            if (result.Verdict == JudgeVerdict.Passed)
                accepted = true;
            else
                failedSubmits++;
        }

        /// <summary>Which branch these facts lead to (accepted wins, then a runner problem, then fails, else gave up).</summary>
        public static OpeningOutcome Classify(bool accepted, bool runnerError, int failedSubmits) =>
            accepted ? OpeningOutcome.Passed :
            runnerError ? OpeningOutcome.CouldntRun :
            failedSubmits > 0 ? OpeningOutcome.Failed :
            OpeningOutcome.GaveUp;

        private IEnumerator Flow()
        {
            yield return new WaitForSecondsRealtime(beatSeconds);
            yield return Say(intro);

            jdkMissing = !new JavaRunner().JdkFound;
            if (editor != null && problem != null && editor.Open(problem))
            {
                float closeAt = -1f;
                while (editor.IsOpen)
                {
                    if (editor.LastResult != null && editor.LastResult != lastSeen && !editor.LastResult.IncludedHidden)
                        ReportResult(editor.LastResult); // a Run (Submits arrive through the event)
                    bool done = accepted || failedSubmits >= maxFailedSubmits;
                    if (done && closeAt < 0f)
                        closeAt = Time.unscaledTime + autoCloseDelay;
                    if (closeAt >= 0f && Time.unscaledTime >= closeAt)
                        editor.Close();
                    yield return null;
                }
            }
            else
            {
                runnerError = true; // no editor or problem in the scene: treat it like a broken compiler
            }

            Outcome = Classify(accepted, runnerError || jdkMissing, failedSubmits);
            Debug.Log($"[Opening] outcome {Outcome} ({submits} submits, {failedSubmits} failed, runner error {runnerError}, JDK missing {jdkMissing}).", this);
            yield return Say(Branch(Outcome));

            PastBranch = true;
            yield return new WaitForSecondsRealtime(beatSeconds);
            yield return Say(mute);
            Finish();
        }

        private DialogueData Branch(OpeningOutcome outcome)
        {
            switch (outcome)
            {
                case OpeningOutcome.Passed: return passed;
                case OpeningOutcome.Failed: return failed;
                case OpeningOutcome.CouldntRun: return couldntRun;
                default: return gaveUp;
            }
        }

        private IEnumerator Say(DialogueData dialogue)
        {
            if (runner == null || dialogue == null || !runner.Play(dialogue))
                yield break;
            while (runner.IsPlaying)
                yield return null;
        }

        /// <summary>Skips straight to work from the Editor debug menu.</summary>
        public void Skip()
        {
            if (Finished)
                return;
            if (flow != null)
                StopCoroutine(flow);
            if (editor != null && editor.IsOpen)
                editor.Close();
            Finish();
        }

        private void Finish()
        {
            if (Finished)
                return;
            Finished = true;
            SaveSystem.Data.openingSeen = true;
            SaveSystem.Save();
            SceneFlow.Load(progression != null ? progression.WorkplaceScene : "Workplace");
        }
    }
}
