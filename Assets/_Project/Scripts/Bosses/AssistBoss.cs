using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The final boss, ASSIST (Level 3). Picks one of these each time it is off cooldown (never the same twice in
    /// a row):
    ///   Predictive shots: a red aim line points at where the player is GOING (position + velocity x the bullet's
    ///                     flight time x leadFactor), follows them for most of the telegraph, then locks; then a
    ///                     volley of bullets along it. Changing direction after the lock beats it.
    ///   Partition walls:  red bars show where walls will go (a line across the arena with one gap, never through
    ///                     the player or ASSIST); then solid walls appear for wallDuration and close that part of the
    ///                     arena off (they block bullets both ways). Phase 2: two lines at once (a cross). One set
    ///                     at a time.
    ///   Token ring:       a red circle grows around it, then a ring of bullets with a gap aimed at the player
    ///                     (the gap is the safe spot).
    /// Phase 2 (BossBase) at 50% HP: it reads RunStats and copies up to copyCount of the player's upgrades,
    /// turning their stat changes into its own buffs (damage, crits, speed, attack rate, HP...), switches to the
    /// player's bullet look, and raises GameEvents.BossCopiedUpgrades (the HUD shows which ones).
    /// Death: walls vanish, BossDefeated + RoomCleared (BossBase); on Level 3 that ends the run as a win.
    /// </summary>
    public class AssistBoss : BossBase
    {
        private enum Attack
        {
            Predictive,
            Walls,
            TokenRing,
            Spiral,     // suspicion tier 1+: a rotating stream of bullets
            Fan,        // suspicion tier 2+: a wide fan aimed at the player
            DoubleRing  // suspicion tier 3+: two offset rings, each with a gap
        }

        [Header("Predictive shots")]
        [SerializeField] private Projectile bulletPrefab;
        [Tooltip("Used after copying the player in phase 2 (looks like the player's own bullets).")]
        [SerializeField] private Projectile copiedBulletPrefab;
        [SerializeField, Min(0.1f)] private float predictiveTelegraph = 0.9f;
        [SerializeField, Range(0f, 1f)] private float predictiveTrackFraction = 0.75f;
        [SerializeField, Min(0.1f)] private float bulletSpeed = 13f;
        [Tooltip("1 = aims exactly where the player will be if they keep moving the same way.")]
        [SerializeField, Range(0f, 1.5f)] private float leadFactor = 1f;
        [SerializeField, Min(1)] private int volleyShots = 3;
        [SerializeField, Min(0f)] private float volleyInterval = 0.12f;
        [SerializeField, Range(0f, 30f)] private float volleySpread = 5f;
        [SerializeField, Min(0.1f)] private float aimLineLength = 14f;

        [Header("Partition walls")]
        [SerializeField, Min(0.1f)] private float wallTelegraph = 1.2f;
        [SerializeField, Min(0.5f)] private float wallDuration = 6f;
        [SerializeField, Min(0.2f)] private float wallThickness = 0.8f;
        [Tooltip("Width of the opening left in each wall.")]
        [SerializeField, Min(1f)] private float wallGap = 3.2f;
        [Tooltip("A wall never goes closer than this to the player or to ASSIST when it is chosen.")]
        [SerializeField, Min(0f)] private float wallClearance = 1.8f;
        [SerializeField] private Sprite wallSprite;
        [SerializeField] private Color wallColor = new Color(0.25f, 0.6f, 1f, 0.95f);
        [SerializeField] private int wallSortingOrder = 2;

        [Header("Token ring")]
        [SerializeField, Min(0.1f)] private float ringTelegraph = 0.9f;
        [SerializeField, Min(0.1f)] private float ringTelegraphRadius = 2.8f;
        [SerializeField, Min(4)] private int ringBullets = 22;
        [Tooltip("Degrees left open around the direction of the player.")]
        [SerializeField, Range(0f, 120f)] private float ringGap = 40f;
        [SerializeField, Min(0.1f)] private float ringBulletSpeed = 7f;

        [Header("Phase 2: copy the player's upgrades")]
        [SerializeField, Min(0)] private int copyCount = 3;
        [Tooltip("Boss HP healed per point of max HP an upgrade gives the player.")]
        [SerializeField, Min(0f)] private float healPerMaxHp = 4f;
        [SerializeField, Min(0f)] private float bulletLifetime = 3f;

        [Header("Suspicion (#36): one extra pattern per tier reached")]
        [SerializeField, Min(0)] private int patternsPerTier = 1;
        [SerializeField, Min(1)] private int spiralShots = 20;
        [SerializeField, Min(0.01f)] private float spiralInterval = 0.06f;
        [SerializeField] private float spiralTurn = 26f;
        [SerializeField, Min(1)] private int fanShots = 7;
        [SerializeField, Range(5f, 120f)] private float fanSpread = 60f;
        [SerializeField, Range(0.2f, 1f)] private float secondRingSpeed = 0.7f;

        private Attack current;
        private Attack? last;
        private Vector2 aimDirection = Vector2.down;
        private int shotsLeft;
        private float nextShotTime;
        private float spiralAngle;

        /// <summary>Extra attack patterns unlocked by the run's suspicion tier (Spiral, Fan, DoubleRing in that order).</summary>
        public int ExtraPatterns => Mathf.Clamp(SuspicionTracker.CurrentTier * patternsPerTier, 0, 3);

        private Telegraph aimLine;
        private Telegraph area;
        private readonly List<Telegraph> wallLines = new List<Telegraph>();
        private readonly List<(Vector2 from, Vector2 to)> plannedWalls = new List<(Vector2, Vector2)>();
        private readonly List<ArenaWall> walls = new List<ArenaWall>();

        // Buffs copied from the player in phase 2.
        private float damageMultiplier = 1f;
        private float critChance;
        private float speedMultiplier = 1f;
        private float cooldownMultiplier = 1f;
        private readonly List<UpgradeData> copied = new List<UpgradeData>();

        public IReadOnlyList<UpgradeData> CopiedUpgrades => copied;
        public bool WallsUp
        {
            get
            {
                walls.RemoveAll(w => w == null);
                return walls.Count > 0;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            aimLine = CreateLineTelegraph("Aim");
            area = CreateAreaTelegraph("Ring");
            for (int i = 0; i < 4; i++)
                wallLines.Add(CreateLineTelegraph($"Wall {i}"));
        }

        protected override float MoveSpeed => base.MoveSpeed * speedMultiplier;
        protected override float CooldownDuration => base.CooldownDuration * cooldownMultiplier;

        protected override float TelegraphDuration
        {
            get
            {
                switch (current)
                {
                    case Attack.Predictive: return PhaseTelegraph(predictiveTelegraph);
                    case Attack.Walls: return PhaseTelegraph(wallTelegraph);
                    default: return PhaseTelegraph(ringTelegraph);
                }
            }
        }

        private Attack ChooseAttack()
        {
            var options = new List<Attack> { Attack.Predictive, Attack.Predictive, Attack.TokenRing };
            if (!WallsUp)
                options.Add(Attack.Walls);
            if (ExtraPatterns >= 1) options.Add(Attack.Spiral);
            if (ExtraPatterns >= 2) options.Add(Attack.Fan);
            if (ExtraPatterns >= 3) options.Add(Attack.DoubleRing);
            return PickDifferent(options, last);
        }

        // ---------- Telegraph ----------

        protected override void OnTelegraphStart()
        {
            current = ChooseAttack();
            last = current;
            aimDirection = PredictedDirection();
            if (current == Attack.Walls)
                PlanWalls();
        }

        protected override void OnTelegraphUpdate(float progress)
        {
            switch (current)
            {
                case Attack.Predictive:
                    if (progress < predictiveTrackFraction)
                        aimDirection = PredictedDirection();
                    aimLine.Progress = progress;
                    aimLine.ShowLine(Position, Position + aimDirection * aimLineLength, 0.12f);
                    break;

                case Attack.Walls:
                    for (int i = 0; i < plannedWalls.Count && i < wallLines.Count; i++)
                    {
                        wallLines[i].Progress = progress;
                        wallLines[i].ShowLine(plannedWalls[i].from, plannedWalls[i].to, wallThickness);
                    }
                    break;

                case Attack.TokenRing:
                case Attack.Spiral:
                case Attack.DoubleRing:
                    aimDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;
                    area.Progress = progress;
                    area.ShowArea(Position, ringTelegraphRadius * Mathf.Lerp(0.3f, 1f, progress));
                    break;

                case Attack.Fan:
                    aimDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;
                    aimLine.Progress = progress;
                    aimLine.ShowLine(Position, Position + aimDirection * aimLineLength, 0.12f);
                    break;
            }
        }

        protected override void OnTelegraphEnd()
        {
            aimLine.Hide();
            area.Hide();
            foreach (Telegraph t in wallLines)
                t.Hide();
        }

        // ---------- Attack ----------

        protected override void OnAttackStart()
        {
            switch (current)
            {
                case Attack.Predictive:
                    shotsLeft = volleyShots;
                    nextShotTime = Time.time;
                    break;

                case Attack.Walls:
                    foreach ((Vector2 from, Vector2 to) in plannedWalls)
                        walls.Add(ArenaWall.Create(from, to, wallThickness, wallSprite, wallColor, wallSortingOrder,
                                                   wallDuration, Target));
                    plannedWalls.Clear();
                    break;

                case Attack.TokenRing:
                {
                    float baseAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                    for (int i = 0; i < ringBullets; i++)
                    {
                        float angle = baseAngle + 360f * i / ringBullets;
                        if (Mathf.Abs(Mathf.DeltaAngle(angle, baseAngle)) < ringGap * 0.5f)
                            continue; // the safe gap, aimed at the player
                        var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                        Shoot(dir, ringBulletSpeed);
                    }
                    break;
                }

                case Attack.Spiral:
                    shotsLeft = spiralShots;
                    nextShotTime = Time.time;
                    spiralAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                    break;

                case Attack.Fan:
                    for (int i = 0; i < fanShots; i++)
                    {
                        float spread = fanShots > 1 ? Mathf.Lerp(-fanSpread * 0.5f, fanSpread * 0.5f, (float)i / (fanShots - 1)) : 0f;
                        Shoot(Quaternion.Euler(0f, 0f, spread) * aimDirection, bulletSpeed * 0.8f);
                    }
                    break;

                case Attack.DoubleRing:
                {
                    float baseAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                    for (int ring = 0; ring < 2; ring++)
                    {
                        float offset = ring * 180f / ringBullets;
                        for (int i = 0; i < ringBullets; i++)
                        {
                            float angle = baseAngle + offset + 360f * i / ringBullets;
                            if (Mathf.Abs(Mathf.DeltaAngle(angle, baseAngle + ring * 90f)) < ringGap * 0.5f)
                                continue; // each ring keeps a gap
                            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                            Shoot(dir, ringBulletSpeed * (ring == 0 ? 1f : secondRingSpeed));
                        }
                    }
                    break;
                }
            }
        }

        protected override bool AttackUpdate()
        {
            if (current == Attack.Spiral)
            {
                while (shotsLeft > 0 && Time.time >= nextShotTime)
                {
                    spiralAngle += spiralTurn;
                    var dir = new Vector2(Mathf.Cos(spiralAngle * Mathf.Deg2Rad), Mathf.Sin(spiralAngle * Mathf.Deg2Rad));
                    Shoot(dir, ringBulletSpeed);
                    shotsLeft--;
                    nextShotTime += spiralInterval;
                }
                return shotsLeft <= 0;
            }
            if (current != Attack.Predictive)
                return true;
            while (shotsLeft > 0 && Time.time >= nextShotTime)
            {
                float spread = volleyShots > 1 ? Mathf.Lerp(-volleySpread, volleySpread, (float)(volleyShots - shotsLeft) / (volleyShots - 1)) : 0f;
                Shoot(Quaternion.Euler(0f, 0f, spread) * aimDirection, bulletSpeed);
                shotsLeft--;
                nextShotTime += volleyInterval;
            }
            return shotsLeft <= 0;
        }

        private void Shoot(Vector2 direction, float speed)
        {
            Projectile prefab = copied.Count > 0 && copiedBulletPrefab != null ? copiedBulletPrefab : bulletPrefab;
            float damage = data.AttackDamage * damageMultiplier;
            if (critChance > 0f && Random.value < critChance)
                damage *= 2f;
            FireProjectile(prefab, Position + direction * 1.5f, direction, speed, damage, bulletLifetime);
        }

        /// <summary>Toward where the player will be when a bullet gets there, if they keep moving the same way.</summary>
        private Vector2 PredictedDirection()
        {
            if (!HasTarget)
                return aimDirection;
            Vector2 target = TargetPosition;
            Vector2 velocity = Target.TryGetComponent(out Rigidbody2D body) ? body.linearVelocity : Vector2.zero;
            float flightTime = Vector2.Distance(Position, target) / Mathf.Max(0.1f, bulletSpeed);
            Vector2 predicted = target + velocity * flightTime * leadFactor;
            Vector2 dir = predicted - Position;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : aimDirection;
        }

        // ---------- Walls ----------

        private void PlanWalls()
        {
            plannedWalls.Clear();
            int count = InPhase2 ? 2 : 1;
            bool vertical = Random.value < 0.5f;
            for (int i = 0; i < count; i++)
            {
                if (TryPlanLine(i == 0 ? vertical : !vertical))
                    continue;
                TryPlanLine(i == 0 ? !vertical : vertical); // the other way round fits better
            }
        }

        /// <summary>A line across the arena (vertical or horizontal) with one gap, not through the player or ASSIST.</summary>
        private bool TryPlanLine(bool vertical)
        {
            Bounds b = ArenaBounds();
            float inner = 1f; // the room's own wall is one tile thick
            float minAcross = (vertical ? b.min.x : b.min.y) + inner + 3f;
            float maxAcross = (vertical ? b.max.x : b.max.y) - inner - 3f;
            float alongMin = (vertical ? b.min.y : b.min.x) + inner;
            float alongMax = (vertical ? b.max.y : b.max.x) - inner;
            if (maxAcross <= minAcross)
                return false;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                float across = Random.Range(minAcross, maxAcross);
                float playerAcross = vertical ? TargetPosition.x : TargetPosition.y;
                float bossAcross = vertical ? Position.x : Position.y;
                if (Mathf.Abs(across - playerAcross) < wallClearance || Mathf.Abs(across - bossAcross) < wallClearance + 1f)
                    continue;
                if (plannedWalls.Count > 0 && IsParallelAndClose(vertical, across))
                    continue;

                float gapCenter = Random.Range(alongMin + wallGap, alongMax - wallGap);
                float gapLow = gapCenter - wallGap * 0.5f, gapHigh = gapCenter + wallGap * 0.5f;
                AddSegment(vertical, across, alongMin, gapLow);
                AddSegment(vertical, across, gapHigh, alongMax);
                return true;
            }
            return false;
        }

        private bool IsParallelAndClose(bool vertical, float across)
        {
            foreach ((Vector2 from, Vector2 to) in plannedWalls)
            {
                bool otherVertical = Mathf.Approximately(from.x, to.x);
                if (otherVertical == vertical && Mathf.Abs((vertical ? from.x : from.y) - across) < 4f)
                    return true;
            }
            return false;
        }

        private void AddSegment(bool vertical, float across, float from, float to)
        {
            if (to - from < 0.5f)
                return;
            plannedWalls.Add(vertical
                ? (new Vector2(across, from), new Vector2(across, to))
                : (new Vector2(from, across), new Vector2(to, across)));
        }

        // ---------- Phase 2: copy the player ----------

        protected override void OnPhase2Started()
        {
            var pool = new List<UpgradeData>();
            foreach (UpgradeData u in RunStats.Current.Upgrades)
                if (u != null && !pool.Contains(u))
                    pool.Add(u);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            copied.Clear();
            for (int i = 0; i < pool.Count && copied.Count < copyCount; i++)
            {
                copied.Add(pool[i]);
                foreach (StatModifier m in pool[i].Modifiers)
                    ApplyCopied(m);
            }
            Debug.Log($"[AssistBoss] Copied {copied.Count} upgrades: {string.Join(", ", copied.ConvertAll(u => u.DisplayName))} " +
                      $"(damage x{damageMultiplier:0.00}, crit {critChance:P0}, speed x{speedMultiplier:0.00}, cooldown x{cooldownMultiplier:0.00}).", this);
            GameEvents.RaiseBossCopiedUpgrades(gameObject, copied);
        }

        /// <summary>Turns one of the player's stat changes into the boss's own version of it.</summary>
        private void ApplyCopied(StatModifier m)
        {
            // Flat damage bonuses don't exist for the player, so every value is read as a fraction (0.3 = +30%).
            float v = m.value;
            switch (m.stat)
            {
                case StatType.Damage:
                case StatType.MeleeDamage:
                case StatType.RangedDamage:
                case StatType.SpecialDamage:
                case StatType.Knockback:
                case StatType.ProjectileHoming:
                    damageMultiplier += Mathf.Abs(v) * (m.stat == StatType.Knockback || m.stat == StatType.ProjectileHoming ? 0.5f : 1f);
                    break;
                case StatType.CritChance:
                    critChance += v;
                    break;
                case StatType.CritMultiplier:
                    damageMultiplier += v * 0.2f;
                    break;
                case StatType.MoveSpeed:
                case StatType.DashDistance:
                case StatType.DashCharges:
                    speedMultiplier += m.type == ModifierType.Flat ? 0.15f : v;
                    break;
                case StatType.FireRate:
                    cooldownMultiplier /= 1f + Mathf.Max(0f, v);
                    break;
                case StatType.ReloadTime:
                case StatType.DashCooldown:
                    cooldownMultiplier *= Mathf.Clamp(1f + v, 0.5f, 1f);
                    break;
                case StatType.MaxHealth:
                case StatType.HealCharges:
                    Health.Heal(m.stat == StatType.MaxHealth ? v * healPerMaxHp : Health.Max * 0.1f * v);
                    break;
            }
        }

        protected override void OnBossDeath()
        {
            foreach (ArenaWall wall in walls)
                if (wall != null)
                    Destroy(wall.gameObject);
            walls.Clear();
        }
    }
}
