using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Meta;
using Game.Upgrades;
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
    ///   Token ring:       a red circle grows around it, then a ring of bullets with a gap (the safe spot). S19: the
    ///                     gap is never where the player stands (ringGapOffset away from them): standing still is hit.
    /// S19 (the S18 playtest: it never landed a hit, he kited it from across the room):
    ///   The cursor:       it's in your implant. All fight long a red circle follows the player and clicks every
    ///                     cursorInterval (faster in phase 2): it stops following cursorLock before the click, so a
    ///                     step aside dodges it and standing still never does (StrikeField).
    ///   Relocate:         when the player keeps away (farther than relocateRange), a red circle marks a spot near
    ///                     them, it blinks there and fires a fan at once.
    ///   Gridlock:         phase 2: red lanes across the whole arena, one through the player; then they all fire.
    /// It copies your build (S12 fix 2):
    ///   When the fight starts, its max HP and damage scale with the player's build (BuildPower): HP x
    ///   ((1 + (offense - 1) x hpPowerShare) ^ hpPowerExponent + upgrades x hpPerUpgrade), damage x
    ///   (1 + upgrades x damagePerUpgrade), each capped. S13: the exponent (1.4) makes HP grow a little faster than the
    ///   build's damage, so a strong build is still faster, but a weak one isn't left racing the vitals timer: what
    ///   separates players there is how much of the fight they spend hitting, which no copy can match.
    ///   Phase 2 (BossBase) at 50% HP: it copies the player's Tech upgrades they hold the most of (1 + one per
    ///   upgradesPerCopy held, up to maxCopies): their stat changes become its buffs (damage, crits, speed, attack
    ///   rate, HP...), and each copied kind changes its attacks (BehavioursOf):
    ///     dash upgrades     -> Dash: a short red line, then it dashes through it;
    ///     homing            -> its bullets curve toward the player;
    ///     attack speed, chain hits -> Multishot: every bullet comes with two at its sides;
    ///     melee damage, knockback  -> Slam: a red circle around it, then a shockwave when the player is close.
    ///   If the player took an imagination fragment, it tries one of those too and it fails (FailedFragment; the
    ///   phase-2 line "This one doesn't... run."). It switches to the player's bullet look and raises
    ///   GameEvents.BossCopiedUpgrades with what worked (the HUD shows them).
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
            DoubleRing, // suspicion tier 3+: two offset rings, each with a gap
            Dash,       // S12: copied a dash upgrade
            Slam,       // S12: copied a melee upgrade
            Relocate,   // S19: the player keeps away
            Gridlock    // S19: phase 2
        }

        /// <summary>S12: what a copied upgrade changes about ASSIST's attacks.</summary>
        [System.Flags]
        public enum Behaviour
        {
            None = 0,
            Dash = 1,
            Homing = 2,
            Multishot = 4,
            Slam = 8,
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
        [SerializeField, Min(0f)] private float volleyInterval = 0.32f; // S19: 0.12 -> 0.32, so a volley is more than one hit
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
        [Tooltip("Degrees left open (the safe gap).")]
        [SerializeField, Range(0f, 120f)] private float ringGap = 40f;
        [Tooltip("S19: how far (degrees, either side, random in this range) the gap is from the direction of the player.")]
        [SerializeField] private Vector2 ringGapOffset = new Vector2(100f, 170f);
        [SerializeField, Min(0.1f)] private float ringBulletSpeed = 7f;

        [Header("Phase 2: copy the player's upgrades")]
        [Tooltip("S12: it copies 1 upgrade, plus one more for every this many the player holds...")]
        [SerializeField, Min(1)] private int upgradesPerCopy = 7;
        [Tooltip("...up to this many.")]
        [SerializeField, Min(1)] private int maxCopies = 4;
        [Tooltip("Boss HP healed per point of max HP an upgrade gives the player.")]
        [SerializeField, Min(0f)] private float healPerMaxHp = 4f;
        [Tooltip("S13: share of its max HP healed per flask charge an upgrade it copies gives the player (was a literal 0.1).")]
        [SerializeField, Range(0f, 0.5f)] private float healPerCharge = 0.1f;
        [SerializeField, Min(0f)] private float bulletLifetime = 3f;

        [Header("S12: scales with the player's build (when the fight starts)")]
        [Tooltip("Share of the build's offense multiplier (BuildPower.Offense) that counts: 1 = all of it.")]
        [SerializeField, Range(0f, 1f)] private float hpPowerShare = 1f;
        [Tooltip("S13: HP grows with that power to this exponent: 1.4 = a build doing 3x damage gives it 4.7x HP.")]
        [SerializeField, Range(0.5f, 3f)] private float hpPowerExponent = 1.4f;
        [Tooltip("Extra max HP per upgrade held (0.005 = +0.5%).")]
        [SerializeField, Min(0f)] private float hpPerUpgrade = 0f;
        [SerializeField, Min(1f)] private float maxHealthScale = 10f;
        [Tooltip("Extra damage per upgrade held (0.02 = +2%).")]
        [SerializeField, Min(0f)] private float damagePerUpgrade = 0.02f;
        [SerializeField, Min(1f)] private float maxDamageScale = 1.6f;

        [Header("S12: copied dash")]
        [SerializeField, Min(0.1f)] private float dashTelegraph = 0.55f;
        [SerializeField, Min(1f)] private float dashDistance = 7f;
        [SerializeField, Min(1f)] private float dashSpeed = 22f;
        [SerializeField, Min(0.1f)] private float dashWidth = 1.4f;
        [SerializeField, Min(0.1f)] private float dashHitRadius = 1.7f;
        [SerializeField, Min(0f)] private float dashDamageMultiplier = 1.3f;
        [SerializeField, Min(0f)] private float dashKnockback = 9f;

        [Header("S12: copied homing")]
        [Tooltip("Homing strength of its bullets (the player's Smart-ish Link is 0.5).")]
        [SerializeField, Range(0f, 1f)] private float copiedHoming = 0.3f;

        [Header("S12: copied attack speed / chain hits")]
        [SerializeField, Range(0f, 45f)] private float multishotSpread = 14f;
        [SerializeField, Range(0f, 1f)] private float multishotDamage = 0.6f;

        [Header("S12: copied melee")]
        [SerializeField, Min(0.1f)] private float slamTelegraph = 0.8f;
        [SerializeField, Min(0.5f)] private float slamRadius = 3.4f;
        [Tooltip("Only chosen when the player is within slamRadius + this.")]
        [SerializeField, Min(0f)] private float slamReach = 2.5f;
        [SerializeField, Min(0f)] private float slamDamageMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float slamKnockback = 12f;
        [SerializeField] private Color slamFlashColor = new Color(0.4f, 0.9f, 1f, 0.7f);
        [SerializeField] private Color fragmentFailColor = new Color(1f, 0.3f, 0.35f, 0.8f);

        [Header("S19: the cursor (it's in your implant)")]
        [SerializeField, Min(0.3f)] private float cursorInterval = 1.1f;
        [SerializeField, Min(0.3f)] private float phase2CursorInterval = 0.9f;
        [Tooltip("Seconds from the circle appearing to the click.")]
        [SerializeField, Min(0.3f)] private float cursorDelay = 1f;
        [Tooltip("The circle stops following the player this long before it clicks.")]
        [SerializeField, Min(0.1f)] private float cursorLock = 0.4f;
        [SerializeField, Min(0.3f)] private float cursorRadius = 1f;
        [SerializeField, Min(0f)] private float cursorDamageMultiplier = 1f;
        [SerializeField, Min(0f)] private float cursorKnockback = 3f;
        [SerializeField] private Color cursorFlashColor = new Color(1f, 0.35f, 0.35f, 0.7f);

        [Header("S19: relocate (punishes keeping away)")]
        [Tooltip("Chosen (twice as likely) when the player is farther than this.")]
        [SerializeField, Min(0f)] private float relocateRange = 8f;
        [SerializeField, Min(0.1f)] private float relocateTelegraph = 0.8f;
        [Tooltip("How far from the player it reappears.")]
        [SerializeField, Min(1f)] private float relocateDistance = 4.5f;
        [SerializeField] private Color relocateFlashColor = new Color(0.4f, 0.8f, 1f, 0.7f);

        [Header("S19: gridlock (phase 2)")]
        [SerializeField, Min(0.1f)] private float gridTelegraph = 1.1f;
        [SerializeField, Min(0.3f)] private float gridLaneWidth = 1.6f;
        [Tooltip("Centre to centre: the safe strips between lanes are this minus the lane width.")]
        [SerializeField, Min(1f)] private float gridLaneSpacing = 3.6f;
        [SerializeField, Min(1)] private int gridMaxLanes = 8;
        [SerializeField, Min(0f)] private float gridDamageMultiplier = 1.2f;
        [SerializeField, Min(0f)] private float gridKnockback = 4f;
        [SerializeField] private Color gridFlashColor = new Color(1f, 0.3f, 0.3f, 0.6f);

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
        private readonly List<Telegraph> gridLines = new List<Telegraph>();
        private readonly List<float> lanes = new List<float>();
        private bool gridVertical;
        private Vector2 relocateTo;
        private StrikeField cursor;
        private float nextCursor;

        /// <summary>S19: the cursor's clicks (smoke test, diagnostics).</summary>
        public StrikeField Cursor => cursor;
        /// <summary>S19, smoke test: relocations and gridlocks done.</summary>
        public int Relocations { get; private set; }
        public int Gridlocks { get; private set; }
        /// <summary>
        /// S19 item 3: its own clock (seconds), which every timer of its attacks uses. Game time, except after it copies a
        /// slow-time upgrade (IgnoresSlowMotion): then it runs at PlayerClock's speed, so the slow doesn't slow it.
        /// </summary>
        private float clock;
        private float Now => clock;
        /// <summary>S19 item 3, smoke test: its clock (see Now).</summary>
        public float ClockTime => clock;
        /// <summary>
        /// S19 item 3: it copied Sandwichvistan or Kerenzik-off, so the slow motion doesn't slow it ("it copies your
        /// build"): timers, movement and bullets run on PlayerClock.
        /// </summary>
        public bool IgnoresSlowMotion { get; private set; }
        protected override float ClockMultiplier => IgnoresSlowMotion ? PlayerClock.Multiplier : 1f;
        /// <summary>S19 item 3: it's in the player's implant: hiding (Bloodhound's Shuffle) never loses it.</summary>
        protected override float LoseTrackSeconds => 0f;

        // Buffs copied from the player in phase 2 (damage starts at the build's DamageScale).
        private float damageMultiplier = 1f;
        private float critChance;
        private float speedMultiplier = 1f;
        private float cooldownMultiplier = 1f;
        private readonly List<UpgradeData> copied = new List<UpgradeData>();

        // Copied dash.
        private Vector2 dashStart;
        private float dashLength;
        private float dashEnd;
        private bool dashHit, dashBlocked;

        public IReadOnlyList<UpgradeData> CopiedUpgrades => copied;
        /// <summary>S12: what the copied upgrades changed about its attacks.</summary>
        public Behaviour Behaviours { get; private set; }
        /// <summary>S12: the fragment it tried to copy and couldn't run (null when the player had none).</summary>
        public UpgradeData FailedFragment { get; private set; }
        /// <summary>S12: its max HP and damage relative to its EnemyData, from the player's build at the start.</summary>
        public float HealthScale { get; private set; } = 1f;
        public float DamageScale { get; private set; } = 1f;
        /// <summary>S12, smoke test: dashes done, homing bullets and side bullets fired, slams landed or missed.</summary>
        public int Dashes { get; private set; }
        public int HomingShots { get; private set; }
        public int SideShots { get; private set; }
        public int Slams { get; private set; }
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
            for (int i = 0; i < gridMaxLanes; i++)
                gridLines.Add(CreateLineTelegraph($"Lane {i}"));
            cursor = new StrikeField(() => CreateAreaTelegraph("Cursor"),
                (at, radius, damage, knockback) => DamagePlayerInRadius(at, radius, damage, knockback, throughWalls: true),
                (at, radius) => Flash(at, radius, cursorFlashColor, 0.15f),
                () => HasTarget ? TargetPosition : (Vector2?)null, () => Now);
        }

        protected override void Update()
        {
            clock += Time.deltaTime * ClockMultiplier;
            base.Update();
            if (Health.IsDead)
                return;
            UpdateCursor();
            cursor.Update();
        }

        /// <summary>S19: a click every cursorInterval while it fights (not while waking up or during the phase change).</summary>
        private void UpdateCursor()
        {
            if (!HasTarget || CurrentState == State.Idle || (Gate != null && Gate.Locked) || Now < nextCursor)
                return;
            nextCursor = Now + (InPhase2 ? phase2CursorInterval : cursorInterval);
            cursor.Add(TargetPosition, cursorRadius, cursorDelay, data.AttackDamage * damageMultiplier * cursorDamageMultiplier,
                       cursorKnockback, cursorDelay - cursorLock);
        }

        protected override float MoveSpeed => base.MoveSpeed * speedMultiplier;
        protected override float CooldownDuration => base.CooldownDuration * cooldownMultiplier;

        protected override void Start()
        {
            base.Start();
            ScaleToBuild();
        }

        /// <summary>S12: max HP and damage from the player's build, once, as the fight starts (after Heat's HP).</summary>
        private void ScaleToBuild()
        {
            GameObject player = PlayerLocator.Player;
            PlayerStats stats = player != null && player.TryGetComponent(out Game.Player.PlayerStatsHolder holder) ? holder.Stats : null;
            (float health, float damage) = ScaleFor(stats, BuildPower.Count(RunStats.Current.Upgrades));
            HealthScale = health;
            DamageScale = damage;
            damageMultiplier = damage;
            if (health > 1f)
                Health.SetMaxHealth(Health.Max * health); // gains heal by the difference: still full
            Debug.Log($"[AssistBoss] Scaled to the build: HP x{health:0.00} ({Health.Max:0}), damage x{damage:0.00}.", this);
        }

        /// <summary>S12: the HP and damage scale a build gives it (used by the fight and the smoke test's balance sim).</summary>
        public (float health, float damage) ScaleFor(PlayerStats stats, int upgradeCount)
        {
            float offense = BuildPower.Offense(stats);
            float power = Mathf.Max(1f, 1f + (offense - 1f) * hpPowerShare);
            float health = Mathf.Clamp(Mathf.Pow(power, hpPowerExponent) + upgradeCount * hpPerUpgrade, 1f, maxHealthScale);
            float damage = Mathf.Clamp(1f + upgradeCount * damagePerUpgrade, 1f, maxDamageScale);
            return (health, damage);
        }

        protected override float TelegraphDuration
        {
            get
            {
                switch (current)
                {
                    case Attack.Predictive: return PhaseTelegraph(predictiveTelegraph);
                    case Attack.Walls: return PhaseTelegraph(wallTelegraph);
                    case Attack.Dash: return PhaseTelegraph(dashTelegraph);
                    case Attack.Slam: return PhaseTelegraph(slamTelegraph);
                    case Attack.Relocate: return PhaseTelegraph(relocateTelegraph);
                    case Attack.Gridlock: return PhaseTelegraph(gridTelegraph);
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
            if ((Behaviours & Behaviour.Dash) != 0)
            {
                options.Add(Attack.Dash);
                options.Add(Attack.Dash);
            }
            if ((Behaviours & Behaviour.Slam) != 0 && HasTarget && DistanceToTarget <= slamRadius + slamReach)
            {
                options.Add(Attack.Slam);
                options.Add(Attack.Slam);
            }
            // S19: keeping away brings it to you; phase 2 adds the gridlock.
            if (HasTarget && DistanceToTarget > relocateRange)
            {
                options.Add(Attack.Relocate);
                options.Add(Attack.Relocate);
            }
            if (InPhase2)
                options.Add(Attack.Gridlock);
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
            else if (current == Attack.Dash)
            {
                aimDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;
                dashLength = DashLength(aimDirection);
            }
            else if (current == Attack.Relocate)
                relocateTo = RelocateSpot();
            else if (current == Attack.Gridlock)
                PlanGrid();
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

                case Attack.Dash:
                    if (progress < 0.5f && DirectionToTarget != Vector2.zero)
                    {
                        aimDirection = DirectionToTarget;
                        dashLength = DashLength(aimDirection);
                    }
                    aimLine.Progress = progress;
                    aimLine.ShowLine(Position, Position + aimDirection * dashLength, dashWidth);
                    break;

                case Attack.Slam:
                    area.Progress = progress;
                    area.ShowArea(Position, slamRadius * Mathf.Lerp(0.4f, 1f, progress));
                    break;

                case Attack.Relocate:
                    area.Progress = progress;
                    area.ShowArea(relocateTo, Mathf.Lerp(0.5f, 1.4f, progress));
                    break;

                case Attack.Gridlock:
                    for (int i = 0; i < lanes.Count && i < gridLines.Count; i++)
                    {
                        (Vector2 from, Vector2 to) = Lane(lanes[i]);
                        gridLines[i].Progress = progress;
                        gridLines[i].ShowLine(from, to, gridLaneWidth);
                    }
                    break;
            }
        }

        protected override void OnTelegraphEnd()
        {
            aimLine.Hide();
            area.Hide();
            foreach (Telegraph t in wallLines)
                t.Hide();
            foreach (Telegraph t in gridLines)
                t.Hide();
        }

        // ---------- Attack ----------

        protected override void OnAttackStart()
        {
            switch (current)
            {
                case Attack.Predictive:
                    shotsLeft = volleyShots;
                    nextShotTime = Now;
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
                    float gapAngle = GapAngle(baseAngle);
                    for (int i = 0; i < ringBullets; i++)
                    {
                        float angle = baseAngle + 360f * i / ringBullets;
                        if (Mathf.Abs(Mathf.DeltaAngle(angle, gapAngle)) < ringGap * 0.5f)
                            continue; // the safe gap, away from where the player stands (S19)
                        var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                        Shoot(dir, ringBulletSpeed);
                    }
                    break;
                }

                case Attack.Spiral:
                    shotsLeft = spiralShots;
                    nextShotTime = Now;
                    spiralAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                    break;

                case Attack.Fan:
                    FireFan();
                    break;

                case Attack.Relocate:
                    Flash(Position, 1.6f, relocateFlashColor, 0.25f);
                    Body.position = relocateTo;
                    transform.position = relocateTo;
                    Flash(relocateTo, 1.6f, relocateFlashColor, 0.25f);
                    aimDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;
                    FireFan();
                    Relocations++;
                    break;

                case Attack.Gridlock:
                    FireGrid();
                    break;

                case Attack.DoubleRing:
                {
                    float baseAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                    float gapAngle = GapAngle(baseAngle);
                    for (int ring = 0; ring < 2; ring++)
                    {
                        float offset = ring * 180f / ringBullets;
                        for (int i = 0; i < ringBullets; i++)
                        {
                            float angle = baseAngle + offset + 360f * i / ringBullets;
                            if (Mathf.Abs(Mathf.DeltaAngle(angle, gapAngle + ring * 90f)) < ringGap * 0.5f)
                                continue; // each ring keeps a gap
                            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                            Shoot(dir, ringBulletSpeed * (ring == 0 ? 1f : secondRingSpeed));
                        }
                    }
                    break;
                }

                case Attack.Dash:
                    dashStart = Position;
                    dashHit = dashBlocked = false;
                    dashEnd = Now + dashLength / Mathf.Max(0.1f, dashSpeed * speedMultiplier) * 1.5f + 0.1f;
                    Dashes++;
                    break;

                case Attack.Slam:
                    Flash(Position, slamRadius, slamFlashColor);
                    ScreenShake.Shake(0.25f, 0.25f);
                    DamagePlayerInRadius(Position, slamRadius, data.AttackDamage * damageMultiplier * slamDamageMultiplier, slamKnockback);
                    Slams++;
                    break;
            }
        }

        protected override Vector2 AttackVelocity() =>
            current == Attack.Dash && !dashBlocked ? aimDirection * dashSpeed * speedMultiplier : Vector2.zero;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (CurrentState == State.Attack && current == Attack.Dash && !collision.collider.isTrigger &&
                collision.collider.GetComponentInParent<IDamageable>() == null)
                dashBlocked = true;
        }

        /// <summary>How far a dash that way can go before a wall (or a partition).</summary>
        private float DashLength(Vector2 direction)
        {
            float length = dashDistance;
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(Position, dashWidth * 0.45f, direction, dashDistance))
            {
                Collider2D col = hit.collider;
                if (col.isTrigger || col.transform.IsChildOf(transform) || col.GetComponentInParent<IDamageable>() != null)
                    continue;
                length = Mathf.Min(length, hit.distance);
            }
            return Mathf.Max(1f, length);
        }

        protected override bool AttackUpdate()
        {
            if (current == Attack.Dash)
            {
                if (!dashHit && DamagePlayerInRadius(Position, dashHitRadius, data.AttackDamage * damageMultiplier * dashDamageMultiplier, dashKnockback))
                    dashHit = true;
                return dashBlocked || Now >= dashEnd || Vector2.Distance(dashStart, Position) >= dashLength;
            }
            if (current == Attack.Spiral)
            {
                while (shotsLeft > 0 && Now >= nextShotTime)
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
            while (shotsLeft > 0 && Now >= nextShotTime)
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
            FireOne(direction, speed, 1f);
            if ((Behaviours & Behaviour.Multishot) == 0)
                return;
            // Copied attack speed / chain hits: two more at its sides, weaker.
            FireOne(Quaternion.Euler(0f, 0f, multishotSpread) * direction, speed, multishotDamage);
            FireOne(Quaternion.Euler(0f, 0f, -multishotSpread) * direction, speed, multishotDamage);
            SideShots += 2;
        }

        private void FireOne(Vector2 direction, float speed, float damageFraction)
        {
            Projectile prefab = copied.Count > 0 && copiedBulletPrefab != null ? copiedBulletPrefab : bulletPrefab;
            float damage = data.AttackDamage * damageMultiplier * damageFraction;
            if (critChance > 0f && Random.value < critChance)
                damage *= 2f;
            Projectile shot = FireProjectile(prefab, Position + direction * 1.5f, direction, speed, damage, bulletLifetime);
            if (shot != null && IgnoresSlowMotion)
                shot.UsePlayerClock();
            if (shot != null && (Behaviours & Behaviour.Homing) != 0)
            {
                shot.SetHoming(copiedHoming); // copied Smart-ish Link: they curve toward the player
                HomingShots++;
            }
        }

        /// <summary>S19: the ring's safe gap: ringGapOffset degrees to one side of the player, never where they stand.</summary>
        private float GapAngle(float towardPlayer) =>
            towardPlayer + (Random.value < 0.5f ? 1f : -1f) * Random.Range(ringGapOffset.x, Mathf.Max(ringGapOffset.x, ringGapOffset.y));

        private void FireFan()
        {
            for (int i = 0; i < fanShots; i++)
            {
                float spread = fanShots > 1 ? Mathf.Lerp(-fanSpread * 0.5f, fanSpread * 0.5f, (float)i / (fanShots - 1)) : 0f;
                Shoot(Quaternion.Euler(0f, 0f, spread) * aimDirection, bulletSpeed * 0.8f);
            }
        }

        /// <summary>S19: a free spot relocateDistance from the player, on ASSIST's side of them (give or take 70 degrees).</summary>
        private Vector2 RelocateSpot()
        {
            Vector2 away = Position - TargetPosition;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.up;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)) * away;
                Vector2 spot = ClampToArena(TargetPosition + dir * relocateDistance, 1.5f);
                if (IsFree(spot, 1.1f, transform) && Vector2.Distance(spot, TargetPosition) > 2.5f)
                    return spot;
            }
            return ClampToArena(TargetPosition + away * relocateDistance, 1.5f);
        }

        /// <summary>S19: lanes every gridLaneSpacing across the arena, one through the player's spot.</summary>
        private void PlanGrid()
        {
            lanes.Clear();
            gridVertical = Random.value < 0.5f;
            Bounds b = ArenaBounds();
            float min = (gridVertical ? b.min.x : b.min.y) + 1f, max = (gridVertical ? b.max.x : b.max.y) - 1f;
            float player = gridVertical ? TargetPosition.x : TargetPosition.y;
            float first = player - Mathf.Floor((player - min) / gridLaneSpacing) * gridLaneSpacing;
            for (float c = first; c <= max && lanes.Count < gridLines.Count; c += gridLaneSpacing)
                lanes.Add(c);
        }

        private (Vector2 from, Vector2 to) Lane(float across)
        {
            Bounds b = ArenaBounds();
            return gridVertical
                ? (new Vector2(across, b.min.y + 1f), new Vector2(across, b.max.y - 1f))
                : (new Vector2(b.min.x + 1f, across), new Vector2(b.max.x - 1f, across));
        }

        /// <summary>S19: every lane fires; the player is hit if inside one.</summary>
        private void FireGrid()
        {
            Gridlocks++;
            foreach (float c in lanes)
            {
                (Vector2 from, Vector2 to) = Lane(c);
                float length = Vector2.Distance(from, to);
                for (float d = 0f; d <= length; d += 3f)
                    Flash(Vector2.Lerp(from, to, length > 0f ? d / length : 0f), gridLaneWidth * 0.6f, gridFlashColor, 0.15f);
            }
            ScreenShake.Shake(0.2f, 0.2f);
            if (!HasTarget)
                return;
            float across = gridVertical ? TargetPosition.x : TargetPosition.y;
            if (lanes.Exists(c => Mathf.Abs(across - c) <= gridLaneWidth * 0.5f))
                DamagePlayerInRadius(TargetPosition, 1f, data.AttackDamage * damageMultiplier * gridDamageMultiplier, gridKnockback,
                                     throughWalls: true);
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
            var held = new List<UpgradeData>(RunStats.Current.Upgrades);
            var fragments = new List<UpgradeData>();
            foreach (UpgradeData u in held)
                if (u != null && u.Pool == UpgradePool.Imagination && !fragments.Contains(u))
                    fragments.Add(u);
            CopyFrom(CopiesFor(held, () => Random.value));

            // Script v2: it tries one of his fragments too, and it doesn't run (boss-assist-phase2-fragment).
            FailedFragment = fragments.Count > 0 ? fragments[Random.Range(0, fragments.Count)] : null;
            if (FailedFragment != null)
            {
                Flash(Position, 2.2f, fragmentFailColor, 0.5f);
                Debug.Log($"[AssistBoss] Tried to copy the fragment '{FailedFragment.DisplayName}': it doesn't run.", this);
            }
        }

        /// <summary>
        /// The Tech upgrades phase 2 copies from a build: the ones held in the most copies first (ties by random01), one
        /// plus one per upgradesPerCopy held, up to maxCopies. Shared with the smoke test's balance sim.
        /// </summary>
        public List<UpgradeData> CopiesFor(IReadOnlyList<UpgradeData> held, System.Func<float> random01)
        {
            var tech = new List<UpgradeData>();
            var order = new Dictionary<UpgradeData, float>();
            foreach (UpgradeData u in held)
            {
                if (u == null || u.Pool == UpgradePool.Imagination)
                    continue;
                if (!order.ContainsKey(u))
                {
                    tech.Add(u);
                    order[u] = random01() * 0.5f;
                }
                order[u] += 1f;
            }
            tech.Sort((a, b) => order[b].CompareTo(order[a]));
            int copies = Mathf.Clamp(1 + BuildPower.Count(held) / upgradesPerCopy, 1, maxCopies);
            return tech.GetRange(0, Mathf.Min(copies, tech.Count));
        }

        /// <summary>
        /// HP copying these heals it (S13: the copied flask / max HP upgrades, see ApplyCopied), for a boss with this max
        /// HP. Phase 2 starts at the threshold, so the heal lifts it above 50%: the balance sim counts it.
        /// </summary>
        public float CopyHeal(IReadOnlyList<UpgradeData> copies, float maxHealth)
        {
            float heal = 0f;
            foreach (UpgradeData u in copies)
                if (u != null && u.Pool != UpgradePool.Imagination)
                    foreach (StatModifier m in u.Modifiers)
                        heal += HealFor(m, maxHealth);
            return heal;
        }

        /// <summary>
        /// Copies these upgrades (replacing any copied before): their stat changes become its buffs, and their kinds change
        /// its attacks (Behaviours). Raises GameEvents.BossCopiedUpgrades. Imagination fragments are skipped: they don't
        /// run for ASSIST. Public for the smoke test, which checks each behaviour.
        /// </summary>
        public void CopyFrom(IReadOnlyList<UpgradeData> upgrades)
        {
            copied.Clear();
            damageMultiplier = DamageScale;
            critChance = 0f;
            speedMultiplier = 1f;
            cooldownMultiplier = 1f;
            Behaviours = Behaviour.None;
            IgnoresSlowMotion = false;
            foreach (UpgradeData u in upgrades)
            {
                if (u == null || u.Pool == UpgradePool.Imagination || copied.Contains(u))
                    continue;
                copied.Add(u);
                if (u.Effect == UpgradeEffect.DashSlowTime || u.Effect == UpgradeEffect.LastSecondDodgeSlowTime)
                    IgnoresSlowMotion = true;
                foreach (StatModifier m in u.Modifiers)
                    ApplyCopied(m);
                Behaviours |= BehavioursOf(u);
            }
            Debug.Log($"[AssistBoss] Copied {copied.Count} upgrades: {string.Join(", ", copied.ConvertAll(u => u.DisplayName))} " +
                      $"(attacks: {Behaviours}; damage x{damageMultiplier:0.00}, crit {critChance:P0}, speed x{speedMultiplier:0.00}, " +
                      $"cooldown x{cooldownMultiplier:0.00}{(IgnoresSlowMotion ? "; ignores slow motion" : "")}).", this);
            GameEvents.RaiseBossCopiedUpgrades(gameObject, copied);
        }

        /// <summary>S12: which of its attacks an upgrade changes when ASSIST copies it (by the upgrade's stats and effect).</summary>
        public static Behaviour BehavioursOf(UpgradeData upgrade)
        {
            if (upgrade == null || upgrade.Pool == UpgradePool.Imagination)
                return Behaviour.None;
            Behaviour b = Behaviour.None;
            switch (upgrade.Effect)
            {
                case UpgradeEffect.DashSlowTime:
                case UpgradeEffect.DashHidden:
                case UpgradeEffect.LastSecondDodgeSlowTime:
                    b |= Behaviour.Dash;
                    break;
                case UpgradeEffect.ChainHit:
                    b |= Behaviour.Multishot;
                    break;
                case UpgradeEffect.SpecialFlipSlam:
                    b |= Behaviour.Slam;
                    break;
            }
            foreach (StatModifier m in upgrade.Modifiers)
            {
                switch (m.stat)
                {
                    case StatType.DashCharges:
                    case StatType.DashCooldown:
                    case StatType.DashDistance:
                        b |= Behaviour.Dash;
                        break;
                    case StatType.ProjectileHoming:
                        b |= Behaviour.Homing;
                        break;
                    case StatType.FireRate:
                        b |= Behaviour.Multishot;
                        break;
                    case StatType.MeleeDamage:
                    case StatType.Knockback:
                        b |= Behaviour.Slam;
                        break;
                }
            }
            return b;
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
                    Health.Heal(HealFor(m, Health.Max));
                    break;
            }
        }

        /// <summary>
        /// A copied max HP upgrade heals it healPerMaxHp per point; a copied flask charge heals healPerCharge of its max HP.
        /// </summary>
        private float HealFor(StatModifier m, float maxHealth) =>
            m.stat == StatType.MaxHealth ? Mathf.Max(0f, m.value) * healPerMaxHp
            : m.stat == StatType.HealCharges ? maxHealth * healPerCharge * Mathf.Max(0f, m.value)
            : 0f;

        protected override void OnBossDeath()
        {
            cursor.Clear();
            foreach (ArenaWall wall in walls)
                if (wall != null)
                    Destroy(wall.gameObject);
            walls.Clear();
        }
    }
}
