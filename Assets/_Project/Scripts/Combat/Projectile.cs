using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A bullet. Get one from ProjectilePool.Spawn, then call Launch with the hit to deal, its velocity
    /// and lifetime. Damages the first IDamageable of another team it touches (or, with Pierce above 0, that
    /// many more, each one once: waves, piercing shots); stops on solid (non-trigger) colliders such as walls;
    /// passes through its own team and through other triggers.
    /// SetHoming(strength) after Launch makes it curve toward the nearest enemy of another team
    /// (the player's ProjectileHoming stat, e.g. the Smart-ish Link upgrade).
    /// Player-team shots run on PlayerClock: in slow motion they keep their full speed and range (enemy shots slow down).
    /// When it is used up or its lifetime ends it goes back to the pool (or is destroyed if it was
    /// Instantiated directly).
    /// Prefab needs: Rigidbody2D (Dynamic, Gravity Scale 0) and a Collider2D with Is Trigger on.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        [Tooltip("Turn the sprite to face the direction of travel.")]
        [SerializeField] private bool rotateToVelocity = true;
        [Header("Homing (only when SetHoming gives it a strength above 0)")]
        [Tooltip("Degrees per second it can turn at homing strength 1.")]
        [SerializeField, Min(0f)] private float homingTurnSpeed = 360f;
        [SerializeField, Min(0f)] private float homingRadius = 7f;
        [SerializeField, Min(0.02f)] private float homingRetargetInterval = 0.15f;
        [Tooltip("How many targets it can pass through after the first (0 = stops at the first one it hits).")]
        [SerializeField, Min(0)] private int pierce = 0;

        private Rigidbody2D body;
        private TrailRenderer trail;
        private DamageInfo hit;
        private bool launched;
        private bool spent;
        private float lifeLeft;
        private float baseSpeed;
        private float appliedScale = 1f;
        private Projectile prefab; // set when the pool made this instance
        private readonly System.Collections.Generic.HashSet<IDamageable> hitTargets = new System.Collections.Generic.HashSet<IDamageable>();
        private int hitsLeft;
        private float homing;
        private Transform homingTarget;
        private float nextRetarget;

        /// <summary>
        /// After every Launch (S12): for visual listeners only (LevelLighting restyles enemy shots per level). Not a gameplay
        /// hook: the shot is already flying.
        /// </summary>
        public static event System.Action<Projectile> Launched;

        /// <summary>The team whose bullet this is (from the last Launch).</summary>
        public Team Team => hit.SourceTeam;

        /// <summary>How fast this shot's time runs: PlayerClock's for the player's shots, else game time.</summary>
        private float ClockScale => hit.SourceTeam == Team.Player || onPlayerClock ? PlayerClock.Multiplier : 1f;
        private bool onPlayerClock;

        /// <summary>
        /// S19 item 3: this enemy shot runs on PlayerClock too (ASSIST after copying a slow-time upgrade: slow motion
        /// doesn't slow its bullets). Call after Launch; the next Launch resets it.
        /// </summary>
        public void UsePlayerClock()
        {
            onPlayerClock = true;
            appliedScale = ClockScale;
            body.linearVelocity = hit.Direction * baseSpeed * appliedScale;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            trail = GetComponent<TrailRenderer>();
        }

        internal void SetPrefab(Projectile source) => prefab = source;

        /// <summary>Starts the projectile. hit.Direction is overwritten with the travel direction.</summary>
        public void Launch(DamageInfo damage, Vector2 velocity, float lifetime)
        {
            hit = damage;
            hit.Direction = velocity.sqrMagnitude > 0f ? velocity.normalized : Vector2.right;
            baseSpeed = velocity.magnitude;
            onPlayerClock = false;
            appliedScale = ClockScale;
            body.linearVelocity = velocity * appliedScale;
            if (rotateToVelocity)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(hit.Direction.y, hit.Direction.x) * Mathf.Rad2Deg);
            if (trail != null)
                trail.Clear();
            launched = true;
            spent = false;
            lifeLeft = Mathf.Max(0.01f, lifetime);
            hitTargets.Clear();
            hitsLeft = pierce + 1;
            homing = 0f;
            homingTarget = null;
            Launched?.Invoke(this);
        }

        /// <summary>Makes the shot curve toward the nearest enemy (0 = straight, 1 = strong). Call after Launch.</summary>
        public void SetHoming(float strength)
        {
            homing = Mathf.Max(0f, strength);
            nextRetarget = 0f;
        }

        private void FixedUpdate()
        {
            if (!launched || spent)
                return;
            float scale = ClockScale;
            if (homing > 0f)
                Steer(scale);
            else if (Mathf.Approximately(scale, appliedScale))
                return;
            // Slow motion started or ended (player shots), or the shot turned: set the velocity again.
            appliedScale = scale;
            body.linearVelocity = hit.Direction * baseSpeed * scale;
        }

        private void Steer(float clockScale)
        {
            if (Time.time >= nextRetarget)
            {
                nextRetarget = Time.time + homingRetargetInterval;
                homingTarget = FindHomingTarget();
            }
            if (homingTarget == null)
                return;
            Vector2 to = (Vector2)homingTarget.position - body.position;
            if (to.sqrMagnitude < 0.0001f)
                return;
            float current = Mathf.Atan2(hit.Direction.y, hit.Direction.x) * Mathf.Rad2Deg;
            float wanted = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            float step = homingTurnSpeed * homing * Time.fixedDeltaTime * clockScale;
            float angle = Mathf.MoveTowardsAngle(current, wanted, step) * Mathf.Deg2Rad;
            hit.Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (rotateToVelocity)
                transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
        }

        private Transform FindHomingTarget()
        {
            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (Collider2D col in Physics2D.OverlapCircleAll(body.position, homingRadius))
            {
                var target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target.Team == hit.SourceTeam || hitTargets.Contains(target))
                    continue;
                if (hit.Source != null && col.transform.IsChildOf(hit.Source.transform))
                    continue;
                float d = ((Vector2)col.transform.position - body.position).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = col.transform;
                }
            }
            return best;
        }

        private void Update()
        {
            if (!launched || spent)
                return;
            lifeLeft -= Time.deltaTime * ClockScale;
            if (lifeLeft <= 0f)
                Spend();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!launched || spent)
                return;
            if (hit.Source != null && other.transform.IsChildOf(hit.Source.transform))
                return; // never hit the shooter

            var target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                if (target.IsDead)
                    return;
                if (target.Team == hit.SourceTeam && hit.SourceTeam != Team.Neutral)
                    return; // fly through allies
                if (!hitTargets.Add(target))
                    return; // a piercing shot already hit this one (it has several colliders)
                target.TakeDamage(hit); // false when invincible: the shot is still used up
                hitsLeft--;
                if (hitsLeft <= 0)
                    Spend();
                return;
            }

            if (!other.isTrigger)
                Spend(); // wall or other solid
        }

        private void Spend()
        {
            spent = true;
            launched = false;
            body.linearVelocity = Vector2.zero;
            ProjectilePool.Release(this, prefab);
        }
    }
}
