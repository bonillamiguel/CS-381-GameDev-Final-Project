using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Keeps its distance and shoots (Level 1: "Arasucka Security").
    /// Chase: backs off when closer than EnemyData.PreferredDistance minus a band, walks in when farther
    /// than it plus the band, and strafes sideways in between.
    /// Attack when in AttackRange with a clear line of sight: a red aim line tracks the player for most of
    /// the telegraph, then locks (that's the moment to dodge), then it fires shotCount bullets along the line.
    /// With MoveSpeed 0 it works as a stationary turret.
    /// Lead Fraction above 0 (the Core's Autocomplete) aims where the player is about to be: the player's position plus
    /// their velocity times the bullet's travel time, times Lead Fraction. The aim line shows that point.
    /// </summary>
    public class RangedEnemy : EnemyBase
    {
        [Header("Shooting")]
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField, Min(0f)] private float bulletSpeed = 9f;
        [SerializeField, Min(0.1f)] private float bulletLifetime = 2.5f;
        [Tooltip("Bullets per attack, fired one after another along the locked line.")]
        [SerializeField, Min(1)] private int shotCount = 1;
        [SerializeField, Min(0f)] private float shotInterval = 0.12f;
        [Tooltip("Fraction of the telegraph during which the aim line follows the player before it locks.")]
        [SerializeField, Range(0f, 1f)] private float trackFraction = 0.7f;
        [SerializeField, Min(0.01f)] private float aimLineWidth = 0.12f;
        [Tooltip("Sprite turned to face where it aims. Empty = the first child sprite.")]
        [SerializeField] private Transform facingVisual;
        [Tooltip("0 = aims at the player; 1 = aims where they'll be when the bullet arrives (if they keep moving).")]
        [SerializeField, Range(0f, 1.5f)] private float leadFraction;
        [Tooltip("Never leads by more than this many units.")]
        [SerializeField, Min(0f)] private float maxLead = 4f;

        [Header("Movement")]
        [Tooltip("How far from PreferredDistance still counts as 'right distance' (then it strafes).")]
        [SerializeField, Min(0f)] private float distanceBand = 1.5f;
        [SerializeField, Range(0f, 1f)] private float strafeSpeedFraction = 0.5f;
        [Tooltip("Seconds between strafe direction changes.")]
        [SerializeField, Min(0.1f)] private float strafeSwitchTime = 1.5f;

        private Telegraph aimLine;
        private Vector2 lockedDirection = Vector2.right;
        private int shotsLeft;
        private float nextShotTime;
        private float strafeSign = 1f;
        private float strafeTimer;
        private Rigidbody2D targetBody;

        public float LeadFraction => leadFraction;

        /// <summary>Where it aims now: the player, or where the player is about to be (Lead Fraction).</summary>
        public Vector2 AimPoint
        {
            get
            {
                if (!HasTarget || leadFraction <= 0f || bulletSpeed <= 0f)
                    return TargetPosition;
                if (targetBody == null || targetBody.transform != Target)
                    targetBody = Target.GetComponent<Rigidbody2D>();
                Vector2 velocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
                float travel = DistanceToTarget / bulletSpeed;
                return TargetPosition + Vector2.ClampMagnitude(velocity * travel * leadFraction, maxLead);
            }
        }

        private Vector2 AimDirection
        {
            get
            {
                Vector2 d = AimPoint - Position;
                return d.sqrMagnitude > 0.0001f ? d.normalized : DirectionToTarget;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            aimLine = CreateLineTelegraph("Aim");
            strafeSign = Random.value < 0.5f ? -1f : 1f;
            if (facingVisual == null)
            {
                var sprite = GetComponentInChildren<SpriteRenderer>();
                facingVisual = sprite != null && sprite.transform != transform ? sprite.transform : null;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (facingVisual == null || Health.IsDead)
                return;
            Vector2 look = CurrentState == State.Telegraph || CurrentState == State.Attack ? lockedDirection : DirectionToTarget;
            if (look != Vector2.zero)
                facingVisual.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg);
        }

        protected override bool WantsToAttack(float distance) => distance <= data.AttackRange && HasLineOfSight();

        protected override Vector2 ChaseVelocity()
        {
            if (MoveSpeed <= 0f)
                return Vector2.zero;

            strafeTimer -= Time.fixedDeltaTime;
            if (strafeTimer <= 0f)
            {
                strafeTimer = strafeSwitchTime * Random.Range(0.7f, 1.3f);
                strafeSign = -strafeSign;
            }

            float distance = DistanceToTarget;
            float preferred = data.PreferredDistance > 0f ? data.PreferredDistance : data.AttackRange * 0.7f;
            Vector2 toTarget = DirectionToTarget;
            if (distance > preferred + distanceBand || !HasLineOfSight())
                return ChaseDirection * MoveSpeed; // around walls until it can see the player
            if (distance < preferred - distanceBand)
                return -toTarget * MoveSpeed;
            Vector2 side = new Vector2(-toTarget.y, toTarget.x) * strafeSign;
            return side * MoveSpeed * strafeSpeedFraction;
        }

        protected override void OnTelegraphStart()
        {
            lockedDirection = AimDirection != Vector2.zero ? AimDirection : lockedDirection;
        }

        protected override void OnTelegraphUpdate(float progress)
        {
            if (progress < trackFraction && HasTarget)
                lockedDirection = AimDirection != Vector2.zero ? AimDirection : lockedDirection;
            aimLine.Progress = progress;
            aimLine.ShowLine(Position, Position + lockedDirection * data.AttackRange, aimLineWidth);
        }

        protected override void OnTelegraphEnd() => aimLine.Hide();

        protected override void OnAttackStart()
        {
            shotsLeft = shotCount;
            nextShotTime = Time.time;
        }

        protected override bool AttackUpdate()
        {
            while (shotsLeft > 0 && Time.time >= nextShotTime)
            {
                FireProjectile(bulletPrefab, Position + lockedDirection * 0.6f, lockedDirection, bulletSpeed,
                               data.AttackDamage, bulletLifetime);
                shotsLeft--;
                nextShotTime += shotInterval;
            }
            return shotsLeft <= 0;
        }
    }
}
