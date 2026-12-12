using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// S19: a boss's delayed area strikes (Adam's mortar shells, Godrick's glue blobs and follow-up swings, ASSIST's
    /// cursor). Each one is a red circle on the floor that fills up over its delay; for its first trackSeconds it
    /// follows the player, then it stays put, so moving after the lock dodges it, and standing still never does.
    /// When it lands it hits the player inside the circle (through walls: it falls from above), and the circle stays at
    /// full strength for landedSeconds (the impact).
    /// They run in the background (Update from the boss's Update), so the boss keeps attacking meanwhile.
    /// The circles are the boss's own area telegraphs (pooled; EnemyBase destroys them with the boss).
    /// S20: a strike with trackSeconds > 0 is aimed (at the player); one with 0 is scattered (area denial). For aimed
    /// ones it records whether the player stood inside the circle when it landed (AimedCaught), whether or not the hit
    /// could do damage (i-frames, an invulnerable smoke-test player): Hits only counts damage that went through.
    /// </summary>
    public class StrikeField
    {
        private class Strike
        {
            public Telegraph Mark;
            public Vector2 At;
            public float Radius, Start, Lands, TrackUntil, Damage, Knockback;
            public bool Aimed;
        }

        private readonly Func<Telegraph> createMark;
        private readonly Func<Vector2, float, float, float, bool> hit;
        private readonly Action<Vector2, float> landed;
        private readonly Func<Vector2?> target;
        private readonly Func<float> now;
        private readonly float landedSeconds;
        private readonly List<Strike> live = new List<Strike>();
        private readonly List<(Telegraph mark, float until)> impacts = new List<(Telegraph, float)>();
        private readonly Stack<Telegraph> spare = new Stack<Telegraph>();

        /// <summary>Strikes that have landed, and how many of them did damage (smoke test, diagnostics).</summary>
        public int Landed { get; private set; }
        public int Hits { get; private set; }
        /// <summary>S20: aimed strikes that landed, and how many landed with the player inside the circle.</summary>
        public int AimedLanded { get; private set; }
        public int AimedCaught { get; private set; }
        public int Pending => live.Count;

        /// <param name="createMark">A new area telegraph of the boss's (only called when the pool is empty).</param>
        /// <param name="hit">Hits the player if inside (center, radius, damage, knockback); true if it landed.</param>
        /// <param name="landed">Optional: the flash / shake where it landed.</param>
        /// <param name="target">The player's position now, or null when the boss has no target.</param>
        /// <param name="now">The boss's clock (game time, or the player's clock when it ignores slow motion).</param>
        /// <param name="landedSeconds">How long a landed circle stays at full strength (the impact).</param>
        public StrikeField(Func<Telegraph> createMark, Func<Vector2, float, float, float, bool> hit,
                           Action<Vector2, float> landed, Func<Vector2?> target, Func<float> now, float landedSeconds = 0.15f)
        {
            this.landedSeconds = landedSeconds;
            this.createMark = createMark;
            this.hit = hit;
            this.landed = landed;
            this.target = target;
            this.now = now;
        }

        /// <summary>A strike at a point, landing after delay seconds; it follows the player for its first trackSeconds.</summary>
        public void Add(Vector2 at, float radius, float delay, float damage, float knockback, float trackSeconds = 0f)
        {
            float t = now();
            var strike = new Strike
            {
                Mark = spare.Count > 0 ? spare.Pop() : createMark(),
                At = at,
                Radius = radius,
                Start = t,
                Lands = t + Mathf.Max(0.05f, delay),
                TrackUntil = t + Mathf.Clamp(trackSeconds, 0f, delay),
                Damage = damage,
                Knockback = knockback,
                Aimed = trackSeconds > 0f,
            };
            live.Add(strike);
            Show(strike, 0f);
        }

        /// <summary>Call every frame from the boss's Update while it is alive.</summary>
        public void Update()
        {
            float t = now();
            for (int i = impacts.Count - 1; i >= 0; i--)
                if (t >= impacts[i].until)
                {
                    Release(impacts[i].mark);
                    impacts.RemoveAt(i);
                }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Strike s = live[i];
                if (t < s.TrackUntil && target() is Vector2 follow)
                    s.At = follow;
                if (t < s.Lands)
                {
                    Show(s, Mathf.Clamp01((t - s.Start) / Mathf.Max(0.01f, s.Lands - s.Start)));
                    continue;
                }
                live.RemoveAt(i);
                Show(s, 1f);
                if (s.Mark != null)
                {
                    s.Mark.ShowArea(s.At, s.Radius);
                    impacts.Add((s.Mark, t + landedSeconds));
                }
                Landed++;
                if (s.Aimed)
                {
                    AimedLanded++;
                    Transform player = PlayerLocator.PlayerTransform;
                    if (player != null && Vector2.Distance(player.position, s.At) <= s.Radius)
                        AimedCaught++;
                }
                if (hit(s.At, s.Radius, s.Damage, s.Knockback))
                    Hits++;
                landed?.Invoke(s.At, s.Radius);
            }
        }

        /// <summary>Removes every strike still waiting (death, a phase change).</summary>
        public void Clear()
        {
            foreach (Strike s in live)
                Release(s.Mark);
            live.Clear();
            foreach ((Telegraph mark, float _) in impacts)
                Release(mark);
            impacts.Clear();
        }

        private static void Show(Strike s, float progress)
        {
            if (s.Mark == null)
                return;
            s.Mark.Progress = progress;
            s.Mark.ShowArea(s.At, s.Radius * Mathf.Lerp(0.5f, 1f, progress));
        }

        private void Release(Telegraph mark)
        {
            if (mark == null)
                return;
            mark.Hide();
            spare.Push(mark);
        }
    }
}
