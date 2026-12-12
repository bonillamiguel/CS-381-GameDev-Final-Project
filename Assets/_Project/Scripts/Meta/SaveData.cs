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
        /// <summary>Furthest level any run has reached (0 = none yet). Picks how sharp ASSIST's Hub lines are.</summary>
        public int furthestLevel;
        public int runCount;
        /// <summary>How many times the player has come back to the Hub after a run (picks the rotating ASSIST line).</summary>
        public int hubReturns;

        // Flags
        public bool openingSeen;
        public bool tutorialDone;
        /// <summary>S22: the first-run controls card (ControlsCard) was shown and closed.</summary>
        public bool controlsCardSeen;
        /// <summary>S22: the desk menu has been opened once, so the Hub's "go to the desk" line (DeskHint) is gone.</summary>
        public bool deskOpened;
        public bool firstHubReturnSeen;
        public bool gameBeaten;
        /// <summary>ASSIST has commented on the first permanent upgrade ever bought.</summary>
        public bool firstPurchaseSeen;
        // Day cycle (script v2): night at home -> work -> evening at home; after every run, a short work day.
        /// <summary>The first morning at work is done: he found the archive and copied it.</summary>
        public bool archiveFound;
        /// <summary>The first evening at home (the copy to the old laptop) has played.</summary>
        public bool firstEveningSeen;
        /// <summary>Work days played after runs (rotates ASSIST's work lines). A seen work day can be skipped.</summary>
        public int workDays;
        /// <summary>The last small detail a work day showed (-1 = none), so two days in a row differ.</summary>
        public int lastWorkDetail = -1;
        /// <summary>The last run ended with a death in the Core: the next work day plays ASSIST's special line.</summary>
        public bool diedInCore;
        /// <summary>The work day's "desk two down is empty" card has played (after note 9).</summary>
        public bool emptyChairCardSeen;

        /// <summary>Things in the apartment whose line has played (ApartmentObject ids): each plays once.</summary>
        public List<string> apartmentSeen = new List<string>();
        /// <summary>ASSIST's lines at home that have played (DialogueData ids): each plays once, one an evening at most.</summary>
        public List<string> assistHomeSeen = new List<string>();

        public bool HasApartmentSeen(string id) => apartmentSeen != null && apartmentSeen.Contains(id);

        public bool AddApartmentSeen(string id) => AddOnce(ref apartmentSeen, id);

        public bool HasAssistHomeSeen(string id) => assistHomeSeen != null && assistHomeSeen.Contains(id);

        public bool AddAssistHomeSeen(string id) => AddOnce(ref assistHomeSeen, id);

        private static bool AddOnce(ref List<string> list, string id)
        {
            if (list == null)
                list = new List<string>();
            if (string.IsNullOrEmpty(id) || list.Contains(id))
                return false;
            list.Add(id);
            return true;
        }

        /// <summary>The code editor's last picked language ("java", "python"); the editor opens in it.</summary>
        public string codeLanguage = "java";

        /// <summary>Employee 4472's notes found so far (0-based: level by level, floor by floor). Reread at the Hub desk.</summary>
        public List<int> notesFound = new List<int>();

        /// <summary>
        /// A save from before the day cycle (script v2) that has played runs already has the archive: it doesn't replay
        /// the first morning or the first evening.
        /// </summary>
        public SaveData UpgradeOlder()
        {
            if (runCount > 0 && !archiveFound)
            {
                archiveFound = true;
                firstEveningSeen = true;
            }
            return this;
        }

        public bool HasNote(int index) => notesFound != null && notesFound.Contains(index);

        /// <summary>Remembers a note. True if it's new.</summary>
        public bool AddNote(int index)
        {
            if (notesFound == null)
                notesFound = new List<int>();
            if (notesFound.Contains(index))
                return false;
            notesFound.Add(index);
            notesFound.Sort();
            return true;
        }

        public int NotesFoundCount => notesFound != null ? notesFound.Count : 0;

        /// <summary>archive.index entries unlocked (BestiaryEntryData ids).</summary>
        public List<string> bestiary = new List<string>();

        public bool HasBestiary(string id) => bestiary != null && bestiary.Contains(id);

        /// <summary>Unlocks an archive.index entry. True if it's new.</summary>
        public bool AddBestiary(string id)
        {
            if (bestiary == null)
                bestiary = new List<string>();
            if (string.IsNullOrEmpty(id) || bestiary.Contains(id))
                return false;
            bestiary.Add(id);
            return true;
        }

        /// <summary>Heat modifiers switched on at the Hub desk (HeatModifierData ids).</summary>
        public List<string> heat = new List<string>();

        public bool HasHeat(string id) => heat != null && heat.Contains(id);

        public void SetHeat(string id, bool on)
        {
            if (heat == null)
                heat = new List<string>();
            if (string.IsNullOrEmpty(id))
                return;
            if (on && !heat.Contains(id))
                heat.Add(id);
            else if (!on)
                heat.Remove(id);
        }

        /// <summary>LeetGrind problems solved at the Hub terminal (CodingProblem ids). Each paid its reward once.</summary>
        public List<string> solvedProblems = new List<string>();

        public bool HasSolvedProblem(string id) => solvedProblems != null && solvedProblems.Contains(id);

        /// <summary>Marks a problem solved. True if it wasn't before (the first solve, which pays).</summary>
        public bool AddSolvedProblem(string id)
        {
            if (solvedProblems == null)
                solvedProblems = new List<string>();
            if (string.IsNullOrEmpty(id) || solvedProblems.Contains(id))
                return false;
            solvedProblems.Add(id);
            return true;
        }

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
