using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Shared enemy brain: a state machine Idle -> Chase -> Telegraph -> Attack -> Recover -> Chase.
    ///   Idle:      just spawned (spawnDelay) or no living player in aggro range.
    ///   Chase:     move with ChaseVelocity(); when the cooldown is over and WantsToAttack(), telegraph.
    ///   Telegraph: stand still while a red warning shows for TelegraphDuration (EnemyData.TelegraphTime).
    ///   Attack:    OnAttackStart(), then AttackUpdate() each frame until it returns true.
    ///   Recover:   stand still for recoverTime; the attack cooldown (EnemyData.AttackCooldown) starts.
    /// Stats come from EnemyData (max HP, speed, damage, range, knockback resistance).
    /// Getting hit knocks the enemy back (DamageInfo.Knockback x knockbackScale x (1 - resistance)) and
    /// raises GameEvents.EnemyDamaged; dying raises GameEvents.EnemyKilled and destroys the object.
    /// Touching the player deals EnemyData.ContactDamage.
    ///
    /// Subclasses (RangedEnemy, RusherEnemy, the bosses) override the virtual hooks below.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public enum State
        {
            Idle,
            Chase,
            Telegraph,
            Attack,
            Recover
        }

        [SerializeField] protected EnemyData data;

        [Header("Behaviour")]
        [Tooltip("Seconds the enemy stands still after spawning, so the player can react.")]
        [SerializeField, Min(0f)] private float spawnDelay = 0.6f;
        [Tooltip("Only chases a player closer than this.")]
        [SerializeField, Min(0f)] private float aggroRange = 30f;
        [SerializeField, Min(0f)] private float recoverTime = 0.5f;

        [Header("Getting hit")]
        [Tooltip("Knockback speed per point of DamageInfo.Knockback.")]
        [SerializeField, Min(0f)] private float knockbackScale = 2.5f;
        [SerializeField, Min(0.01f)] private float knockbackTime = 0.15f;
        [Tooltip("Seconds the body stays after death (for a death effect). 0 = removed at once.")]
        [SerializeField, Min(0f)] private float corpseTime = 0f;

        [Header("Contact damage")]
        [SerializeField, Min(0.05f)] private float contactInterval = 0.8f;
        [SerializeField, Min(0f)] private float contactKnockback = 4f;

        [Header("Pathfinding")]
        [Tooltip("When a wall is between the enemy and the player, walk around it (EnemyPathfinder) instead of into it.")]
        [SerializeField] private bool avoidWalls = true;
        [Tooltip("Seconds between checks for a wall in the way / new paths (the player keeps moving).")]
        [SerializeField, Min(0.05f)] private float pathRefreshInterval = 0.3f;
        [Tooltip("How close to a waypoint counts as reaching it.")]
        [SerializeField, Min(0.05f)] private float waypointReachedDistance = 0.35f;

        [Header("Telegraphs")]
        [Tooltip("1x1 square sprite for line telegraphs (aim lines, charge paths).")]
        [SerializeField] private Sprite telegraphLineSprite;
        [Tooltip("Circle sprite for area telegraphs.")]
        [SerializeField] private Sprite telegraphAreaSprite;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.1f, 0.1f, 0.55f);
        [SerializeField] private int telegraphSortingOrder = 3;

        protected Rigidbody2D Body { get; private set; }
        protected Health Health { get; private set; }
        protected Transform Target { get; private set; }

        public EnemyData Data => data;
        /// <summary>Colour of this enemy's telegraphs (the same red on every enemy; set from the ArtLibrary).</summary>
        public Color TelegraphColor => telegraphColor;
        public State CurrentState { get; private set; } = State.Idle;
        /// <summary>The room that spawned this enemy (set by the wave spawner). Can be null.</summary>
        public GameObject HomeRoom { get; private set; }

        private float stateTimer;
        private float cooldownTimer;
        private float knockbackTimer;
        private Vector2 knockbackVelocity;
        private float nextContactTime;
        private readonly List<Telegraph> telegraphs = new List<Telegraph>();
        private readonly List<Vector2> path = new List<Vector2>();
        private int pathIndex;
        private float nextPathCheck;
        private float bodyRadius = -1f; // measured on the first path check (colliders are placed by then)

        // ---------- Hooks for subclasses ----------

        /// <summary>True when the enemy wants to start an attack now (only asked in Chase, off cooldown).</summary>
        protected virtual bool WantsToAttack(float distance) => distance <= data.AttackRange;

        /// <summary>Velocity while chasing. Default: toward the target, around walls (ChaseDirection).</summary>
        protected virtual Vector2 ChaseVelocity() => ChaseDirection * MoveSpeed;

        protected virtual float TelegraphDuration => data.TelegraphTime;
        protected virtual void OnTelegraphStart() { }
        /// <summary>Every frame of the telegraph, progress 0..1.</summary>
        protected virtual void OnTelegraphUpdate(float progress) { }
        protected virtual void OnTelegraphEnd() { }

        protected abstract void OnAttackStart();
        /// <summary>Every frame of the attack. Return true when it is over. Default: instant attack.</summary>
        protected virtual bool AttackUpdate() => true;
        /// <summary>Velocity during the attack (e.g. a lunge). Default: stand still.</summary>
        protected virtual Vector2 AttackVelocity() => Vector2.zero;
        protected virtual void OnAttackEnd() { }

        protected virtual float RecoverDuration => recoverTime;
        protected virtual float CooldownDuration => data.AttackCooldown;
        protected virtual float MoveSpeed => data != null ? data.MoveSpeed : 0f;

        /// <summary>Called once when the enemy dies, before EnemyKilled is raised.</summary>
        protected virtual void OnDeath(DamageInfo killingBlow) { }

        // ---------- Unity ----------

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            Body.gravityScale = 0f;
            Body.freezeRotation = true;
            if (data == null)
                Debug.LogError($"{name} has no EnemyData.", this);
            else
                Health.SetMaxHealth(data.MaxHealth); // works whichever Awake runs first
        }

        /// <summary>Half the narrower side of the enemy's solid colliders: how much room it needs to pass a gap.</summary>
        private float MeasureBodyRadius()
        {
            bool any = false;
            Bounds b = default;
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
            {
                if (col.isTrigger)
                    continue;
                if (!any)
                    b = col.bounds;
                else
                    b.Encapsulate(col.bounds);
                any = true;
            }
            return any ? Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.y), 0.15f, 1.5f) : 0.4f;
        }

        protected virtual void OnEnable()
        {
            Health.Damaged += HandleDamaged;
            Health.Died += HandleDied;
        }

        protected virtual void OnDisable()
        {
            Health.Damaged -= HandleDamaged;
            Health.Died -= HandleDied;
        }

        protected virtual void Start()
        {
            Target = PlayerLocator.PlayerTransform;
            EnterState(State.Idle);
            stateTimer = spawnDelay;
        }

        protected virtual void OnDestroy()
        {
            foreach (Telegraph t in telegraphs)
                if (t != null)
                    Destroy(t.gameObject);
            telegraphs.Clear();
        }

        protected virtual void Update()
        {
            if (Health.IsDead || data == null)
                return;

            Target = PlayerLocator.PlayerTargetable ? PlayerLocator.PlayerTransform : null; // hidden = no target
            stateTimer -= Time.deltaTime;
            cooldownTimer -= Time.deltaTime;

            switch (CurrentState)
            {
                case State.Idle:
                    if (stateTimer <= 0f && HasTarget && DistanceToTarget <= aggroRange)
                        EnterState(State.Chase);
                    break;

                case State.Chase:
                    if (!HasTarget)
                        EnterState(State.Idle);
                    else if (cooldownTimer <= 0f && WantsToAttack(DistanceToTarget))
                        EnterState(State.Telegraph);
                    break;

                case State.Telegraph:
                {
                    float duration = Mathf.Max(0.01f, TelegraphDuration);
                    OnTelegraphUpdate(Mathf.Clamp01(1f - stateTimer / duration));
                    if (stateTimer <= 0f)
                        EnterState(State.Attack);
                    break;
                }

                case State.Attack:
                    if (AttackUpdate())
                        EnterState(State.Recover);
                    break;

                case State.Recover:
                    if (stateTimer <= 0f)
                        EnterState(HasTarget ? State.Chase : State.Idle);
                    break;
            }
        }

        protected virtual void FixedUpdate()
        {
            if (Health.IsDead)
            {
                Body.linearVelocity = Vector2.zero;
                return;
            }

            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.fixedDeltaTime;
                Body.linearVelocity = knockbackVelocity * Mathf.Clamp01(knockbackTimer / knockbackTime);
                return;
            }

            switch (CurrentState)
            {
                case State.Chase: Body.linearVelocity = HasTarget ? ChaseVelocity() : Vector2.zero; break;
                case State.Attack: Body.linearVelocity = AttackVelocity(); break;
                default: Body.linearVelocity = Vector2.zero; break;
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (Health.IsDead || data == null || data.ContactDamage <= 0f || Time.time < nextContactTime)
                return;
            var target = collision.collider.GetComponentInParent<IDamageable>();
            if (target == null || target.IsDead || target.Team != Team.Player)
                return;
            Vector2 dir = ((Vector2)collision.collider.transform.position - Body.position).normalized;
            if (target.TakeDamage(new DamageInfo(data.ContactDamage, Team.Enemy, gameObject, dir, contactKnockback)))
                nextContactTime = Time.time + contactInterval;
        }

        // ---------- State machine ----------

        protected void EnterState(State next)
        {
            State previous = CurrentState;
            if (previous == State.Telegraph && next != State.Telegraph)
                OnTelegraphEnd();
            if (previous == State.Attack && next != State.Attack)
                OnAttackEnd();

            CurrentState = next;
            switch (next)
            {
                case State.Telegraph:
                    stateTimer = TelegraphDuration;
                    OnTelegraphStart();
                    break;
                case State.Attack:
                    OnAttackStart();
                    break;
                case State.Recover:
                    stateTimer = RecoverDuration;
                    cooldownTimer = CooldownDuration;
                    break;
                default:
                    stateTimer = 0f;
                    break;
            }
        }

        /// <summary>Stops whatever the enemy is doing and goes back to Recover (e.g. a boss phase change).</summary>
        protected void Interrupt()
        {
            if (CurrentState == State.Telegraph || CurrentState == State.Attack)
                EnterState(State.Recover);
        }

        // ---------- Damage and death ----------

        private void HandleDamaged(DamageInfo info)
        {
            float resistance = data != null ? data.KnockbackResistance : 0f;
            float speed = info.Knockback * knockbackScale * (1f - resistance);
            if (speed > 0.01f && info.Direction.sqrMagnitude > 0.0001f)
            {
                knockbackVelocity = info.Direction.normalized * speed;
                knockbackTimer = knockbackTime;
            }
            GameEvents.RaiseEnemyDamaged(gameObject, info);
        }

        private void HandleDied(DamageInfo killingBlow)
        {
            foreach (Telegraph t in telegraphs)
                if (t != null)
                    t.Hide();
            Body.linearVelocity = Vector2.zero;
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
                col.enabled = false;

            OnDeath(killingBlow);
            GameEvents.RaiseEnemyKilled(gameObject, data);
            Destroy(gameObject, corpseTime);
        }

        // ---------- Helpers for subclasses ----------

        public void SetHomeRoom(GameObject room) => HomeRoom = room;

        protected bool HasTarget => Target != null;
        protected Vector2 Position => Body != null ? Body.position : (Vector2)transform.position;
        protected Vector2 TargetPosition => Target != null ? (Vector2)Target.position : Position;
        protected float DistanceToTarget => Vector2.Distance(Position, TargetPosition);
        protected Vector2 DirectionToTarget
        {
            get
            {
                Vector2 d = TargetPosition - Position;
                return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.zero;
            }
        }

        /// <summary>
        /// Which way to walk to reach the target: straight at it when nothing is in the way, otherwise along a path around
        /// the walls of the enemy's room (EnemyPathfinder), refreshed every pathRefreshInterval as the player moves.
        /// Falls back to straight at the target if there's no way through (e.g. the player is outside the room).
        /// </summary>
        protected Vector2 ChaseDirection
        {
            get
            {
                if (!avoidWalls || !HasTarget)
                    return DirectionToTarget;
                if (Time.time >= nextPathCheck)
                    RefreshPath();
                if (path.Count == 0)
                    return DirectionToTarget;
                while (pathIndex < path.Count - 1 && Vector2.Distance(Position, path[pathIndex]) <= waypointReachedDistance)
                    pathIndex++;
                Vector2 d = path[pathIndex] - Position;
                return d.sqrMagnitude > 0.0001f ? d.normalized : DirectionToTarget;
            }
        }

        private void RefreshPath()
        {
            nextPathCheck = Time.time + pathRefreshInterval;
            path.Clear();
            pathIndex = 0;
            if (bodyRadius < 0f)
                bodyRadius = MeasureBodyRadius();
            // A little wider than the body, so the enemy doesn't scrape along a wall it could just touch.
            float radius = bodyRadius * 1.05f;
            if (EnemyPathfinder.PathClear(Position, TargetPosition, radius, transform, Target))
                return;

            Bounds area;
            int key = 0;
            if (HomeRoom != null && HomeRoom.TryGetComponent(out Game.Dungeon.Room room))
            {
                area = room.WorldBounds;
                area.Encapsulate(Position); // a knocked-back enemy can end up in a doorway
                key = room.GetHashCode(); // one per room object (GetInstanceID is obsolete in Unity 6.6)
            }
            else
            {
                area = new Bounds(Position, Vector3.zero);
                area.Encapsulate(TargetPosition);
                area.Expand(8f);
            }
            EnemyPathfinder.FindPath(Position, TargetPosition, bodyRadius, area, key, path, transform, Target);
        }

        /// <summary>True if no wall (solid collider that can't be damaged) is between this enemy and the target.</summary>
        protected bool HasLineOfSight()
        {
            return HasTarget && LineOfSight.Clear(Position, TargetPosition, transform, Target);
        }

        /// <summary>A red line telegraph owned (and destroyed) by this enemy.</summary>
        protected Telegraph CreateLineTelegraph(string label = "Telegraph") =>
            Track(Telegraph.Create($"{name} {label}", telegraphLineSprite, telegraphColor, telegraphSortingOrder));

        /// <summary>A red area telegraph owned (and destroyed) by this enemy.</summary>
        protected Telegraph CreateAreaTelegraph(string label = "Telegraph") =>
            Track(Telegraph.Create($"{name} {label}", telegraphAreaSprite, telegraphColor, telegraphSortingOrder));

        private Telegraph Track(Telegraph telegraph)
        {
            telegraphs.Add(telegraph);
            return telegraph;
        }

        /// <summary>
        /// Deals damage to the player if they are within radius of the point and no wall is between the point and
        /// the player (LineOfSight). Explosions pass throughWalls = true.
        /// </summary>
        protected bool DamagePlayerInRadius(Vector2 center, float radius, float damage, float knockback, bool throughWalls = false)
        {
            if (!HasTarget || Vector2.Distance(center, TargetPosition) > radius)
                return false;
            if (!throughWalls && !LineOfSight.Clear(center, TargetPosition, transform, Target))
                return false;
            var target = Target.GetComponentInParent<IDamageable>();
            if (target == null)
                return false;
            Vector2 dir = (TargetPosition - center).sqrMagnitude > 0.0001f ? (TargetPosition - center).normalized : DirectionToTarget;
            return target.TakeDamage(new DamageInfo(damage, Team.Enemy, gameObject, dir, knockback));
        }

        /// <summary>Fires a pooled projectile of this enemy's team.</summary>
        protected void FireProjectile(Projectile prefab, Vector2 from, Vector2 direction, float speed, float damage,
                                      float lifetime, float knockback = 2f)
        {
            if (prefab == null)
                return;
            Projectile shot = ProjectilePool.Spawn(prefab, from);
            var hit = new DamageInfo(damage, Team.Enemy, gameObject, direction, knockback);
            shot.Launch(hit, direction.normalized * speed, lifetime);
        }

        protected virtual void OnDrawGizmosSelected()
        {
            if (data == null)
                return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.AttackRange);
            if (data.PreferredDistance > 0f)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, data.PreferredDistance);
            }
        }
    }
}
