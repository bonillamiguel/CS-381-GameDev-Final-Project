using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// S12: how strong a build is, for ASSIST (it copies your build and scales with it, fix 2) and the smoke test's
    /// balance sim (fix 6). Pure functions over PlayerStats, so a hypothetical build can be rated without a scene.
    ///   Offense: damage multiplier x the better of melee / ranged damage x attack speed x the average crit
    ///            multiplier, relative to the same stats with no modifiers (1 = no offense upgrades).
    ///   Count:   upgrades held (every copy counts).
    /// </summary>
    public static class BuildPower
    {
        public static float Offense(PlayerStats stats)
        {
            if (stats == null)
                return 1f;
            float now = RawOffense(stats.Get);
            float baseline = RawOffense(stats.GetBase);
            return baseline > 0f ? Mathf.Max(1f, now / baseline) : 1f;
        }

        private static float RawOffense(System.Func<StatType, float> get)
        {
            float crit = 1f + Mathf.Clamp01(get(StatType.CritChance)) * Mathf.Max(0f, get(StatType.CritMultiplier) - 1f);
            return get(StatType.Damage) * Mathf.Max(get(StatType.MeleeDamage), get(StatType.RangedDamage)) *
                   get(StatType.FireRate) * crit;
        }

        public static int Count(IEnumerable<UpgradeData> upgrades)
        {
            int n = 0;
            if (upgrades != null)
                foreach (UpgradeData u in upgrades)
                    if (u != null)
                        n++;
            return n;
        }
    }
}
