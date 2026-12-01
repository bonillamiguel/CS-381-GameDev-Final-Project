using System.Collections;
using Game.Meta;
using Game.UI;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// Level select (#42): a run started at a later level is owed free upgrade picks (RunStats.PendingFreePicks, set by
    /// RunLauncher: ProgressionData.FreePicksPerSkippedLevel per level skipped). Once the level has started, this opens
    /// the upgrade screen that many times in a row, one pick each.
    /// </summary>
    public class FreePicksGranter : MonoBehaviour
    {
        [SerializeField] private UpgradeScreen screen;
        [Tooltip("Real seconds after the level loads before the first pick.")]
        [SerializeField, Min(0f)] private float startDelay = 1f;

        public bool Granting { get; private set; }

        private IEnumerator Start()
        {
            if (screen == null || RunStats.Current.PendingFreePicks <= 0)
                yield break;
            Granting = true;
            yield return new WaitForSecondsRealtime(startDelay);
            while (RunStats.Current.PendingFreePicks > 0)
            {
                // Wait for anything else that paused the game (a level intro line).
                while (GamePause.IsPaused)
                    yield return null;
                screen.Open();
                yield return null;
                if (!screen.IsOpen)
                    break; // nothing to offer
                RunStats.Current.PendingFreePicks--;
                while (screen.IsOpen)
                    yield return null;
            }
            Granting = false;
        }
    }
}
