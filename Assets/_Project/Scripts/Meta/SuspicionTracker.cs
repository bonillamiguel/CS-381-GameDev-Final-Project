using System.Collections;
using Game.Core;
using Game.Story;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// One per level scene (#36). Turns the run's suspicion (RunStats.Suspicion, raised by RunManager on
    /// FragmentCollected) into tiers (SuspicionData) and has ASSIST say each tier's line once per run when it's reached.
    /// Other systems read the tier with SuspicionTracker.Tier(data) (elites in WaveSpawner, ASSIST's extra patterns).
    /// </summary>
    public class SuspicionTracker : MonoBehaviour
    {
        [SerializeField] private SuspicionData data;
        [SerializeField] private DialogueRunner runner;

        /// <summary>The run's current tier (0 = none).</summary>
        public static int Tier(SuspicionData data) => data != null ? data.TierOf(RunStats.Current.Suspicion) : 0;

        /// <summary>The tier right now, kept by the level's tracker (the ASSIST boss reads it: one extra pattern per tier).</summary>
        public static int CurrentTier { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => CurrentTier = 0;

        private void Awake() => CurrentTier = Tier(data);

        private void OnEnable() => GameEvents.SuspicionChanged += HandleSuspicionChanged;
        private void OnDisable() => GameEvents.SuspicionChanged -= HandleSuspicionChanged;

        private void HandleSuspicionChanged(int suspicion)
        {
            if (data == null)
                return;
            int tier = data.TierOf(suspicion);
            CurrentTier = tier;
            if (tier <= RunStats.Current.SuspicionTierAnnounced)
                return;
            RunStats.Current.SuspicionTierAnnounced = tier;
            DialogueData line = data.LineFor(tier);
            if (line != null && runner != null)
                StartCoroutine(Say(line));
        }

        private IEnumerator Say(DialogueData line)
        {
            // After whatever screen raised it (the fragment screen) has closed.
            yield return null;
            float giveUp = Time.realtimeSinceStartup + 30f;
            while (runner.IsPlaying && Time.realtimeSinceStartup < giveUp)
                yield return null;
            runner.Play(line);
        }
    }
}
