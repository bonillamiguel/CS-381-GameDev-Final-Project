using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Slow, heavy, shielded from the front (Level 1: "MinTac Officer").
    /// It turns toward the player at turnSpeed, so circling round it works. Hits that come from inside the
    /// shield arc in front of it (shieldArc degrees around where it faces) are reduced to frontDamageMultiplier
    /// (0 = fully blocked; the shield flashes); hits from the sides and back land normally. This uses
    /// Health.IncomingDamageFilter.
    /// The shield can be broken: it has its own HP (shieldHealthFraction x the tank's max HP), and every front hit
    /// takes its full damage off the shield. The shield darkens as it wears down; at 0 it breaks (disappears with a
    /// flash) and the tank takes full damage from every side. With shieldRegenTime > 0 it comes back after that long.
    /// The hit that breaks it is still blocked.
    /// Attack (shield bash): when the player is in AttackRange and roughly in front, a red bar shows the bash
    /// path for the telegraph time (it keeps turning for the first part, then locks), then it shoves forward
    /// bashDistance and hits the player once for AttackDamage with big knockback.
    /// Delayed swing (Swing Instead Of Bash, Level 2's Crucible Night-Shift Knight): instead of the bash it raises its
    /// weapon: a red area in front fills over the telegraph time, then stays full for Swing Delay (it waits, to catch
    /// an early dodge), then the swing hits everything in that area. It doesn't move during the swing.
    /// </summary>
    public class TankEnemy : EnemyBase
    {
        [Header("Shield")]
        [Tooltip("Width of the protected front, in degrees.")]
        [SerializeField, Range(0f, 360f)] private float shieldArc = 120f;
        [Tooltip("Damage taken from the front, as a fraction (0 = fully blocked).")]
        [SerializeField, Range(0f, 1f)] private float frontDamageMultiplier = 0.1f;
        [Tooltip("Knockback taken from the front, as a fraction.")]
        [SerializeField, Range(0f, 1f)] private float frontKnockbackMultiplier = 0.2f;
        [Tooltip("Degrees per second it turns toward the player.")]
        [SerializeField, Min(0f)] private float turnSpeed = 100f;
        [Tooltip("The shield sprite. It is placed in front of the body and turned to face where the tank faces.")]
        [SerializeField] private SpriteRenderer shieldVisual;
        [SerializeField, Min(0f)] private float shieldOffset = 0.65f;
        [SerializeField] private Color shieldBlockFlash = Color.white;
        [SerializeField, Min(0.01f)] private float shieldFlashTime = 0.08f;

        [Header("Breakable shield")]
        [Tooltip("Shield HP as a fraction of the tank's max HP (0 = the shield never breaks). Above 1, so breaking it " +
                 "costs more than killing the tank from the side: flanking stays the best answer, breaking is the fallback.")]
        [SerializeField, Min(0f)] private float shieldHealthFraction = 6f;
        [Tooltip("Seconds after breaking before the shield comes back at full HP (0 = it stays broken).")]
        [SerializeField, Min(0f)] private float shieldRegenTime = 0f;
        [Tooltip("Shield colour when it's nearly broken (it fades from its normal colour to this).")]
        [SerializeField] private Color shieldDamagedColor = new Color(0.45f, 0.2f, 0.2f, 1f);
        [Tooltip("Flash shown on the frame the shield breaks.")]
        [SerializeField] private Color shieldBreakFlash = new Color(1f, 0.85f, 0.3f, 1f);
        [SerializeField, Min(0.01f)] private float shieldBreakFlashTime = 0.15f;

        [Header("Shield bash")]
        [SerializeField, Min(0f)] private float bashDistance = 2.8f;
        [SerializeField, Min(0.1f)] private float bashSpeed = 11f;
        [SerializeField, Min(0.1f)] private float bashWidth = 1.4f;
        [SerializeField, Min(0f)] private float bashKnockback = 10f;
        [Tooltip("Hit radius around the body centre during the bash.")]
        [SerializeField, Min(0.1f)] private float bashHitRadius = 1.3f;
        [Tooltip("Only bashes when the player is within this many degrees of where it faces.")]
        [SerializeField, Range(0f, 180f)] private float bashAimTolerance = 35f;
        [Tooltip("Fraction of the telegraph during which it keeps turning before the bash locks.")]
        [SerializeField, Range(0f, 1f)] private float trackFraction = 0.5f;

        [Header("Delayed swing (instead of the bash)")]
        [SerializeField] private bool swingInsteadOfBash;
        [Tooltip("Radius of the swing's area; its centre is this far in front of the body, times Swing Reach.")]
        [SerializeField, Min(0.1f)] private float swingRadius = 1.8f;
        [SerializeField, Range(0f, 1f)] private float swingReach = 0.6f;
        [Tooltip("Extra wait with the telegraph full before the swing lands (the delay).")]
        [SerializeField, Min(0f)] private float swingDelay = 0.55f;
        [SerializeField, Min(0f)] private float swingKnockback = 8f;

        private Telegraph bashLine;
        private Telegraph swingArea;
        private Vector2 facing = Vector2.down;
        private Vector2 bashStart;
        private float bashEndTime;
        private bool bashHit;
        private bool blocked;
        private Color shieldColor = Color.white;
        private float shieldFlashEnd;
        private float shieldMax;
        private float shieldCurrent;
        private bool shieldBroken;
        private float shieldRegenAt;
        private float shieldHideAt = -1f;

        /// <summary>Unit vector the tank (and its shield) faces.</summary>
        public Vector2 Facing => facing;
        public bool ShieldBroken => shieldBroken;
        /// <summary>Shield HP left, 0..1 (1 when the shield can't break).</summary>
        public float ShieldNormalized => shieldMax > 0f ? Mathf.Clamp01(shieldCurrent / shieldMax) : 1f;

        protected override void Awake()
        {
            base.Awake();
            bashLine = CreateLineTelegraph("Bash");
            if (swingInsteadOfBash)
                swingArea = CreateAreaTelegraph("Swing");
            if (shieldVisual != null)
                shieldColor = shieldVisual.color;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Health.IncomingDamageFilter = FilterHit;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Health.IncomingDamageFilter == (System.Func<DamageInfo, DamageInfo>)FilterHit)
                Health.IncomingDamageFilter = null;
        }

        protected override void Start()
        {
            base.Start();
            if (HasTarget && DirectionToTarget != Vector2.zero)
                facing = DirectionToTarget;
            // After Awake and any spawn-time HP scaling (elites, the level's enemy mix), so the shield scales too.
            shieldMax = Health.Max * shieldHealthFraction;
            shieldCurrent = shieldMax;
            UpdateShieldVisual();
        }

        protected override void Update()
        {
            base.Update();
            if (Health.IsDead)
                return;
            bool turning = CurrentState == State.Chase || CurrentState == State.Idle ||
                           (CurrentState == State.Telegraph && telegraphProgress < trackFraction);
            if (turning && HasTarget && DirectionToTarget != Vector2.zero)
                facing = Vector2Rotate(facing, DirectionToTarget, turnSpeed * Time.deltaTime);
            if (shieldBroken && shieldRegenTime > 0f && Time.time >= shieldRegenAt)
                RestoreShield();
            UpdateShieldVisual();
        }

        // ---------- Shield ----------

        /// <summary>True if a hit travelling in this direction comes at the shield (from the front).</summary>
        public bool IsFrontHit(Vector2 hitDirection)
        {
            if (hitDirection.sqrMagnitude < 0.0001f)
                return false; // no direction (e.g. bleed ticks): not blockable
            float angle = Vector2.Angle(-hitDirection, facing);
            return angle <= shieldArc * 0.5f;
        }

        private DamageInfo FilterHit(DamageInfo info)
        {
            if (shieldBroken || !IsFrontHit(info.Direction))
                return info;
            float hitOnShield = info.Amount;
            info.Amount *= frontDamageMultiplier;
            info.Knockback *= frontKnockbackMultiplier;
            if (shieldMax > 0f)
            {
                shieldCurrent -= hitOnShield;
                if (shieldCurrent <= 0f)
                {
                    BreakShield();
                    return info;
                }
            }
            FlashShield(shieldBlockFlash, shieldFlashTime);
            return info;
        }

        private void BreakShield()
        {
            shieldBroken = true;
            shieldCurrent = 0f;
            shieldRegenAt = Time.time + shieldRegenTime;
            FlashShield(shieldBreakFlash, shieldBreakFlashTime);
            shieldHideAt = Time.unscaledTime + shieldBreakFlashTime; // hidden once the break flash is over
        }

        private void RestoreShield()
        {
            shieldBroken = false;
            shieldCurrent = shieldMax;
            shieldHideAt = -1f;
            if (shieldVisual != null)
                shieldVisual.enabled = true;
        }

        private void FlashShield(Color color, float seconds)
        {
            if (shieldVisual == null)
                return;
            shieldVisual.color = color;
            shieldFlashEnd = Time.unscaledTime + seconds;
        }

        private void UpdateShieldVisual()
        {
            if (shieldVisual == null)
                return;
            Transform t = shieldVisual.transform;
            t.position = Position + facing * shieldOffset;
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
            if (shieldBroken && shieldHideAt >= 0f && Time.unscaledTime >= shieldHideAt)
            {
                shieldVisual.enabled = false;
                shieldHideAt = -1f;
            }
            if (Time.unscaledTime >= shieldFlashEnd)
            {
                // Worn shields fade toward the damaged colour, so players can see it's about to break.
                Color target = Color.Lerp(shieldDamagedColor, shieldColor, ShieldNormalized);
                if (shieldVisual.color != target)
                    shieldVisual.color = target;
            }
        }

        // ---------- Bash ----------

        private float telegraphProgress;

        protected override bool WantsToAttack(float distance) =>
            distance <= data.AttackRange && Vector2.Angle(facing, DirectionToTarget) <= bashAimTolerance;

        /// <summary>The delayed swing is on (the Knight).</summary>
        public bool Swings => swingInsteadOfBash;
        /// <summary>How long the swing's telegraph stays full before it lands.</summary>
        public float SwingDelay => swingInsteadOfBash ? swingDelay : 0f;

        protected override float TelegraphDuration => data.TelegraphTime + SwingDelay;

        private Vector2 SwingCenter => Position + facing * (swingRadius * swingReach);

        protected override void OnTelegraphStart() => telegraphProgress = 0f;

        protected override void OnTelegraphUpdate(float progress)
        {
            if (swingInsteadOfBash)
            {
                // Fills over the telegraph time, then stays full for the delay. Turning stops with the track fraction.
                float total = TelegraphDuration;
                float filled = total > 0f ? Mathf.Clamp01(progress * total / Mathf.Max(0.01f, data.TelegraphTime)) : 1f;
                telegraphProgress = filled;
                swingArea.Progress = filled;
                swingArea.ShowArea(SwingCenter, swingRadius);
                return;
            }
            telegraphProgress = progress;
            bashLine.Progress = progress;
            bashLine.ShowLine(Position, Position + facing * (bashDistance + bashHitRadius), bashWidth);
        }

        protected override void OnTelegraphEnd()
        {
            telegraphProgress = 0f;
            bashLine.Hide();
            swingArea?.Hide();
        }

        protected override void OnAttackStart()
        {
            if (swingInsteadOfBash)
            {
                DamagePlayerInRadius(SwingCenter, swingRadius, data.AttackDamage, swingKnockback);
                blocked = true; // no movement: the swing is instant
                return;
            }
            bashStart = Position;
            bashHit = false;
            blocked = false;
            bashEndTime = Time.time + bashDistance / bashSpeed * 1.5f;
        }

        protected override Vector2 AttackVelocity() => blocked ? Vector2.zero : facing * bashSpeed;

        protected override bool AttackUpdate()
        {
            if (swingInsteadOfBash)
                return true;
            if (!bashHit && DamagePlayerInRadius(Position, bashHitRadius, data.AttackDamage, bashKnockback))
                bashHit = true;
            return blocked || Time.time >= bashEndTime || Vector2.Distance(bashStart, Position) >= bashDistance;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (CurrentState == State.Attack && !collision.collider.isTrigger &&
                collision.collider.GetComponentInParent<IDamageable>() == null)
                blocked = true;
        }

        private static Vector2 Vector2Rotate(Vector2 from, Vector2 to, float maxDegrees)
        {
            float a = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg;
            float b = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            float r = Mathf.MoveTowardsAngle(a, b, maxDegrees) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = Color.cyan;
            Vector3 p = transform.position;
            Vector2 left = Quaternion.Euler(0f, 0f, shieldArc * 0.5f) * facing;
            Vector2 right = Quaternion.Euler(0f, 0f, -shieldArc * 0.5f) * facing;
            Gizmos.DrawLine(p, p + (Vector3)left * 1.5f);
            Gizmos.DrawLine(p, p + (Vector3)right * 1.5f);
        }
    }
}
