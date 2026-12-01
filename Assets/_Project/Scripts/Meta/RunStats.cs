using System.Collections.Generic;
using Game.Core;

namespace Game.Meta
{
    /// <summary>
    /// Numbers for the current run, kept by the RunManager and read by the end screens.
    /// RunStats.Current survives scene loads (so a run can span levels); StartNew() resets it.
    /// </summary>
    public class RunStats
    {
        public static RunStats Current { get; private set; } = new RunStats();

        public static RunStats StartNew()
        {
            Current = new RunStats();
            return Current;
        }

        public int LevelReached { get; set; } = 1;
        public string LevelName { get; set; } = "";
        public float Seconds { get; set; }
        public int EnemiesKilled { get; set; }
        public int RoomsCleared { get; set; }
        public int BossesDefeated { get; set; }
        public float DamageTaken { get; set; }
        public int Suspicion { get; set; }
        public bool Ended => Result.HasValue;
        public RunResult? Result { get; set; }

        /// <summary>
        /// The player's HP when they left the last level, as a fraction of max HP (null = start at full HP).
        /// Set by the RunManager before it loads the next level, applied when the next player spawns.
        /// </summary>
        public float? CarriedHealthFraction { get; set; }

        private readonly List<WeaponData> weapons = new List<WeaponData>();
        /// <summary>Weapons the player carried when leaving the last level (pickups carry over to the next level).</summary>
        public IReadOnlyList<WeaponData> Weapons => weapons;

        public void SetWeapons(IEnumerable<WeaponData> carried)
        {
            weapons.Clear();
            if (carried != null)
                foreach (WeaponData w in carried)
                    if (w != null && !weapons.Contains(w))
                        weapons.Add(w);
        }

        private readonly List<UpgradeData> upgrades = new List<UpgradeData>();
        /// <summary>Every upgrade picked this run, in order (re-applied when a new player spawns).</summary>
        public IReadOnlyList<UpgradeData> Upgrades => upgrades;

        /// <summary>How many copies of this upgrade the run holds.</summary>
        public int CountOf(UpgradeData upgrade)
        {
            int count = 0;
            foreach (UpgradeData u in upgrades)
                if (u == upgrade)
                    count++;
            return count;
        }

        public void AddUpgrade(UpgradeData upgrade)
        {
            if (upgrade != null)
                upgrades.Add(upgrade);
        }

        /// <summary>"3:07"</summary>
        public string TimeText
        {
            get
            {
                int total = (int)Seconds;
                return $"{total / 60}:{total % 60:00}";
            }
        }
    }
}
