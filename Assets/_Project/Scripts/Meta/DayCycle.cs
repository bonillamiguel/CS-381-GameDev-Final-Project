namespace Game.Meta
{
    /// <summary>
    /// The day cycle (docs/script-v2.md): every run is one night. After a run (death or quitting) he sleeps, works the
    /// next day (the Workplace scene) and comes home in the evening (the Hub). New game: the Opening (night at home),
    /// then the first morning at work, then the first evening at home.
    /// </summary>
    public static class DayCycle
    {
        /// <summary>The Hub was loaded at the end of a work day (it opens with the "Evening." card). Not saved.</summary>
        public static bool ArrivingFromWork { get; set; }

        /// <summary>A run is over (died or quit): sleep, then the next work day.</summary>
        public static void EndOfRun(ProgressionData progression)
        {
            ArrivingFromWork = false;
            SceneFlow.Load(progression != null ? progression.WorkplaceScene : "Workplace");
        }

        /// <summary>The work day is over: home for the evening.</summary>
        public static void GoHome(ProgressionData progression)
        {
            ArrivingFromWork = true;
            SceneFlow.Load(progression != null ? progression.HubScene : "Hub");
        }

        /// <summary>Where continue() on the title screen picks up: the opening, the first morning, or home.</summary>
        public static string ContinueScene(ProgressionData progression, SaveData save)
        {
            if (progression == null || save == null)
                return "Hub";
            if (!save.openingSeen)
                return progression.OpeningScene;
            return save.archiveFound ? progression.HubScene : progression.WorkplaceScene;
        }
    }
}
