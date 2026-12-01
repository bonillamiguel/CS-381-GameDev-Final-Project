using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Suspicion tuning (#36), Data/Meta/Suspicion.asset. Suspicion is per run (RunStats.Suspicion, raised by fragments).
    /// Tier N is reached at Tier Thresholds[N-1] (default 1, 3, 5). Each tier: ASSIST says Tier Lines[N-1] once per run;
    /// from tier 2, elite enemies can replace normal ones in later rooms; the ASSIST boss gets one extra attack pattern
    /// per tier reached.
    /// </summary>
    [CreateAssetMenu(fileName = "Suspicion", menuName = "Unprompted/Suspicion")]
    public class SuspicionData : ScriptableObject
    {
        [SerializeField] private List<int> tierThresholds = new List<int> { 1, 3, 5 };
        [Tooltip("One per tier (docs/story.md suspicion-tier-N).")]
        [SerializeField] private List<DialogueData> tierLines = new List<DialogueData>();
        [Tooltip("Chance that a spawned enemy is an elite, by tier (index 0 = tier 0). Missing entries use the last one.")]
        [SerializeField] private List<float> eliteChanceByTier = new List<float> { 0f, 0f, 0.25f, 0.5f };
        [Tooltip("Elites only appear from this combat room of a level on (1 = the first combat room).")]
        [SerializeField, Min(1)] private int eliteFromRoom = 2;

        public int TierCount => tierThresholds.Count;
        public int EliteFromRoom => eliteFromRoom;

        /// <summary>0 = below the first threshold.</summary>
        public int TierOf(int suspicion)
        {
            int tier = 0;
            for (int i = 0; i < tierThresholds.Count; i++)
                if (suspicion >= tierThresholds[i])
                    tier = i + 1;
            return tier;
        }

        /// <summary>The suspicion that reaches a tier (1..TierCount).</summary>
        public int ThresholdOf(int tier) => tier >= 1 && tier <= tierThresholds.Count ? tierThresholds[tier - 1] : 0;

        public DialogueData LineFor(int tier) => tier >= 1 && tier <= tierLines.Count ? tierLines[tier - 1] : null;

        public float EliteChance(int tier)
        {
            if (eliteChanceByTier.Count == 0)
                return 0f;
            return Mathf.Clamp01(eliteChanceByTier[Mathf.Clamp(tier, 0, eliteChanceByTier.Count - 1)]);
        }
    }
}
