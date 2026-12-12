using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Level 1 boss, "Adam Smashed". An EnemyBase whose Telegraph/Attack picks one of these each time:
    ///   Shotgun: red fan of lines toward the player, then a spread of bullets along them.
    ///   Charge:  red path line (stops at walls), then a fast charge along it that hurts on contact. It charges
    ///            chargeCount times (3) in a row: between charges it stops, re-aims at the player with a shorter red
    ///            line (chargeRetargetTelegraph), then goes again. During the last charge it also shoots at the player
    ///            every finalChargeShotInterval.
    ///   Turret:  red circle on the floor, then a turret (a RangedEnemy that can't move) appears there.
    ///   Radial:  phase 2 only. A red circle grows around the boss, then a ring of bullets in every direction.
    ///   Mortar (S19): when the player keeps away (farther than mortarRange), or at any range in phase 2. A short wind-up,
    ///            then shells: red circles that follow the player and lock just before they land, one after another
    ///            (StrikeField: standing still is always hit, moving after the lock never is). Phase 2 adds more shells
    ///            and a barrage over random spots of the arena.
    /// Phase 2 starts at phase2Threshold (50%) HP: red tint, faster telegraphs and cooldowns, and Radial and the Mortar
    /// barrage join the rotation. It can't be skipped (S12, PhaseGate): hits stop at the threshold, and he is invulnerable while his
    /// phase-2 line plays and for phaseChangeInvincibility seconds after.
    /// On death: removes its turrets, raises GameEvents.BossDefeated and RoomCleared for its room.
    /// </summary>
    public class AdamSmashedBoss : EnemyBase, IPhasedBoss
    {
        private enum Attack
        {
            Shotgun,
            Charge,
            Turret,
            Radial,
            Mortar
        }

        [Header("Shotgun")]
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField, Min(1)] private int shotgunPellets = 7;
        [SerializeField, Range(0f, 180f)] private float shotgunSpread = 50f;
        [SerializeField, Min(0f)] private float shotgunBulletSpeed = 10f;
        [SerializeField, Min(0.1f)] private float shotgunTelegraph = 0.8f;
        [SerializeField, Min(0f)] private float shotgunLineLength = 9f;

        [Header("Charge")]
        [SerializeField, Min(0f)] private float chargeSpeed = 18f;
        [SerializeField, Min(0f)] private float chargeMaxDistance = 14f;
        [SerializeField, Min(0.1f)] private float chargeTelegraph = 0.9f;
        [SerializeField, Min(0.1f)] private float chargeWidth = 1.8f;
        [SerializeField, Min(0f)] private float chargeDamageMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float chargeKnockback = 10f;
        [Tooltip("Hit radius around the boss centre while charging (more than both colliders' radii).")]
        [SerializeField, Min(0.1f)] private float chargeHitRadius = 1.9f;
        [Tooltip("Charges in a row per Charge attack.")]
        [SerializeField, Min(1)] private int chargeCount = 3;
        [Tooltip("Red-line warning before each charge after the first (re-aims at the player for the first half).")]
        [SerializeField, Min(0.05f)] private float chargeRetargetTelegraph = 0.45f;
        [Tooltip("Shoots at the player during the last charge of the combo.")]
        [SerializeField] private bool shootDuringFinalCharge = true;
        [SerializeField, Min(0.03f)] private float finalChargeShotInterval = 0.12f;
        [SerializeField, Min(0f)] private float finalChargeShotSpeed = 9f;

        [Header("Turret")]
        [SerializeField] private GameObject turretPrefab;
        [SerializeField, Min(0)] private int maxTurrets = 2;
        [SerializeField, Min(0.1f)] private float turretTelegraph = 0.7f;
        [SerializeField] private Vector2 turretDistance = new Vector2(3f, 6f);

        [Header("Radial burst (phase 2)")]
        [SerializeField, Min(1)] private int radialBullets = 16;
        [SerializeField, Min(0f)] private float radialBulletSpeed = 7f;
        [SerializeField, Min(0.1f)] private float radialTelegraph = 1f;
        [SerializeField, Min(0f)] private float radialTelegraphRadius = 3f;

        [Header("Mortar (S19): punishes keeping away")]
        [Tooltip("Chosen (twice as likely) when the player is farther than this; in phase 2 at any range too.")]
        [SerializeField, Min(0f)] private float mortarRange = 7f;
        [SerializeField, Min(1)] private int mortarShells = 3;
        [SerializeField, Min(1)] private int phase2MortarShells = 4;
        [Tooltip("Phase 2: shells that also land at random spots of the arena (the barrage).")]
        [SerializeField, Min(0)] private int phase2ScatterShells = 6;
        [SerializeField, Min(0.1f)] private float mortarTelegraph = 0.6f;
        [Tooltip("Seconds from firing to the first shell landing.")]
        [SerializeField, Min(0.3f)] private float mortarDelay = 1.1f;
        [Tooltip("A shell's circle stops following the player this long before it lands.")]
        [SerializeField, Min(0.1f)] private float mortarLock = 0.45f;
        [Tooltip("Seconds between shells landing.")]
        [SerializeField, Min(0f)] private float mortarSpacing = 0.4f;
        [SerializeField, Min(0.3f)] private float mortarRadius = 1.4f;
        [SerializeField, Min(0f)] private float mortarDamageMultiplier = 1f;
        [SerializeField, Min(0f)] private float mortarKnockback = 6f;

        [Header("Phase 2")]
        [SerializeField, Range(0f, 1f)] private float phase2Threshold = 0.5f;
        [SerializeField, Range(0.1f, 1f)] private float phase2TelegraphMultiplier = 0.75f;
        [SerializeField, Range(0.1f, 1f)] private float phase2CooldownMultiplier = 0.7f;
        [Tooltip("S12: after the phase-2 line ends, still invulnerable this many seconds (the transition).")]
        [SerializeField, Min(0f)] private float phaseChangeInvincibility = 1.2f;
        [Tooltip("S12: real seconds to wait for the phase-2 line to start (invulnerable meanwhile) before the transition.")]
        [SerializeField, Min(0f)] private float phaseLineWait = 1f;
        [SerializeField] private Color phase2Tint = new Color(1f, 0.45f, 0.35f);
        [SerializeField, Min(0f)] private float phaseChangeShake = 0.45f;

        [Header("Movement")]
        [Tooltip("Doesn't walk closer than this while chasing.")]
        [SerializeField, Min(0f)] private float keepDistance = 4f;
        [Header("S19: Bloodhound's Shuffle")]
        [Tooltip("Real seconds he stays lost when the player hides (the upgrade's full hide is for other enemies).")]
        [SerializeField, Min(0f)] private float loseTrackSeconds = 0.3f;
        [SerializeField, Min(0f)] private float bulletLifetime = 3f;

        private Attack current;
        private Attack? last;
        private bool phase2;
        private readonly List<Telegraph> fanLines = new List<Telegraph>();
        private Telegraph chargeLine;
        private Telegraph area;
        private readonly List<GameObject> turrets = new List<GameObject>();
        private SpriteRenderer bodySprite;

        private Vector2 aimDirection = Vector2.right;
        private Vector2 chargeStart;
        private float chargeDistance;
        private float chargeEndTime;
        private bool chargeHit;
        private bool chargeBlocked;
        private int chargeIndex;          // 0-based charge in the current combo
        private bool chargeAiming;        // stopped between charges, showing the next path
        private float chargeAimStart, chargeAimEnd;
        private float nextChargeShot;
        private Vector2 turretSpot;
        private StrikeField shells;

        /// <summary>S19: the mortar's shells (smoke test, diagnostics).</summary>
        public StrikeField Shells => shells;

        private bool IsFinalCharge => chargeIndex >= chargeCount - 1;

        public bool InPhase2 => phase2;
        public float Phase2Threshold => phase2Threshold;
        /// <summary>S12: invulnerable through the phase-2 line and transition; hits before phase 2 stop at the threshold.</summary>
        public PhaseGate Gate => gate;
        public float PhaseTransitionSeconds => phaseChangeInvincibility;
        private PhaseGate gate;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < shotgunPellets; i++)
                fanLines.Add(CreateLineTelegraph($"Shotgun {i}"));
            chargeLine = CreateLineTelegraph("Charge");
            area = CreateAreaTelegraph("Area");
            bodySprite = GetComponentInChildren<SpriteRenderer>();
            gate = new PhaseGate(Health, () => phase2, () => phase2Threshold);
            shells = new StrikeField(() => CreateAreaTelegraph("Shell"),
                (at, radius, damage, knockback) => DamagePlayerInRadius(at, radius, damage, knockback, throughWalls: true),
                (at, radius) => ScreenShake.Shake(0.12f, 0.12f),
                () => HasTarget ? TargetPosition : (Vector2?)null, () => Time.time);
        }

        protected override float LoseTrackSeconds => loseTrackSeconds;

        protected override void Update()
        {
            base.Update();
            if (!Health.IsDead)
                shells.Update();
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

        // ---------- Choosing ----------

        protected override bool WantsToAttack(float distance) => true; // always busy when off cooldown

        /// <summary>Bosses keep the A* path (EnemyPathfinder), not the room's flow field.</summary>
        protected override bool UsesFlowField => false;

        protected override Vector2 ChaseVelocity() =>
            DistanceToTarget > keepDistance ? ChaseDirection * MoveSpeed : Vector2.zero;

        protected override float TelegraphDuration
        {
            get
            {
                float t;
                switch (current)
                {
                    case Attack.Shotgun: t = shotgunTelegraph; break;
                    case Attack.Charge: t = chargeTelegraph; break;
                    case Attack.Turret: t = turretTelegraph; break;
                    case Attack.Mortar: t = mortarTelegraph; break;
                    default: t = radialTelegraph; break;
                }
                return phase2 ? t * phase2TelegraphMultiplier : t;
            }
        }

        protected override float CooldownDuration => phase2 ? base.CooldownDuration * phase2CooldownMultiplier : base.CooldownDuration;

        private Attack ChooseAttack()
        {
            turrets.RemoveAll(t => t == null);
            var options = new List<Attack> { Attack.Shotgun, Attack.Charge };
            if (turretPrefab != null && turrets.Count < maxTurrets)
                options.Add(Attack.Turret);
            if (phase2)
            {
                options.Add(Attack.Radial);
                options.Add(Attack.Radial); // more likely once it's angry
            }
            // S19: keeping away (the skilled S18 playtest kited him) brings the mortar; phase 2 uses it at any range.
            bool far = HasTarget && DistanceToTarget > mortarRange;
            if (far || phase2)
                options.Add(Attack.Mortar);
            if (far)
                options.Add(Attack.Mortar);
            if (last.HasValue && options.Exists(a => a != last.Value))
                options.RemoveAll(a => a == last.Value); // never the same attack twice in a row
            return options[Random.Range(0, options.Count)];
        }

        // ---------- Telegraph ----------

        protected override void OnTelegraphStart()
        {
            current = ChooseAttack();
            last = current;
            aimDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;

            if (current == Attack.Charge)
            {
                chargeDistance = ChargeDistance(aimDirection);
            }
            else if (current == Attack.Turret)
            {
                turretSpot = FindTurretSpot();
            }
        }

        protected override void OnTelegraphUpdate(float progress)
        {
            switch (current)
            {
                case Attack.Shotgun:
                    if (progress < 0.6f && DirectionToTarget != Vector2.zero)
                        aimDirection = DirectionToTarget;
                    for (int i = 0; i < fanLines.Count; i++)
                    {
                        Vector2 dir = PelletDirection(i);
                        fanLines[i].Progress = progress;
                        fanLines[i].ShowLine(Position, Position + dir * shotgunLineLength, 0.1f);
                    }
                    break;

                case Attack.Charge:
                    if (progress < 0.5f && DirectionToTarget != Vector2.zero)
                    {
                        aimDirection = DirectionToTarget;
                        chargeDistance = ChargeDistance(aimDirection);
                    }
                    chargeLine.Progress = progress;
                    chargeLine.ShowLine(Position, Position + aimDirection * chargeDistance, chargeWidth);
                    break;

                case Attack.Turret:
                    area.Progress = progress;
                    area.ShowArea(turretSpot, Mathf.Lerp(0.3f, 0.9f, progress));
                    break;

                case Attack.Radial:
                    area.Progress = progress;
                    area.ShowArea(Position, radialTelegraphRadius * Mathf.Lerp(0.3f, 1f, progress));
                    break;

                case Attack.Mortar:
                    area.Progress = progress;
                    area.ShowArea(Position, Mathf.Lerp(0.4f, 1.2f, progress)); // the launcher winding up
                    break;
            }
        }

        protected override void OnTelegraphEnd()
        {
            foreach (Telegraph t in fanLines)
                t.Hide();
            chargeLine.Hide();
            area.Hide();
        }

        // ---------- Attack ----------

        protected override void OnAttackStart()
        {
            switch (current)
            {
                case Attack.Shotgun:
                    for (int i = 0; i < shotgunPellets; i++)
                    {
                        Vector2 dir = PelletDirection(i);
                        FireProjectile(bulletPrefab, Position + dir * 1.2f, dir, shotgunBulletSpeed, data.AttackDamage, bulletLifetime);
                    }
                    break;

                case Attack.Charge:
                    chargeIndex = 0;
                    BeginCharge();
                    break;

                case Attack.Turret:
                    SpawnTurret(turretSpot);
                    break;

                case Attack.Mortar:
                    FireMortar();
                    break;

                case Attack.Radial:
                    float offset = Random.Range(0f, 360f);
                    for (int i = 0; i < radialBullets; i++)
                    {
                        float angle = (offset + 360f * i / radialBullets) * Mathf.Deg2Rad;
                        var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        FireProjectile(bulletPrefab, Position + dir * 1.2f, dir, radialBulletSpeed, data.AttackDamage, bulletLifetime);
                    }
                    break;
            }
        }

        protected override bool AttackUpdate()
        {
            if (current != Attack.Charge)
                return true;

            if (chargeAiming)
            {
                // Between charges: stand, re-aim for the first half, show the next path, then go.
                float duration = Mathf.Max(0.01f, chargeAimEnd - chargeAimStart);
                float progress = Mathf.Clamp01((Time.time - chargeAimStart) / duration);
                if (progress < 0.5f && DirectionToTarget != Vector2.zero)
                {
                    aimDirection = DirectionToTarget;
                    chargeDistance = ChargeDistance(aimDirection);
                }
                chargeLine.Progress = progress;
                chargeLine.ShowLine(Position, Position + aimDirection * chargeDistance, chargeWidth);
                if (Time.time >= chargeAimEnd)
                {
                    chargeLine.Hide();
                    BeginCharge();
                }
                return false;
            }

            if (!chargeHit && DamagePlayerInRadius(Position, chargeHitRadius, data.AttackDamage * chargeDamageMultiplier, chargeKnockback))
                chargeHit = true;
            if (IsFinalCharge && shootDuringFinalCharge && HasTarget && Time.time >= nextChargeShot)
            {
                nextChargeShot = Time.time + finalChargeShotInterval;
                Vector2 dir = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;
                FireProjectile(bulletPrefab, Position + dir * 1.2f, dir, finalChargeShotSpeed, data.AttackDamage, bulletLifetime);
            }

            bool chargeOver = chargeBlocked || Time.time >= chargeEndTime || Vector2.Distance(chargeStart, Position) >= chargeDistance;
            if (!chargeOver)
                return false;
            chargeIndex++;
            if (chargeIndex >= chargeCount || !HasTarget)
                return true;
            chargeAiming = true;
            chargeAimStart = Time.time;
            chargeAimEnd = Time.time + (phase2 ? chargeRetargetTelegraph * phase2TelegraphMultiplier : chargeRetargetTelegraph);
            return false;
        }

        private void BeginCharge()
        {
            chargeAiming = false;
            chargeStart = Position;
            chargeHit = false; // every charge can hit once
            chargeBlocked = false;
            chargeEndTime = Time.time + chargeDistance / Mathf.Max(0.1f, chargeSpeed) * 1.5f + 0.1f;
            nextChargeShot = Time.time;
        }

        protected override void OnAttackEnd()
        {
            chargeAiming = false;
            chargeLine.Hide(); // e.g. interrupted by phase 2 between charges
        }

        protected override Vector2 AttackVelocity() =>
            current == Attack.Charge && !chargeBlocked && !chargeAiming ? aimDirection * chargeSpeed : Vector2.zero;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (CurrentState == State.Attack && current == Attack.Charge && !chargeAiming && !collision.collider.isTrigger &&
                collision.collider.GetComponentInParent<IDamageable>() == null)
                chargeBlocked = true;
        }

        // ---------- Phase 2 and death ----------

        private void HandleHealthChanged(float currentHp, float maxHp)
        {
            if (phase2 || Health.IsDead || maxHp <= 0f || currentHp <= 0f || !gate.AtThreshold(currentHp, maxHp))
                return;
            phase2 = true;
            Interrupt();
            StartCoroutine(gate.Begin(phaseLineWait, phaseChangeInvincibility));
            if (bodySprite != null)
                bodySprite.color = phase2Tint;
            ScreenShake.Shake(phaseChangeShake, 0.4f);
        }

        /// <summary>
        /// S19: shells at the player, one after another (each follows the player until mortarLock before it lands), and in
        /// phase 2 a barrage over random spots of the arena too.
        /// </summary>
        private void FireMortar()
        {
            if (!HasTarget)
                return;
            float damage = data.AttackDamage * mortarDamageMultiplier;
            int count = phase2 ? phase2MortarShells : mortarShells;
            for (int i = 0; i < count; i++)
            {
                float delay = mortarDelay + i * mortarSpacing;
                shells.Add(TargetPosition, mortarRadius, delay, damage, mortarKnockback, delay - mortarLock);
            }
            if (!phase2 || HomeRoom == null || !HomeRoom.TryGetComponent(out Game.Dungeon.Room room))
                return;
            Bounds b = room.WorldBounds;
            for (int i = 0; i < phase2ScatterShells; i++)
            {
                var spot = new Vector2(Random.Range(b.min.x + 2f, b.max.x - 2f), Random.Range(b.min.y + 2f, b.max.y - 2f));
                shells.Add(spot, mortarRadius, mortarDelay + Random.Range(0f, count * mortarSpacing), damage, mortarKnockback);
            }
        }

        protected override void OnDeath(DamageInfo killingBlow)
        {
            shells.Clear();
            foreach (GameObject turret in turrets)
                if (turret != null)
                    Destroy(turret);
            turrets.Clear();
            GameEvents.RaiseBossDefeated(gameObject);
            if (HomeRoom != null)
                GameEvents.RaiseRoomCleared(HomeRoom);
        }

        // ---------- Helpers ----------

        private Vector2 PelletDirection(int index)
        {
            float t = shotgunPellets > 1 ? (float)index / (shotgunPellets - 1) - 0.5f : 0f;
            return Quaternion.Euler(0f, 0f, t * shotgunSpread) * aimDirection;
        }

        /// <summary>How far a charge in that direction can go before a wall.</summary>
        private float ChargeDistance(Vector2 direction)
        {
            float radius = chargeWidth * 0.45f;
            float distance = chargeMaxDistance;
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(Position, radius, direction, chargeMaxDistance))
            {
                Collider2D col = hit.collider;
                if (col.isTrigger || col.transform.IsChildOf(transform) || col.GetComponentInParent<IDamageable>() != null)
                    continue;
                distance = Mathf.Min(distance, hit.distance);
            }
            return Mathf.Max(1f, distance);
        }

        private Vector2 FindTurretSpot()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 spot = Position + Random.insideUnitCircle.normalized * Random.Range(turretDistance.x, turretDistance.y);
                if (IsFree(spot, 0.6f) && (HomeRoom == null || InsideHomeRoom(spot, 2f)))
                    return spot;
            }
            return Position + Vector2.down * turretDistance.x;
        }

        private bool InsideHomeRoom(Vector2 point, float margin)
        {
            var room = HomeRoom.GetComponent<Game.Dungeon.Room>();
            if (room == null)
                return true;
            Bounds b = room.WorldBounds;
            b.Expand(-margin * 2f);
            return b.Contains(new Vector3(point.x, point.y, b.center.z));
        }

        private static bool IsFree(Vector2 point, float radius)
        {
            foreach (Collider2D col in Physics2D.OverlapCircleAll(point, radius))
                if (!col.isTrigger)
                    return false;
            return true;
        }

        private void SpawnTurret(Vector2 spot)
        {
            if (turretPrefab == null)
                return;
            Transform parent = HomeRoom != null ? HomeRoom.transform : null;
            GameObject turret = Instantiate(turretPrefab, spot, Quaternion.identity, parent);
            if (turret.TryGetComponent(out EnemyBase ai))
                ai.SetHomeRoom(HomeRoom);
            turrets.Add(turret);
        }
    }
}
