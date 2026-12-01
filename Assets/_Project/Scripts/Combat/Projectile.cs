using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A bullet. Get one from ProjectilePool.Spawn, then call Launch with the hit to deal, its velocity
    /// and lifetime. Damages the first IDamageable of another team it touches (or, with Pierce above 0, that
    /// many more, each one once: waves, piercing shots); stops on solid (non-trigger) colliders such as walls;
    /// passes through its own team and through other triggers.
    /// When it is used up or its lifetime ends it goes back to the pool (or is destroyed if it was
    /// Instantiated directly).
    /// Prefab needs: Rigidbody2D (Dynamic, Gravity Scale 0) and a Collider2D with Is Trigger on.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        [Tooltip("Turn the sprite to face the direction of travel.")]
        [SerializeField] private bool rotateToVelocity = true;
        [Tooltip("How many targets it can pass through after the first (0 = stops at the first one it hits).")]
        [SerializeField, Min(0)] private int pierce = 0;

        private Rigidbody2D body;
        private TrailRenderer trail;
        private DamageInfo hit;
        private bool launched;
        private bool spent;
        private float lifeLeft;
        private Projectile prefab; // set when the pool made this instance
        private readonly System.Collections.Generic.HashSet<IDamageable> hitTargets = new System.Collections.Generic.HashSet<IDamageable>();
        private int hitsLeft;

        /// <summary>The team whose bullet this is (from the last Launch).</summary>
        public Team Team => hit.SourceTeam;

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
            body.linearVelocity = velocity;
            if (rotateToVelocity)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(hit.Direction.y, hit.Direction.x) * Mathf.Rad2Deg);
            if (trail != null)
                trail.Clear();
            launched = true;
            spent = false;
            lifeLeft = Mathf.Max(0.01f, lifetime);
            hitTargets.Clear();
            hitsLeft = pierce + 1;
        }

        private void Update()
        {
            if (!launched || spent)
                return;
            lifeLeft -= Time.deltaTime;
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
