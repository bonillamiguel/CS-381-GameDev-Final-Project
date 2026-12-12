using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// What the Level 2 and 3 bosses share (Adam Smashed predates it and has its own copy):
    ///   - always busy: WantsToAttack is true whenever the attack cooldown is over; it walks toward the player
    ///     but stops at keepDistance.
    ///   - phase 2 at phase2Threshold of max HP: interrupts the current attack, body tint, screen shake, faster
    ///     telegraphs and cooldowns, then OnPhase2Started() for the boss's own changes. It can't be skipped (S12,
    ///     PhaseGate): no hit takes the boss past the threshold before phase 2, and it is invulnerable while its
    ///     phase-2 line plays and for phaseChangeInvincibility seconds after.
    ///   - on death: OnBossDeath() (clean up summons, walls...), then GameEvents.BossDefeated and RoomCleared
    ///     for its room (the RunManager then moves on to the next level or ends the run).
    ///   - helpers: room bounds, free-spot checks, a flash effect.
    /// Subclasses choose their attack in OnTelegraphStart and use PhaseTelegraph(seconds) for durations.
    /// </summary>
    public abstract class BossBase : EnemyBase, IPhasedBoss
    {
        [Header("Phase 2")]
        [SerializeField, Range(0f, 1f)] private float phase2Threshold = 0.5f;
        [SerializeField, Range(0.1f, 1f)] private float phase2TelegraphMultiplier = 0.8f;
        [SerializeField, Range(0.1f, 1f)] private float phase2CooldownMultiplier = 0.75f;
        [Tooltip("S12: after the phase-2 line ends, still invulnerable this many seconds (the transition).")]
        [SerializeField, Min(0f)] private float phaseChangeInvincibility = 1.2f;
        [Tooltip("S12: real seconds to wait for the phase-2 line to start (invulnerable meanwhile) before the transition.")]
        [SerializeField, Min(0f)] private float phaseLineWait = 1f;
        [Header("S19: Bloodhound's Shuffle")]
        [Tooltip("Real seconds a boss stays lost when the player hides (the upgrade's full hide is for other enemies). ASSIST ignores it: never.")]
        [SerializeField, Min(0f)] private float loseTrackSeconds = 0.3f;
        [SerializeField] private Color phase2Tint = new Color(1f, 0.5f, 0.4f);
        [SerializeField, Min(0f)] private float phaseChangeShake = 0.45f;

        [Header("Movement")]
        [Tooltip("Doesn't walk closer than this while chasing.")]
        [SerializeField, Min(0f)] private float keepDistance = 3.5f;

        [Header("Effects")]
        [Tooltip("Circle sprite for impact flashes.")]
        [SerializeField] private Sprite effectSprite;
        [SerializeField] private int effectSortingOrder = 20;

        private bool phase2;
        private PhaseGate gate;
        protected SpriteRenderer BodySprite { get; private set; }

        public bool InPhase2 => phase2;
        public float Phase2Threshold => phase2Threshold;
        /// <summary>S12: invulnerable through the phase-2 line and transition; hits before phase 2 stop at the threshold.</summary>
        public PhaseGate Gate => gate;
        public float PhaseTransitionSeconds => phaseChangeInvincibility;

        protected override void Awake()
        {
            base.Awake();
            Transform body = transform.Find("Body");
            BodySprite = body != null ? body.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            gate = new PhaseGate(Health, () => phase2, () => phase2Threshold);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Health.Changed += HandleHealthChanged;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Health.Changed -= HandleHealthChanged;
            gate?.Release();
        }

        protected override bool WantsToAttack(float distance) => true;

        /// <summary>Bosses keep the A* path (EnemyPathfinder), not the room's flow field.</summary>
        protected override bool UsesFlowField => false;
        protected override float LoseTrackSeconds => loseTrackSeconds;

        protected override Vector2 ChaseVelocity() =>
            DistanceToTarget > keepDistance ? ChaseDirection * MoveSpeed : Vector2.zero;

        protected override float CooldownDuration =>
            phase2 ? base.CooldownDuration * phase2CooldownMultiplier : base.CooldownDuration;

        /// <summary>A telegraph duration, shortened in phase 2.</summary>
        protected float PhaseTelegraph(float seconds) => phase2 ? seconds * phase2TelegraphMultiplier : seconds;

        /// <summary>Called once when phase 2 starts (after the interrupt, tint and invincibility).</summary>
        protected virtual void OnPhase2Started() { }

        /// <summary>Called once on death, before BossDefeated / RoomCleared. Clean up summons here.</summary>
        protected virtual void OnBossDeath() { }

        private void HandleHealthChanged(float currentHp, float maxHp)
        {
            // currentHp <= 0: a killing blow (only Kill() gets past the gate); don't start phase 2 then.
            if (phase2 || Health.IsDead || maxHp <= 0f || currentHp <= 0f || !gate.AtThreshold(currentHp, maxHp))
                return;
            phase2 = true;
            Interrupt();
            StartCoroutine(gate.Begin(phaseLineWait, phaseChangeInvincibility));
            if (BodySprite != null)
                BodySprite.color = phase2Tint;
            ScreenShake.Shake(phaseChangeShake, 0.4f);
            OnPhase2Started();
        }

        protected sealed override void OnDeath(DamageInfo killingBlow)
        {
            OnBossDeath();
            GameEvents.RaiseBossDefeated(gameObject);
            if (HomeRoom != null)
                GameEvents.RaiseRoomCleared(HomeRoom);
        }

        // ---------- Helpers ----------

        protected void Flash(Vector2 position, float radius, Color color, float duration = 0.3f) =>
            BlastEffect.Spawn(effectSprite, color, position, radius, duration, effectSortingOrder);

        /// <summary>The boss room's bounds (or a big box around the boss when it has no room).</summary>
        protected Bounds ArenaBounds()
        {
            Room room = HomeRoom != null ? HomeRoom.GetComponent<Room>() : null;
            return room != null ? room.WorldBounds : new Bounds(transform.position, new Vector3(30f, 20f, 0f));
        }

        protected bool InsideArena(Vector2 point, float margin)
        {
            Bounds b = ArenaBounds();
            b.Expand(-margin * 2f);
            return b.Contains(new Vector3(point.x, point.y, b.center.z));
        }

        protected Vector2 ClampToArena(Vector2 point, float margin)
        {
            Bounds b = ArenaBounds();
            return new Vector2(Mathf.Clamp(point.x, b.min.x + margin, b.max.x - margin),
                               Mathf.Clamp(point.y, b.min.y + margin, b.max.y - margin));
        }

        protected static bool IsFree(Vector2 point, float radius, Transform ignore = null)
        {
            foreach (Collider2D col in Physics2D.OverlapCircleAll(point, radius))
                if (!col.isTrigger && (ignore == null || !col.transform.IsChildOf(ignore)))
                    return false;
            return true;
        }

        /// <summary>Picks a random entry, never the same as last when there's another choice.</summary>
        protected static T PickDifferent<T>(List<T> options, T? last) where T : struct
        {
            if (last.HasValue && options.Exists(o => !o.Equals(last.Value)))
                options.RemoveAll(o => o.Equals(last.Value));
            return options[Random.Range(0, options.Count)];
        }
    }
}
