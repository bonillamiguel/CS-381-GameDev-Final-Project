using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Meta
{
    /// <summary>
    /// The one place that changes Time.timeScale for pausing, and turns the player's controls off/on.
    /// Several things can pause at once (upgrade screen, end screens); the game resumes when all have resumed.
    ///
    ///   GamePause.Pause(this);  ...  GamePause.Resume(this);
    ///   GamePause.LockPlayerInput(this);  // controls off but time keeps running (e.g. while dead)
    ///
    /// Controls are switched off by disabling the "Player" map of the project-wide input actions,
    /// so menus (which use the UI input module) still work. Hit-stop checks IsPaused before touching time.
    /// </summary>
    public static class GamePause
    {
        public const string PlayerActionMap = "Player";

        private static readonly HashSet<object> Pausers = new HashSet<object>();
        private static readonly HashSet<object> InputLocks = new HashSet<object>();

        public static bool IsPaused => Pausers.Count > 0;
        public static bool PlayerInputLocked => Pausers.Count > 0 || InputLocks.Count > 0;

        /// <summary>Raised with the new paused state when it changes.</summary>
        public static event Action<bool> PausedChanged;

        public static void Pause(object who) => Change(Pausers, who, true);
        public static void Resume(object who) => Change(Pausers, who, false);
        public static void LockPlayerInput(object who) => Change(InputLocks, who, true);
        public static void UnlockPlayerInput(object who) => Change(InputLocks, who, false);

        /// <summary>Unpauses everything and gives the controls back (scene loads, new runs).</summary>
        public static void ResetAll()
        {
            bool wasPaused = IsPaused;
            Pausers.Clear();
            InputLocks.Clear();
            Apply();
            if (wasPaused)
                PausedChanged?.Invoke(false);
        }

        private static void Change(HashSet<object> set, object who, bool add)
        {
            if (who == null)
                return;
            bool wasPaused = IsPaused;
            bool changed = add ? set.Add(who) : set.Remove(who);
            if (!changed)
                return;
            Apply();
            if (wasPaused != IsPaused)
                PausedChanged?.Invoke(IsPaused);
        }

        private static void Apply()
        {
            Time.timeScale = IsPaused ? 0f : 1f;
            InputActionMap map = InputSystem.actions != null ? InputSystem.actions.FindActionMap(PlayerActionMap) : null;
            if (map == null)
                return;
            if (PlayerInputLocked)
                map.Disable();
            else
                map.Enable();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pausers.Clear();
            InputLocks.Clear();
            PausedChanged = null;
            Time.timeScale = 1f;
        }
    }
}
