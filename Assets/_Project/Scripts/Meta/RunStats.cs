using System.Collections.Generic;
using Game.Core;

namespace Game.Meta
{
    /// <summary>
    /// Numbers for the current run, kept by the RunManager and read by the end screens.
    /// RunStats.Current survives scene loads (so a run can span levels); StartNew() resets it. It also resets when
    /// Play mode starts: the project skips the domain reload, so without that a run (upgrades, code drafts) would
    /// leak from one Play session into the next.
    /// </summary>
    public class RunStats
    {
        public static RunStats Current { get; private set; } = new RunStats();

        public static RunStats StartNew()
        {
            Current = new RunStats();
            return Current;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = new RunStats();

        private readonly Dictionary<string, string> codeDrafts = new Dictionary<string, string>();

        /// <summary>The code the player last left in the Java editor for this problem id this run, or null.</summary>
        public string CodeDraft(string problemId) =>
            problemId != null && codeDrafts.TryGetValue(problemId, out string code) ? code : null;

        /// <summary>Keeps the player's code for a problem for the rest of this run (never written to the problem asset).</summary>
        public void SetCodeDraft(string problemId, string code)
        {
            if (!string.IsNullOrEmpty(problemId))
                codeDrafts[problemId] = code ?? "";
        }

        public int LevelReached { get; set; } = 1;
        /// <summary>
        /// The floor the run is on (set on FloorStarted, and by the RunManager just before it loads the next floor). The
        /// floors of a level share its scene, so the FloorGenerator builds this floor when its scene loads; null = the
        /// scene's first floor.
        /// </summary>
        public FloorData Floor { get; set; }
        /// <summary>Room floors left through their exit this run.</summary>
        public int FloorsCleared { get; set; }
        public string LevelName { get; set; } = "";
        public float Seconds { get; set; }
        public int EnemiesKilled { get; set; }
        public int RoomsCleared { get; set; }
        public int BossesDefeated { get; set; }
        public float DamageTaken { get; set; }
        public int Suspicion { get; set; }
        public bool Ended => Result.HasValue;
        public RunResult? Result { get; set; }

        // ---------- Meta (Hub, saves, level select) ----------

        /// <summary>Started from the Hub desk (RunLauncher.Begin): the first level's RunManager keeps this RunStats.</summary>
        public bool Launched { get; set; }
        /// <summary>A level's RunManager has taken over this run (so a later level scene continues it).</summary>
        public bool Started { get; set; }
        /// <summary>The Hub already reacted to this run ending (return line played).</summary>
        public bool HubReturnHandled { get; set; }
        public int StartLevel { get; set; } = 1;
        /// <summary>Started from the level select at the desk (the tutorial is skipped).</summary>
        public bool FromLevelSelect { get; set; }
        /// <summary>Extra rerolls for the whole run (permanent upgrade), used when an offer's own rerolls run out.</summary>
        public int BonusRerolls { get; set; }
        /// <summary>Free upgrade picks still owed for skipped levels (level select).</summary>
        public int PendingFreePicks { get; set; }
        public int CreditsEarned { get; set; }
        public float DamageDealt { get; set; }
        public int FragmentsCollected { get; set; }
        /// <summary>The last level's boss (ASSIST) died this run: the victory screen continues to the ending.</summary>
        public bool FinalBossDefeated { get; set; }
        /// <summary>The highest suspicion tier ASSIST has already warned about this run.</summary>
        public int SuspicionTierAnnounced { get; set; }
        /// <summary>What dealt the killing blow (enemy display name), or empty.</summary>
        public string KilledBy { get; set; } = "";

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
