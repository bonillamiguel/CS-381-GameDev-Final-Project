using Game.Core;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Which level is being played (1-3), from GameEvents.FloorStarted; 0 outside a level (Hub, Title). Lets looks that
    /// are shared by every level (e.g. the player's bullets) pick a per-level tint (PlaceTint).
    /// </summary>
    public static class CurrentPlace
    {
        public static int Level { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            Level = 0;
            GameEvents.FloorStarted -= HandleFloorStarted;
            GameEvents.FloorStarted += HandleFloorStarted;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleFloorStarted(FloorData floor) => Level = floor != null ? floor.LevelNumber : 0;

        // A new scene is outside any level until its floor starts.
        private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene _, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (mode == UnityEngine.SceneManagement.LoadSceneMode.Single)
                Level = 0;
        }
    }
}
