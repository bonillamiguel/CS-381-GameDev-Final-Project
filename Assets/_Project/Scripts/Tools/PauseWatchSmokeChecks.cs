using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Meta;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's pause watch (S3): for the whole run, the game may only be paused while something is on screen.
    /// Every frame, each pause holder (GamePause.Holders) must still be showing: one of its ShowingProperties is true.
    /// A holder that has nothing showing for GraceSeconds (a screen that closed or hid without resuming, or was
    /// destroyed while pausing) fails once, named, with the last screen or dialogue that closed (GamePause.Released).
    /// Holders with none of those properties (RunManager's run-end pause, followed by a scene load) aren't judged.
    /// Summary() at the end: one check over every close it watched.
    /// </summary>
    public class PauseWatchSmokeChecks
    {
        /// <summary>A pause holder is on screen when any of these bool properties is true (the desk counts its sub-screens,
        /// the LeetGrind terminal its editor through InUse).</summary>
        private static readonly string[] ShowingProperties =
            { "IsOpen", "IsPlaying", "InUse", "LevelSelectOpen", "NotesOpen", "ArchiveOpen", "HeatOpen" };

        /// <summary>How long a holder may pause with nothing showing (one close and the next open in the same moment).</summary>
        private const float GraceSeconds = 0.5f;

        private readonly Action<bool, string> check;
        private readonly Action<string> log;
        private readonly Dictionary<object, float> hiddenSince = new Dictionary<object, float>();
        private readonly HashSet<string> reported = new HashSet<string>();
        private string lastClosed = "nothing yet";
        private bool running;

        public int Closes { get; private set; }
        public int Stale { get; private set; }

        public PauseWatchSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        /// <summary>Start with StartCoroutine; runs until Summary().</summary>
        public IEnumerator Run()
        {
            running = true;
            GamePause.Released += HandleReleased;
            try
            {
                while (running)
                {
                    Inspect();
                    yield return null;
                }
            }
            finally
            {
                GamePause.Released -= HandleReleased;
            }
        }

        /// <summary>Stops watching and checks that nothing was ever left paused.</summary>
        public void Summary()
        {
            running = false;
            log($"pause watch: {Closes} screen and dialogue closes, {Stale} left the game paused with nothing on screen");
            check(Stale == 0, $"the game was never left paused with nothing on screen ({Closes} screen and dialogue closes watched" +
                              $"{(Stale > 0 ? $"; stuck: {string.Join(", ", reported)}" : "")})");
        }

        private void HandleReleased(object who)
        {
            Closes++;
            lastClosed = Name(who);
        }

        private void Inspect()
        {
            if (!GamePause.IsPaused)
            {
                hiddenSince.Clear();
                return;
            }
            var holders = GamePause.Holders.ToList();
            foreach (object gone in hiddenSince.Keys.Where(k => !holders.Contains(k)).ToList())
                hiddenSince.Remove(gone);
            foreach (object holder in holders)
            {
                bool? showing = Showing(holder);
                if (showing != false)
                {
                    hiddenSince.Remove(holder);
                    continue;
                }
                if (!hiddenSince.TryGetValue(holder, out float since))
                {
                    hiddenSince[holder] = Time.realtimeSinceStartup;
                    continue;
                }
                if (Time.realtimeSinceStartup - since < GraceSeconds)
                    continue;
                string name = Name(holder);
                if (!reported.Add(name))
                    continue;
                Stale++;
                check(false, $"pause watch: {name} keeps the game paused with nothing on screen " +
                             $"(last to close: {lastClosed}; holders: {string.Join(", ", holders.Select(Name))})");
            }
        }

        /// <summary>True / false from the holder's showing properties; null if it has none (not judged).
        /// A destroyed holder still pausing counts as not showing.</summary>
        private static bool? Showing(object holder)
        {
            if (holder is UnityEngine.Object o && o == null)
                return false;
            bool found = false;
            Type type = holder.GetType();
            foreach (string property in ShowingProperties)
            {
                PropertyInfo p = type.GetProperty(property, BindingFlags.Public | BindingFlags.Instance);
                if (p == null || p.PropertyType != typeof(bool))
                    continue;
                found = true;
                if ((bool)p.GetValue(holder))
                    return true;
            }
            return found ? false : (bool?)null;
        }

        private static string Name(object who) =>
            who is UnityEngine.Object o ? (o == null ? $"a destroyed {who.GetType().Name}" : $"{who.GetType().Name} ({o.name})")
                : who?.GetType().Name ?? "null";
    }
}
