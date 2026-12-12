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
    ///
    /// Slow motion (e.g. the Sandwichvistan upgrade): SetNormalTimeScale(0.5f) ... SetNormalTimeScale(1f).
    /// NormalTimeScale is what time goes back to when nothing pauses it (hit-stop returns to it too).
    /// The player isn't slowed: player scripts run on PlayerClock, which speeds up by 1 / NormalTimeScale.
    /// </summary>
    public static class GamePause
    {
        public const string PlayerActionMap = "Player";

        private static readonly HashSet<object> Pausers = new HashSet<object>();
        private static readonly HashSet<object> InputLocks = new HashSet<object>();

        public static bool IsPaused => Pausers.Count > 0;
        /// <summary>
        /// S19: real seconds this frame, 0 while paused. Slow motion and hit-stop don't slow it: for what runs on the
        /// player's real time (ASSIST's vitals timer and its heartbeat, the run clock). Capped like Time.deltaTime.
        /// </summary>
        public static float RealDeltaTime => IsPaused ? 0f : Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);

        /// <summary>Time scale while not paused: 1, or less during slow motion.</summary>
        public static float NormalTimeScale { get; private set; } = 1f;
        public static bool PlayerInputLocked => Pausers.Count > 0 || InputLocks.Count > 0;

        /// <summary>Raised with the new paused state when it changes.</summary>
        public static event Action<bool> PausedChanged;

        /// <summary>What has the game paused right now (screens, dialogue...): for diagnostics and the smoke test.</summary>
        public static IReadOnlyCollection<object> Holders => Pausers;

        /// <summary>Raised with whatever stopped pausing (a screen or dialogue closed), even if others still pause.</summary>
        public static event Action<object> Released;

        public static void Pause(object who) => Change(Pausers, who, true);
        public static void Resume(object who) => Change(Pausers, who, false);
        public static void LockPlayerInput(object who) => Change(InputLocks, who, true);
        public static void UnlockPlayerInput(object who) => Change(InputLocks, who, false);

        /// <summary>Slow motion: the time scale used while the game isn't paused (clamped to 0.05..1).</summary>
        public static void SetNormalTimeScale(float scale)
        {
            NormalTimeScale = Mathf.Clamp(scale, 0.05f, 1f);
            PlayerClock.SetNormalTimeScale(NormalTimeScale);
            if (!IsPaused)
                Time.timeScale = NormalTimeScale;
        }

        /// <summary>Unpauses everything, ends slow motion and gives the controls back (scene loads, new runs).</summary>
        public static void ResetAll()
        {
            bool wasPaused = IsPaused;
            Pausers.Clear();
            InputLocks.Clear();
            NormalTimeScale = 1f;
            PlayerClock.SetNormalTimeScale(1f);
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
            if (!add && set == Pausers)
                Released?.Invoke(who);
            if (wasPaused != IsPaused)
                PausedChanged?.Invoke(IsPaused);
        }

        private static void Apply()
        {
            Time.timeScale = IsPaused ? 0f : NormalTimeScale;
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
            Released = null;
            NormalTimeScale = 1f;
            Time.timeScale = 1f;
        }
    }
}
