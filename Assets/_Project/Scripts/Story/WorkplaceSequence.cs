using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// The Workplace scene (script v2): Archive Division, floor 31. Two kinds of visit:
    ///   First morning (new game, once): the 8:02 AM card and ASSIST's task, he opens a file anyway (the Cyberjunk 2177
    ///     title flickers on his monitor), his lines, the archive copied to his implant. Then home: the first evening.
    ///   Work day (after every run): "The next day." card, sometimes one small detail, then ASSIST's line from the tier
    ///     the save qualifies for (rotating) or, after a death in the Core, ASSIST's special line; after note 9, once, the
    ///     empty-chair card. Then home ("Evening."). A work day seen before can be skipped (Esc / B).
    /// Every line is a DialogueData (docs/story.md); tiers and chances are tunable here.
    /// </summary>
    public class WorkplaceSequence : MonoBehaviour
    {
        public enum Visit { FirstMorning, WorkDay }

        /// <summary>
        /// A tier of ASSIST's work-day lines. The save qualifies once it has Min Runs runs or a run has reached Min Level
        /// (0 = that condition is off; both 0 = always). The last tier that qualifies is used.
        /// </summary>
        [System.Serializable]
        public class WorkTier
        {
            public string name = "polite";
            [Min(0)] public int minRuns;
            [Min(0)] public int minLevel;
            public List<DialogueData> lines = new List<DialogueData>();

            public bool Qualifies(int runs, int furthestLevel) =>
                (minRuns == 0 && minLevel == 0) || (minRuns > 0 && runs >= minRuns) || (minLevel > 0 && furthestLevel >= minLevel);
        }

        [SerializeField] private DialogueRunner runner;
        [SerializeField] private ProgressionData progression;
        [Tooltip("The archived game's title on his monitor (first morning): it flickers on when he opens a file.")]
        [SerializeField] private CanvasGroup monitorTitle;
        [Tooltip("\"[Esc] skip\" (shown on a work day seen before).")]
        [SerializeField] private GameObject skipHint;
        [Tooltip("The chair at the desk two down from his: gone once the empty-chair card has played.")]
        [SerializeField] private GameObject emptyChair;

        [Header("First morning (docs/story.md)")]
        [SerializeField] private DialogueData firstMorning;
        [SerializeField] private DialogueData firstArchive;

        [Header("Work day (docs/story.md)")]
        [SerializeField] private DialogueData nextDayCard;
        [Tooltip("Small details; one can play before ASSIST's line.")]
        [SerializeField] private List<DialogueData> details = new List<DialogueData>();
        [Tooltip("A detail that joins the others once a run has reached Detail Level (the dragon scratched into his desk).")]
        [SerializeField] private DialogueData laterDetail;
        [SerializeField, Min(1)] private int laterDetailLevel = 2;
        [SerializeField, Range(0f, 1f)] private float detailChance = 0.6f;
        [Tooltip("ASSIST's lines, politest first.")]
        [SerializeField] private List<WorkTier> tiers = new List<WorkTier>();
        [Tooltip("Plays instead of the tier line after a death in the Core.")]
        [SerializeField] private DialogueData coreDeathLine;
        [Tooltip("Once, after Employee 4472's note with this index (0-based) is found: the empty chair.")]
        [SerializeField] private DialogueData emptyChairCard;
        [SerializeField, Min(0)] private int emptyChairNoteIndex = 8;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float beatSeconds = 0.6f;
        [SerializeField, Min(0f)] private float flickerSeconds = 2.2f;
        [SerializeField, Min(0f)] private float silenceSeconds = 1.4f;

        private Coroutine flow;

        public Visit Current { get; private set; }
        public bool Finished { get; private set; }
        public bool Skippable { get; private set; }
        /// <summary>The tier the work day's line came from ("" if none, e.g. the Core line played).</summary>
        public string PlayedTier { get; private set; } = "";
        public DialogueData PlayedLine { get; private set; }
        public DialogueData PlayedDetail { get; private set; }
        public bool PlayedEmptyChair { get; private set; }
        public bool MonitorTitleShown => monitorTitle != null && monitorTitle.alpha > 0.5f;
        public bool EmptyChairShown => emptyChair != null && emptyChair.activeSelf;
        public IReadOnlyList<WorkTier> Tiers => tiers;

        /// <summary>The tier the save qualifies for now (null if there are no tiers).</summary>
        public WorkTier TierFor(int runs, int furthestLevel)
        {
            WorkTier chosen = null;
            foreach (WorkTier t in tiers)
                if (t != null && t.lines.Count > 0 && t.Qualifies(runs, furthestLevel))
                    chosen = t;
            return chosen;
        }

        private void Start()
        {
            GamePause.ResetAll();
            SaveData save = SaveSystem.Data;
            Current = save.archiveFound ? Visit.WorkDay : Visit.FirstMorning;
            Skippable = Current == Visit.WorkDay && save.workDays > 0;
            if (skipHint != null)
                skipHint.SetActive(Skippable);
            if (monitorTitle != null)
                monitorTitle.alpha = 0f;
            if (emptyChair != null)
                emptyChair.SetActive(!save.emptyChairCardSeen);
            flow = StartCoroutine(Current == Visit.FirstMorning ? FirstMorning() : WorkDay());
        }

        private void Update()
        {
            if (Skippable && !Finished && Game.Controls.MenuInput.BackPressed)
                Skip();
        }

        // ---------- First morning ----------

        private IEnumerator FirstMorning()
        {
            yield return new WaitForSecondsRealtime(beatSeconds);
            yield return Say(firstMorning);
            // He opens one anyway: the archived game's title flickers on his monitor.
            yield return Flicker();
            yield return Say(firstArchive);
            yield return new WaitForSecondsRealtime(silenceSeconds); // ASSIST says nothing
            SaveSystem.Data.archiveFound = true;
            SaveSystem.Save();
            GoHome();
        }

        private IEnumerator Flicker()
        {
            if (monitorTitle == null)
                yield break;
            float end = Time.unscaledTime + flickerSeconds;
            while (Time.unscaledTime < end)
            {
                float left = end - Time.unscaledTime;
                // Stutters on, then holds.
                monitorTitle.alpha = left < flickerSeconds * 0.45f || Random.value > 0.45f ? 1f : 0.15f;
                yield return new WaitForSecondsRealtime(0.06f);
            }
            monitorTitle.alpha = 1f;
        }

        // ---------- Work day ----------

        private IEnumerator WorkDay()
        {
            SaveData save = SaveSystem.Data;
            yield return new WaitForSecondsRealtime(beatSeconds);
            yield return Say(nextDayCard);
            if (save.diedInCore && coreDeathLine != null)
            {
                save.diedInCore = false;
                PlayedLine = coreDeathLine;
                yield return Say(coreDeathLine);
            }
            else
            {
                PlayedDetail = PickDetail(save);
                if (PlayedDetail != null)
                    yield return Say(PlayedDetail);
                WorkTier tier = TierFor(save.runCount, save.furthestLevel);
                if (tier != null)
                {
                    PlayedTier = tier.name;
                    PlayedLine = tier.lines[save.workDays % tier.lines.Count];
                    yield return Say(PlayedLine);
                }
            }
            if (EmptyChairDue(save))
            {
                save.emptyChairCardSeen = true;
                PlayedEmptyChair = true;
                if (emptyChair != null)
                    emptyChair.SetActive(false);
                yield return Say(emptyChairCard);
            }
            EndWorkDay();
        }

        private bool EmptyChairDue(SaveData save) => emptyChairCard != null && !save.emptyChairCardSeen && save.HasNote(emptyChairNoteIndex);

        /// <summary>Sometimes (Detail Chance) one of the small details, never the one from the last work day.</summary>
        private DialogueData PickDetail(SaveData save)
        {
            var pool = new List<DialogueData>(details);
            if (laterDetail != null && save.furthestLevel >= laterDetailLevel)
                pool.Add(laterDetail);
            pool.RemoveAll(d => d == null);
            if (pool.Count == 0 || Random.value > detailChance)
                return null;
            int index = Random.Range(0, pool.Count);
            if (pool.Count > 1 && index == save.lastWorkDetail)
                index = (index + 1) % pool.Count;
            save.lastWorkDetail = index;
            return pool[index];
        }

        private void EndWorkDay()
        {
            SaveSystem.Data.workDays++;
            SaveSystem.Save();
            GoHome();
        }

        /// <summary>Skips the rest of a work day seen before: its effects still apply (flags, the day count), then home.</summary>
        public void Skip()
        {
            if (Finished || !Skippable)
                return;
            if (flow != null)
                StopCoroutine(flow);
            if (runner != null)
                runner.Stop();
            SaveData save = SaveSystem.Data;
            save.diedInCore = false;
            if (EmptyChairDue(save))
                save.emptyChairCardSeen = true;
            EndWorkDay();
        }

        private void GoHome()
        {
            if (Finished)
                return;
            Finished = true;
            DayCycle.GoHome(progression);
        }

        private IEnumerator Say(DialogueData dialogue)
        {
            if (runner == null || dialogue == null || !runner.Play(dialogue))
                yield break;
            while (runner.IsPlaying)
                yield return null;
        }
    }
}
