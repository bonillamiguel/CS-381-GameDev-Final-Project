using System;
using System.Collections.Generic;

namespace Game.Meta
{
    /// <summary>
    /// Everything that survives between runs, written as JSON by the SaveSystem. Add new fields with a default
    /// (JsonUtility leaves missing fields at their default when an older save is loaded).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        [Serializable]
        public class UpgradeLevel
        {
            public string id;
            public int level;
        }

        public int version = 1;
        public int credits;
        public List<UpgradeLevel> upgradeLevels = new List<UpgradeLevel>();
        /// <summary>Highest level a run can start at (1 = only Level 1; beating a level's boss unlocks the next).</summary>
        public int highestUnlockedLevel = 1;
        public int runCount;
        /// <summary>How many times the player has come back to the Hub after a run (picks the rotating ASSIST line).</summary>
        public int hubReturns;

        // Flags
        public bool openingSeen;
        public bool tutorialDone;
        public bool firstHubReturnSeen;
        public bool gameBeaten;
        /// <summary>ASSIST has commented on the first permanent upgrade ever bought.</summary>
        public bool firstPurchaseSeen;

        public int LevelOf(string upgradeId)
        {
            foreach (UpgradeLevel u in upgradeLevels)
                if (u.id == upgradeId)
                    return u.level;
            return 0;
        }

        public void SetLevel(string upgradeId, int level)
        {
            foreach (UpgradeLevel u in upgradeLevels)
                if (u.id == upgradeId)
                {
                    u.level = level;
                    return;
                }
            upgradeLevels.Add(new UpgradeLevel { id = upgradeId, level = level });
        }
    }
}
