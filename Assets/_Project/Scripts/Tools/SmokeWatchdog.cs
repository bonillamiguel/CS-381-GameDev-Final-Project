using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Combat;
using Game.Dungeon;
using Game.Meta;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// S17: the smoke run's watchdog. The S16 run hung for four hours: the stand-still test knocked the player through a
    /// door into a fragment room, its screen paused the game, and the test's scaled wait never ended. Every [Smoke] line
    /// counts as progress (Saw). After TimeoutSeconds with none, the run fails once with what was going on (the step, the
    /// last line, the screens open, the paused state, the player's room) and recovers: every screen or dialogue pausing
    /// the game is left or closed (Leave / Close / Stop), and anything still pausing is resumed, so a wait on game time
    /// carries on and the run moves on. If there is still no progress TimeoutSeconds after that, it fails again and
    /// ends the run (giveUp: the summary line and quit), instead of hanging.
    /// </summary>
    public class SmokeWatchdog
    {
        /// <summary>Seconds (real time) without a [Smoke] line before the watchdog steps in.</summary>
        public const float TimeoutSeconds = 60f;

        /// <summary>Public parameterless methods tried, in order, to close something that pauses the game.</summary>
        private static readonly string[] CloseMethods = { "Leave", "Close", "Stop" };

        private readonly Action<bool, string> check;
        private readonly Func<string> step;
        private readonly Action giveUp;
        private float lastProgress;
        private string lastLine = "none yet";
        private bool recovered;
        private bool running;

        /// <summary>Times it stepped in (the smoke summary reports it).</summary>
        public int Fired { get; private set; }

        public SmokeWatchdog(Action<bool, string> check, Func<string> step, Action giveUp)
        {
            this.check = check;
            this.step = step;
            this.giveUp = giveUp;
        }

        /// <summary>A log line: [Smoke] lines are progress (not the watchdog's own).</summary>
        public void Saw(string message)
        {
            if (message == null || !message.StartsWith("[Smoke]") || message.Contains("watchdog:"))
                return;
            lastProgress = Time.realtimeSinceStartup;
            lastLine = message.Length > 160 ? message.Substring(0, 160) + "..." : message;
            recovered = false;
        }

        /// <summary>Start with StartCoroutine; runs (on real time, paused or not) until Stop().</summary>
        public IEnumerator Run()
        {
            running = true;
            lastProgress = Time.realtimeSinceStartup;
            while (running)
            {
                if (Time.realtimeSinceStartup - lastProgress > TimeoutSeconds)
                {
                    Fired++;
                    lastProgress = Time.realtimeSinceStartup;
                    if (!recovered)
                    {
                        check(false, $"watchdog: no smoke progress for {TimeoutSeconds:0} s. {Describe()}; closing what pauses " +
                                     "the game and moving on");
                        recovered = true;
                        Recover();
                    }
                    else
                    {
                        check(false, $"watchdog: still no progress {TimeoutSeconds:0} s after recovering. {Describe()}; ending the run");
                        running = false;
                        giveUp();
                        yield break;
                    }
                }
                yield return null;
            }
        }

        public void Stop() => running = false;

        private string Describe()
        {
            var holders = GamePause.Holders.Select(Name).ToList();
            var screens = new List<string>();
            foreach (MonoBehaviour b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
            {
                if (b == null)
                    continue;
                PropertyInfo p = b.GetType().GetProperty("IsOpen", BindingFlags.Public | BindingFlags.Instance);
                PropertyInfo playing = b.GetType().GetProperty("IsPlaying", BindingFlags.Public | BindingFlags.Instance);
                if ((p != null && p.PropertyType == typeof(bool) && (bool)p.GetValue(b)) ||
                    (playing != null && playing.PropertyType == typeof(bool) && (bool)playing.GetValue(b)))
                    screens.Add(Name(b));
            }
            Room room = UnityEngine.Object.FindObjectsByType<Room>().FirstOrDefault(r => r != null && r.IsCurrent);
            Transform player = PlayerLocator.PlayerTransform;
            string at = player != null ? $" at ({player.position.x:0.0}, {player.position.y:0.0})" : "";
            return $"Step: {step()}; last line: \"{lastLine}\"; screens open: {(screens.Count > 0 ? string.Join(", ", screens) : "none")}; " +
                   $"paused: {(GamePause.IsPaused ? "yes" : "no")} (timeScale {Time.timeScale:0.##}, holders: " +
                   $"{(holders.Count > 0 ? string.Join(", ", holders) : "none")}); player room: {(room != null ? room.name : "none")}{at}";
        }

        /// <summary>Leaves or closes every pause holder that can be, then resumes whatever still pauses.</summary>
        private static void Recover()
        {
            foreach (object holder in GamePause.Holders.ToList())
            {
                if (holder is UnityEngine.Object o && o == null)
                    continue;
                foreach (string method in CloseMethods)
                {
                    MethodInfo m = holder.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                    if (m == null)
                        continue;
                    try
                    {
                        m.Invoke(holder, null);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[Smoke] watchdog: {Name(holder)}.{method}() threw {e.GetBaseException().Message}");
                    }
                    break;
                }
            }
            foreach (object holder in GamePause.Holders.ToList())
                GamePause.Resume(holder);
        }

        private static string Name(object who) =>
            who is UnityEngine.Object o ? (o == null ? $"a destroyed {who.GetType().Name}" : $"{who.GetType().Name} ({o.name})")
                : who?.GetType().Name ?? "null";
    }
}
