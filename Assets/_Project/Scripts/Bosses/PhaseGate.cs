using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// S12 fix 1: phase 2 can't be skipped. Used by every boss (BossBase, AdamSmashedBoss); a plain class, the boss
    /// runs its coroutine.
    ///   - Before phase 2, no hit takes the boss below its threshold: the hit is cut to land exactly on it (Health's
    ///     IncomingDamageFilter, chained onto any filter already there), so even a huge burst stops at 50%.
    ///   - When phase 2 starts (Begin), the boss is invulnerable (an invincibility lock) while its phase-2 line plays:
    ///     it waits up to lineWait real seconds for a dialogue to start (StoryTriggers plays the line through
    ///     GameEvents, the boss never references it), then until it ends (the game is paused meanwhile), then
    ///     transition more seconds of game time. No line at all: lineWait, then the transition.
    /// </summary>
    public sealed class PhaseGate
    {
        private readonly Health health;
        private readonly System.Func<bool> inPhase2;
        private readonly System.Func<float> threshold;
        private bool locked;
        private bool dialogueStarted, dialogueEnded;

        /// <summary>True from the phase change until the transition is over (the boss takes no damage).</summary>
        public bool Locked => locked;
        /// <summary>How many hits were cut short at the threshold (smoke test).</summary>
        public int Clamped { get; private set; }

        public PhaseGate(Health health, System.Func<bool> inPhase2, System.Func<float> threshold)
        {
            this.health = health;
            this.inPhase2 = inPhase2;
            this.threshold = threshold;
            System.Func<DamageInfo, DamageInfo> previous = health.IncomingDamageFilter;
            health.IncomingDamageFilter = info =>
            {
                if (previous != null)
                    info = previous(info);
                return Clamp(info);
            };
        }

        /// <summary>HP the boss can't go below before phase 2.</summary>
        public float FloorHealth => health.Max * threshold();

        /// <summary>Is HP at (or under) the threshold? Allows for float rounding of a clamped hit.</summary>
        public bool AtThreshold(float currentHp, float maxHp) => currentHp <= maxHp * threshold() + 0.01f;

        private DamageInfo Clamp(DamageInfo info)
        {
            if (inPhase2() || info.Amount <= 0f)
                return info;
            float room = health.Current - FloorHealth;
            if (info.Amount > room)
            {
                info.Amount = Mathf.Max(0f, room);
                Clamped++;
            }
            return info;
        }

        /// <summary>Phase 2 just started: invulnerable through the phase-2 line and the transition.</summary>
        public IEnumerator Begin(float lineWait, float transition)
        {
            if (locked)
                yield break;
            locked = true;
            dialogueStarted = dialogueEnded = false;
            health.AddInvincibilityLock();
            GameEvents.DialogueStarted += HandleStarted;
            GameEvents.DialogueEnded += HandleEnded;
            try
            {
                float giveUp = Time.realtimeSinceStartup + lineWait;
                while (!dialogueStarted && Time.realtimeSinceStartup < giveUp)
                    yield return null;
                while (dialogueStarted && !dialogueEnded)
                    yield return null;
                if (transition > 0f)
                    yield return new WaitForSeconds(transition);
            }
            finally
            {
                Release();
            }
        }

        /// <summary>Ends the lock now (the boss died or was disabled mid-transition).</summary>
        public void Release()
        {
            GameEvents.DialogueStarted -= HandleStarted;
            GameEvents.DialogueEnded -= HandleEnded;
            if (!locked)
                return;
            locked = false;
            health.ReleaseInvincibilityLock();
        }

        private void HandleStarted(DialogueData _) => dialogueStarted = true;
        private void HandleEnded(DialogueData _)
        {
            if (dialogueStarted)
                dialogueEnded = true;
        }
    }
}
