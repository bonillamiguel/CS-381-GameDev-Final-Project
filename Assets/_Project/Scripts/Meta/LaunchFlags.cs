using System;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Command-line flags for testing a Windows build. Only honoured in a player build that was started with the flag
    /// (never in the Editor, never saved).
    ///   -unlockAll   the desk offers every level, so Levels 2 and 3 can be played without beating the bosses first
    ///                (a demo / grading shortcut, see README.md). The save's unlocked levels don't change.
    /// </summary>
    public static class LaunchFlags
    {
        public const string UnlockAllFlag = "-unlockAll";

        private static bool? unlockAll;

        /// <summary>True in a build started with -unlockAll (any letter case).</summary>
        public static bool UnlockAll => unlockAll ??= !Application.isEditor && Has(UnlockAllFlag);

        public static bool Has(string flag) =>
            Array.Exists(Environment.GetCommandLineArgs(), a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => unlockAll = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LogActive()
        {
            if (UnlockAll)
                Debug.Log($"[LaunchFlags] {UnlockAllFlag}: every level is open at the desk (the save is not changed).");
        }
    }
}
