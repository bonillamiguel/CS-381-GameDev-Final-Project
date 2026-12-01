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
    ///   Charge:  red path line (stops at walls), then a fast charge along it that hurts on contact.
    ///   Turret:  red circle on the floor, then a turret (a RangedEnemy that can't move) appears there.
    ///   Radial:  phase 2 only. A red circle grows around the boss, then a ring of bullets in every direction.
    /// Phase 2 starts at phase2Threshold (50%) HP: short invincibility, red tint, faster telegraphs and cooldowns,
    /// and Radial joins the rotation.
    /// On death: removes its turrets, raises GameEvents.BossDefeated and RoomCleared for its room.
    /// </summary>
    public class AdamSmashedBoss : EnemyBase, IPhasedBoss
    {
        private enum Attack
        {
            Shotgun,
            Charge,
            Turret,
            Radial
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

        [Header("Phase 2")]
        [SerializeField, Range(0f, 1f)] private float phase2Threshold = 0.5f;
        [SerializeField, Range(0.1f, 1f)] private float phase2TelegraphMultiplier = 0.75f;
        [SerializeField, Range(0.1f, 1f)] private float phase2CooldownMultiplier = 0.7f;
        [SerializeField, Min(0f)] private float phaseChangeInvincibility = 1.2f;
        [SerializeField] private Color phase2Tint = new Color(1f, 0.45f, 0.35f);
        [SerializeField, Min(0f)] private float phaseChangeShake = 0.45f;

        [Header("Movement")]
        [Tooltip("Doesn't walk closer than this while chasing.")]
        [SerializeField, Min(0f)] private float keepDistance = 4f;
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
        private Vector2 turretSpot;

        public bool InPhase2 => phase2;
        public float Phase2Threshold => phase2Threshold;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < shotgunPellets; i++)
                fanLines.Add(CreateLineTelegraph($"Shotgun {i}"));
            chargeLine = CreateLineTelegraph("Charge");
            area = CreateAreaTelegraph("Area");
            bodySprite = GetComponentInChildren<SpriteRenderer>();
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
        }

        // ---------- Choosing ----------

        protected override bool WantsToAttack(float distance) => true; // always busy when off cooldown

        protected override Vector2 ChaseVelocity() =>
            DistanceToTarget > keepDistance ? DirectionToTarget * MoveSpeed : Vector2.zero;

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
                    chargeStart = Position;
                    chargeHit = false;
                    chargeBlocked = false;
                    chargeEndTime = Time.time + chargeDistance / Mathf.Max(0.1f, chargeSpeed) * 1.5f + 0.1f;
                    break;

                case Attack.Turret:
                    SpawnTurret(turretSpot);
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
            if (!chargeHit && DamagePlayerInRadius(Position, chargeHitRadius, data.AttackDamage * chargeDamageMultiplier, chargeKnockback))
                chargeHit = true;
            return chargeBlocked || Time.time >= chargeEndTime || Vector2.Distance(chargeStart, Position) >= chargeDistance;
        }

        protected override Vector2 AttackVelocity() =>
            current == Attack.Charge && !chargeBlocked ? aimDirection * chargeSpeed : Vector2.zero;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (CurrentState == State.Attack && current == Attack.Charge && !collision.collider.isTrigger &&
                collision.collider.GetComponentInParent<IDamageable>() == null)
                chargeBlocked = true;
        }

        // ---------- Phase 2 and death ----------

        private void HandleHealthChanged(float currentHp, float maxHp)
        {
            if (phase2 || Health.IsDead || maxHp <= 0f || currentHp / maxHp > phase2Threshold)
                return;
            phase2 = true;
            Interrupt();
            Health.SetInvincibleFor(phaseChangeInvincibility);
            if (bodySprite != null)
                bodySprite.color = phase2Tint;
            ScreenShake.Shake(phaseChangeShake, 0.4f);
        }

        protected override void OnDeath(DamageInfo killingBlow)
        {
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
