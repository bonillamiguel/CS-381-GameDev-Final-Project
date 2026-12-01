namespace Game.Meta
{
    /// <summary>
    /// Starts runs. The Hub desk calls Begin; a level's RunManager calls PrepareNewRun itself when a level scene is played
    /// without going through the Hub (e.g. Play in the Editor).
    /// </summary>
    public static class RunLauncher
    {
        /// <summary>A fresh RunStats for a new run: free rerolls from permanent upgrades, run count saved.</summary>
        public static RunStats PrepareNewRun(ProgressionData progression, int startLevel = 1, bool fromLevelSelect = false)
        {
            RunStats stats = RunStats.StartNew();
            stats.StartLevel = startLevel;
            stats.FromLevelSelect = fromLevelSelect;
            stats.BonusRerolls = PermanentUpgrades.FreeRerolls(progression);
            if (progression != null && startLevel > 1)
                stats.PendingFreePicks = (startLevel - 1) * progression.FreePicksPerSkippedLevel;
            SaveSystem.Data.runCount++;
            SaveSystem.Save();
            return stats;
        }

        /// <summary>The Hub desk: a new run starting at the given level (1 unless level select is used).</summary>
        public static void Begin(ProgressionData progression, int startLevel = 1, bool fromLevelSelect = false)
        {
            if (progression == null)
                return;
            string scene = progression.LevelScene(startLevel);
            if (string.IsNullOrEmpty(scene))
                return;
            RunStats stats = PrepareNewRun(progression, startLevel, fromLevelSelect);
            stats.Launched = true;
            SceneFlow.Load(scene);
        }
    }
}
