using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Upgrades
{
    /// <summary>How likely each rarity is to be offered. Only the ratios matter.</summary>
    [Serializable]
    public struct RarityWeights
    {
        public float common;
        public float rare;
        public float epic;

        public RarityWeights(float common, float rare, float epic)
        {
            this.common = common;
            this.rare = rare;
            this.epic = epic;
        }

        public static RarityWeights Default => new RarityWeights(60f, 30f, 10f);

        public float For(UpgradeRarity rarity)
        {
            switch (rarity)
            {
                case UpgradeRarity.Common: return common;
                case UpgradeRarity.Rare: return rare;
                default: return epic;
            }
        }
    }

    /// <summary>
    /// Picks upgrades at random, weighted by rarity, never the same upgrade twice in one roll.
    /// Pure logic (no scene, no MonoBehaviour), so it is easy to test.
    /// </summary>
    public static class UpgradeRoller
    {
        /// <summary>
        /// Up to count different upgrades from the pool. Fewer if the pool is smaller.
        /// weightOf lets the caller change an upgrade's weight (return 0 to leave it out);
        /// null = the rarity weight only.
        /// </summary>
        public static List<UpgradeData> Roll(IReadOnlyList<UpgradeData> pool, int count, RarityWeights weights,
                                             Random rng, Func<UpgradeData, float> weightOf = null)
        {
            var candidates = new List<UpgradeData>();
            var candidateWeights = new List<float>();
            var seen = new HashSet<UpgradeData>();
            foreach (UpgradeData upgrade in pool)
            {
                if (upgrade == null || !seen.Add(upgrade))
                    continue;
                float w = weightOf != null ? weightOf(upgrade) : weights.For(upgrade.Rarity);
                if (w <= 0f)
                    continue;
                candidates.Add(upgrade);
                candidateWeights.Add(w);
            }

            var result = new List<UpgradeData>(count);
            while (result.Count < count && candidates.Count > 0)
            {
                float total = 0f;
                foreach (float w in candidateWeights)
                    total += w;
                double roll = rng.NextDouble() * total;
                int index = candidates.Count - 1;
                for (int i = 0; i < candidates.Count; i++)
                {
                    roll -= candidateWeights[i];
                    if (roll < 0)
                    {
                        index = i;
                        break;
                    }
                }
                result.Add(candidates[index]);
                candidates.RemoveAt(index);
                candidateWeights.RemoveAt(index);
            }
            return result;
        }
    }
}
