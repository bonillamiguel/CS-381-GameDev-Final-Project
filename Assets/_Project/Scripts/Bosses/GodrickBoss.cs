using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Level 2 boss, "Godrick the Glued": a heap of borrowed limbs held together with craft glue. Picks one of these
    /// each time it is off cooldown (never the same twice in a row):
    ///   Axe Slam:  a red circle follows the player, locks, fills up... and the axe lands a beat LATER than it
    ///              looks (slamDelay), so dodging on reflex is too early. Heavy damage and knockback.
    ///   Sweep:     a red circle grows around Godrick, then everything inside it is swept away (hits and knocks
    ///              back outward).
    ///   Necklaces: red circles show where necklaceCount necklaces will appear; they then orbit Godrick for
    ///              necklaceDuration and each one fires at the player in turn, every shot telegraphed by a thin aim
    ///              line from that necklace. They run in the background while Godrick keeps attacking; one set at a time.
    ///   Fire Breath (phase 2 only): a red fan marks a cone toward the player, then a stream of fire fills the
    ///              cone for breathDuration.
    /// S19 (the S18 playtest: he never landed a hit): the necklaces are his first move; each axe slam is followed by
    /// more swings (StrikeField circles that follow the player and lock just before they land); keeping away brings the
    ///   Glue Lob:  blobs lobbed at the player one after another (the same tracked circles).
    /// Phase 2 (BossBase) at 50% HP: red tint, faster telegraphs and cooldowns, Fire Breath joins (twice as likely), the
    /// necklaces come back by themselves and fire faster, each slam sends a shockwave ring of bullets out, and
    ///   Glue Rain: blobs over random spots of the arena and on the player.
    /// Death: necklaces and blobs vanish, BossDefeated + RoomCleared (BossBase).
    /// </summary>
    public class GodrickBoss : BossBase
    {
        private enum Attack
        {
            AxeSlam,
            Sweep,
            Necklaces,
            FireBreath,
            GlueLob,
            GlueRain
        }

        [Header("Axe slam (delayed)")]
        [SerializeField, Min(0.1f)] private float slamTelegraph = 1.0f;
        [Tooltip("Extra time the full red circle stays before the axe actually lands.")]
        [SerializeField, Min(0f)] private float slamDelay = 0.4f;
        [Tooltip("Fraction of the telegraph (not counting the delay) during which the circle follows the player.")]
        [SerializeField, Range(0f, 1f)] private float slamTrackFraction = 0.6f;
        [SerializeField, Min(0.1f)] private float slamRadius = 2.2f;
        [Tooltip("How far from Godrick the slam can land.")]
        [SerializeField, Min(0f)] private float slamReach = 8f;
        [SerializeField, Min(0f)] private float slamDamageMultiplier = 1.6f;
        [SerializeField, Min(0f)] private float slamKnockback = 11f;
        [SerializeField] private Color slamFlashColor = new Color(1f, 0.85f, 0.5f, 0.85f);

        [Header("Sweep")]
        [SerializeField, Min(0.1f)] private float sweepTelegraph = 0.9f;
        [SerializeField, Min(0.1f)] private float sweepRadius = 3.8f;
        [SerializeField, Min(0f)] private float sweepDamageMultiplier = 1.2f;
        [SerializeField, Min(0f)] private float sweepKnockback = 13f;
        [SerializeField] private Color sweepFlashColor = new Color(1f, 1f, 1f, 0.6f);

        [Header("Orbiting necklaces")]
        [SerializeField, Min(1)] private int necklaceCount = 4;
        [SerializeField, Min(0.1f)] private float necklaceTelegraph = 0.8f;
        [SerializeField, Min(0.1f)] private float necklaceDuration = 9f; // S19: 7 -> 9
        [SerializeField, Min(0.1f)] private float orbitRadius = 2.8f;
        [Tooltip("Degrees per second.")]
        [SerializeField] private float orbitSpeed = 70f;
        [Tooltip("Seconds between shots of one necklace.")]
        [SerializeField, Min(0.2f)] private float necklaceFireInterval = 1.6f; // S19: 2 -> 1.6
        [Tooltip("The aim line shows this long before each necklace shot.")]
        [SerializeField, Min(0.05f)] private float necklaceAimTime = 0.5f;
        [SerializeField] private Projectile necklaceBullet;
        [SerializeField, Min(0f)] private float necklaceBulletSpeed = 9f;
        [SerializeField, Range(0f, 2f)] private float necklaceDamageMultiplier = 1f; // S19: 0.7 -> 1
        [SerializeField] private Sprite necklaceSprite;
        [SerializeField] private Color necklaceColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField, Min(0.1f)] private float necklaceSize = 0.7f;
        [SerializeField] private int necklaceSortingOrder = 11;

        [Header("Fire breath (phase 2)")]
        [SerializeField, Min(0.1f)] private float breathTelegraph = 1.0f;
        [SerializeField, Range(0f, 1f)] private float breathTrackFraction = 0.5f;
        [SerializeField, Range(5f, 180f)] private float breathCone = 55f;
        [SerializeField, Min(0.1f)] private float breathRange = 7f;
        [SerializeField, Min(0.1f)] private float breathDuration = 1.4f;
        [Tooltip("Fire projectiles per second.")]
        [SerializeField, Min(1f)] private float breathRate = 26f;
        [SerializeField] private Projectile fireProjectile;
        [SerializeField, Min(0.1f)] private float fireSpeed = 10f;
        [SerializeField, Range(0f, 2f)] private float fireDamageMultiplier = 0.5f; // S19: 0.35 -> 0.5

        [SerializeField, Min(0f)] private float bulletLifetime = 3f;

        [Header("S19: follow-up swings")]
        [Tooltip("Swings after the axe slam (phase 1 / phase 2), each a circle that follows the player and lands followUpInterval after the one before.")]
        [SerializeField, Min(0)] private int slamFollowUps = 1;
        [SerializeField, Min(0)] private int phase2SlamFollowUps = 2;
        [SerializeField, Min(0.3f)] private float followUpInterval = 0.75f;
        [Tooltip("A follow-up's circle stops following the player this long before it lands.")]
        [SerializeField, Min(0.1f)] private float followUpLock = 0.4f;

        [Header("S19: phase 2 shockwave (each axe slam)")]
        [SerializeField, Min(0)] private int shockwaveBullets = 12;
        [SerializeField, Min(0.1f)] private float shockwaveSpeed = 6f;
        [SerializeField, Range(0f, 2f)] private float shockwaveDamageMultiplier = 0.8f;

        [Header("S19: glue lob (punishes keeping away)")]
        [Tooltip("Chosen (twice as likely) when the player is farther than this.")]
        [SerializeField, Min(0f)] private float lobRange = 6.5f;
        [SerializeField, Min(1)] private int lobBlobs = 3;
        [SerializeField, Min(1)] private int phase2LobBlobs = 5;
        [SerializeField, Min(0.1f)] private float lobTelegraph = 0.6f;
        [SerializeField, Min(0.3f)] private float lobDelay = 1f;
        [Tooltip("A blob's circle stops following the player this long before it lands.")]
        [SerializeField, Min(0.1f)] private float lobLock = 0.45f;
        [SerializeField, Min(0f)] private float lobSpacing = 0.35f;
        [SerializeField, Min(0.3f)] private float lobRadius = 1.3f;
        [SerializeField, Min(0f)] private float lobDamageMultiplier = 1f;
        [SerializeField, Min(0f)] private float lobKnockback = 5f;
        [SerializeField] private Color glueFlashColor = new Color(0.95f, 0.95f, 0.85f, 0.75f);

        [Header("S19: glue rain (phase 2)")]
        [SerializeField, Min(0.1f)] private float rainTelegraph = 0.8f;
        [SerializeField, Min(0)] private int rainScatter = 8;
        [SerializeField, Min(0)] private int rainOnPlayer = 2;
        [SerializeField, Min(0.3f)] private float rainDelay = 1f;
        [Tooltip("Extra random delay for each scattered blob, so they don't all land at once.")]
        [SerializeField, Min(0f)] private float rainSpread = 0.8f;
        [SerializeField, Min(0.3f)] private float rainRadius = 1.5f;
        [SerializeField, Min(0f)] private float rainDamageMultiplier = 1f;

        [Header("S19: necklaces in phase 2")]
        [Tooltip("Phase 2: the necklaces come back by themselves as soon as they run out (no attack slot).")]
        [SerializeField] private bool phase2NecklacesAlways = true;
        [SerializeField, Range(0.2f, 1f)] private float phase2NecklaceIntervalMultiplier = 0.75f;

        private Attack current;
        private Attack? last;
        private Vector2 slamTarget;
        private Vector2 aimDirection = Vector2.down;
        private float telegraphTimer;
        private float breathEndTime;
        private float breathAccumulator;

        private Telegraph area;
        private readonly List<Telegraph> fanLines = new List<Telegraph>();
        private readonly List<Necklace> necklaces = new List<Necklace>();
        private float necklacesEndTime;
        private float orbitAngle;
        private bool necklacesSummoned;
        private StrikeField blobs;

        /// <summary>S19: follow-up swings and glue blobs (smoke test, diagnostics).</summary>
        public StrikeField Blobs => blobs;

        private float NecklaceInterval => necklaceFireInterval * (InPhase2 ? phase2NecklaceIntervalMultiplier : 1f);

        private class Necklace
        {
            public SpriteRenderer Visual;
            public Telegraph AimLine;
            public Telegraph SpawnCircle;
            public float NextShot;
            public Vector2 AimDirection;
        }

        public bool NecklacesActive => necklaces.Count > 0 && Time.time < necklacesEndTime;

        protected override void Awake()
        {
            base.Awake();
            area = CreateAreaTelegraph("Area");
            for (int i = 0; i < 3; i++)
                fanLines.Add(CreateLineTelegraph($"Breath {i}"));
            blobs = new StrikeField(() => CreateAreaTelegraph("Blob"),
                (at, radius, damage, knockback) => DamagePlayerInRadius(at, radius, damage, knockback, throughWalls: true),
                (at, radius) => Flash(at, radius, glueFlashColor, 0.2f),
                () => HasTarget ? TargetPosition : (Vector2?)null, () => Time.time);
            for (int i = 0; i < necklaceCount; i++)
            {
                necklaces.Add(new Necklace
                {
                    Visual = CreateNecklaceVisual(i),
                    AimLine = CreateLineTelegraph($"Necklace Aim {i}"),
                    SpawnCircle = CreateAreaTelegraph($"Necklace Spawn {i}"),
                });
            }
        }

        protected override void Update()
        {
            base.Update();
            if (Health.IsDead)
                return;
            // S19: in phase 2 the necklaces never run out.
            if (InPhase2 && phase2NecklacesAlways && !NecklacesActive && necklacesSummoned)
                StartNecklaces();
            UpdateNecklaces();
            blobs.Update();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (Necklace n in necklaces)
                if (n.Visual != null)
                    Destroy(n.Visual.gameObject);
        }

        // ---------- Choosing ----------

        protected override float TelegraphDuration
        {
            get
            {
                switch (current)
                {
                    case Attack.AxeSlam: return PhaseTelegraph(slamTelegraph) + slamDelay;
                    case Attack.Sweep: return PhaseTelegraph(sweepTelegraph);
                    case Attack.Necklaces: return PhaseTelegraph(necklaceTelegraph);
                    case Attack.GlueLob: return PhaseTelegraph(lobTelegraph);
                    case Attack.GlueRain: return PhaseTelegraph(rainTelegraph);
                    default: return PhaseTelegraph(breathTelegraph);
                }
            }
        }

        private Attack ChooseAttack()
        {
            if (!necklacesSummoned)
                return Attack.Necklaces; // S19: his first move, so they're up for most of the fight
            var options = new List<Attack> { Attack.AxeSlam, Attack.Sweep };
            if (!NecklacesActive && !(InPhase2 && phase2NecklacesAlways))
                options.Add(Attack.Necklaces);
            if (InPhase2)
            {
                options.Add(Attack.FireBreath);
                options.Add(Attack.FireBreath);
                options.Add(Attack.GlueRain);
            }
            // S19: keeping away (the S18 playtest kited him) brings the glue lob.
            if (HasTarget && DistanceToTarget > lobRange)
            {
                options.Add(Attack.GlueLob);
                options.Add(Attack.GlueLob);
            }
            // The sweep only makes sense up close.
            if (DistanceToTarget > sweepRadius * 1.6f && options.Count > 2)
                options.Remove(Attack.Sweep);
            return PickDifferent(options, last);
        }

        // ---------- Telegraph ----------

        protected override void OnTelegraphStart()
        {
            current = ChooseAttack();
            last = current;
            telegraphTimer = 0f;
            aimDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : aimDirection;
            slamTarget = SlamSpot();
        }

        protected override void OnTelegraphUpdate(float progress)
        {
            telegraphTimer += Time.deltaTime;
            switch (current)
            {
                case Attack.AxeSlam:
                {
                    float tracking = PhaseTelegraph(slamTelegraph) * slamTrackFraction;
                    if (telegraphTimer < tracking)
                        slamTarget = SlamSpot();
                    // Full and steady during the delay: it looks like it's about to land, but it isn't yet.
                    float fill = Mathf.Clamp01(telegraphTimer / PhaseTelegraph(slamTelegraph));
                    area.Progress = fill;
                    area.ShowArea(slamTarget, slamRadius * Mathf.Lerp(0.4f, 1f, fill));
                    break;
                }
                case Attack.Sweep:
                    area.Progress = progress;
                    area.ShowArea(Position, sweepRadius * Mathf.Lerp(0.3f, 1f, progress));
                    break;

                case Attack.GlueLob:
                case Attack.GlueRain:
                    area.Progress = progress;
                    area.ShowArea(Position, Mathf.Lerp(0.5f, current == Attack.GlueRain ? 2f : 1.3f, progress)); // the glue pot winding up
                    break;

                case Attack.Necklaces:
                    for (int i = 0; i < necklaces.Count; i++)
                    {
                        necklaces[i].SpawnCircle.Progress = progress;
                        necklaces[i].SpawnCircle.ShowArea(OrbitPosition(i), necklaceSize * Mathf.Lerp(0.3f, 0.8f, progress));
                    }
                    break;

                case Attack.FireBreath:
                    if (progress < breathTrackFraction && DirectionToTarget != Vector2.zero)
                        aimDirection = DirectionToTarget;
                    for (int i = 0; i < fanLines.Count; i++)
                    {
                        float t = fanLines.Count > 1 ? (float)i / (fanLines.Count - 1) - 0.5f : 0f;
                        Vector2 dir = Quaternion.Euler(0f, 0f, t * breathCone) * aimDirection;
                        fanLines[i].Progress = progress;
                        fanLines[i].ShowLine(Position, Position + dir * breathRange, 0.15f);
                    }
                    break;
            }
        }

        protected override void OnTelegraphEnd()
        {
            area.Hide();
            foreach (Telegraph t in fanLines)
                t.Hide();
            foreach (Necklace n in necklaces)
                n.SpawnCircle.Hide();
        }

        // ---------- Attack ----------

        protected override void OnAttackStart()
        {
            switch (current)
            {
                case Attack.AxeSlam:
                    DamagePlayerInRadius(slamTarget, slamRadius, data.AttackDamage * slamDamageMultiplier, slamKnockback);
                    Flash(slamTarget, slamRadius, slamFlashColor);
                    ScreenShake.Shake(0.4f, 0.25f);
                    FollowUpSwings();
                    if (InPhase2)
                        Shockwave(slamTarget);
                    break;

                case Attack.GlueLob:
                    LobBlobs(InPhase2 ? phase2LobBlobs : lobBlobs);
                    break;

                case Attack.GlueRain:
                    GlueRain();
                    break;

                case Attack.Sweep:
                    DamagePlayerInRadius(Position, sweepRadius, data.AttackDamage * sweepDamageMultiplier, sweepKnockback);
                    Flash(Position, sweepRadius, sweepFlashColor, 0.2f);
                    ScreenShake.Shake(0.25f, 0.2f);
                    break;

                case Attack.Necklaces:
                    StartNecklaces();
                    break;

                case Attack.FireBreath:
                    breathEndTime = Time.time + breathDuration;
                    breathAccumulator = 0f;
                    break;
            }
        }

        protected override bool AttackUpdate()
        {
            if (current != Attack.FireBreath)
                return true;
            breathAccumulator += breathRate * Time.deltaTime;
            while (breathAccumulator >= 1f)
            {
                breathAccumulator -= 1f;
                Vector2 dir = Quaternion.Euler(0f, 0f, Random.Range(-0.5f, 0.5f) * breathCone) * aimDirection;
                float lifetime = breathRange / Mathf.Max(0.1f, fireSpeed);
                FireProjectile(fireProjectile, Position + dir * 1.4f, dir, fireSpeed * Random.Range(0.85f, 1.15f),
                               data.AttackDamage * fireDamageMultiplier, lifetime, 1f);
            }
            return Time.time >= breathEndTime;
        }

        // ---------- S19: follow-ups, shockwave, glue ----------

        /// <summary>More swings after the slam: circles that follow the player, lock followUpLock before landing.</summary>
        private void FollowUpSwings()
        {
            if (!HasTarget)
                return;
            int count = InPhase2 ? phase2SlamFollowUps : slamFollowUps;
            for (int k = 1; k <= count; k++)
            {
                float delay = followUpInterval * k;
                blobs.Add(TargetPosition, slamRadius, delay, data.AttackDamage * slamDamageMultiplier, slamKnockback, delay - followUpLock);
            }
        }

        /// <summary>Phase 2: a ring of bullets out from where the axe landed.</summary>
        private void Shockwave(Vector2 from)
        {
            float offset = Random.Range(0f, 360f);
            for (int i = 0; i < shockwaveBullets; i++)
            {
                float angle = (offset + 360f * i / Mathf.Max(1, shockwaveBullets)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                FireProjectile(necklaceBullet, from + dir * 0.6f, dir, shockwaveSpeed,
                               data.AttackDamage * shockwaveDamageMultiplier, bulletLifetime);
            }
        }

        /// <summary>Blobs at the player one after another, each following until lobLock before it lands.</summary>
        private void LobBlobs(int count)
        {
            if (!HasTarget)
                return;
            for (int i = 0; i < count; i++)
            {
                float delay = lobDelay + i * lobSpacing;
                blobs.Add(TargetPosition, lobRadius, delay, data.AttackDamage * lobDamageMultiplier, lobKnockback, delay - lobLock);
            }
        }

        /// <summary>Phase 2: blobs over random spots of the arena, and a few on the player.</summary>
        private void GlueRain()
        {
            Bounds b = ArenaBounds();
            float damage = data.AttackDamage * rainDamageMultiplier;
            for (int i = 0; i < rainScatter; i++)
            {
                var spot = new Vector2(Random.Range(b.min.x + 2f, b.max.x - 2f), Random.Range(b.min.y + 2f, b.max.y - 2f));
                blobs.Add(spot, rainRadius, rainDelay + Random.Range(0f, rainSpread), damage, lobKnockback);
            }
            if (!HasTarget)
                return;
            for (int i = 0; i < rainOnPlayer; i++)
            {
                float delay = rainDelay + i * rainSpread;
                blobs.Add(TargetPosition, rainRadius, delay, damage, lobKnockback, delay - lobLock);
            }
        }

        private Vector2 SlamSpot()
        {
            Vector2 toTarget = TargetPosition - Position;
            Vector2 spot = Position + Vector2.ClampMagnitude(toTarget, slamReach);
            return ClampToArena(spot, 1f);
        }

        // ---------- Necklaces ----------

        private SpriteRenderer CreateNecklaceVisual(int index)
        {
            var go = new GameObject($"{name} Necklace {index}");
            go.transform.localScale = Vector3.one * necklaceSize;
            var sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = necklaceSprite;
            sprite.color = necklaceColor;
            sprite.sortingOrder = necklaceSortingOrder;
            go.SetActive(false);
            return sprite;
        }

        private Vector2 OrbitPosition(int index)
        {
            float angle = (orbitAngle + 360f * index / Mathf.Max(1, necklaces.Count)) * Mathf.Deg2Rad;
            return Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * orbitRadius;
        }

        private void StartNecklaces()
        {
            necklacesSummoned = true;
            necklacesEndTime = Time.time + necklaceDuration;
            for (int i = 0; i < necklaces.Count; i++)
            {
                // Staggered so they fire one after another, not all at once.
                necklaces[i].NextShot = Time.time + necklaceAimTime + NecklaceInterval * i / necklaces.Count;
                necklaces[i].Visual.gameObject.SetActive(true);
                necklaces[i].Visual.transform.position = OrbitPosition(i);
            }
        }

        private void UpdateNecklaces()
        {
            if (necklaces.Count == 0 || !necklaces[0].Visual.gameObject.activeSelf)
                return;
            if (Time.time >= necklacesEndTime)
            {
                StopNecklaces();
                return;
            }

            orbitAngle += orbitSpeed * Time.deltaTime;
            for (int i = 0; i < necklaces.Count; i++)
            {
                Necklace n = necklaces[i];
                Vector2 position = OrbitPosition(i);
                n.Visual.transform.position = position;

                float untilShot = n.NextShot - Time.time;
                if (untilShot <= necklaceAimTime && HasTarget)
                {
                    // Track until halfway through the aim time, then lock.
                    if (untilShot > necklaceAimTime * 0.5f)
                    {
                        Vector2 to = TargetPosition - position;
                        n.AimDirection = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.down;
                    }
                    n.AimLine.Progress = 1f - Mathf.Clamp01(untilShot / necklaceAimTime);
                    n.AimLine.ShowLine(position, position + n.AimDirection * 6f, 0.08f);
                }
                if (untilShot <= 0f)
                {
                    n.AimLine.Hide();
                    FireProjectile(necklaceBullet, position, n.AimDirection, necklaceBulletSpeed,
                                   data.AttackDamage * necklaceDamageMultiplier, bulletLifetime);
                    n.NextShot = Time.time + NecklaceInterval;
                }
            }
        }

        private void StopNecklaces()
        {
            foreach (Necklace n in necklaces)
            {
                n.Visual.gameObject.SetActive(false);
                n.AimLine.Hide();
            }
        }

        protected override void OnBossDeath()
        {
            StopNecklaces();
            blobs.Clear();
        }
    }
}
