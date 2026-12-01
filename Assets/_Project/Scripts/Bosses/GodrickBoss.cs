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
    /// Phase 2 (BossBase) at 50% HP: red tint, faster telegraphs and cooldowns, Fire Breath joins (twice as likely).
    /// Death: necklaces vanish, BossDefeated + RoomCleared (BossBase).
    /// </summary>
    public class GodrickBoss : BossBase
    {
        private enum Attack
        {
            AxeSlam,
            Sweep,
            Necklaces,
            FireBreath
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
        [SerializeField, Min(0.1f)] private float necklaceDuration = 7f;
        [SerializeField, Min(0.1f)] private float orbitRadius = 2.8f;
        [Tooltip("Degrees per second.")]
        [SerializeField] private float orbitSpeed = 70f;
        [Tooltip("Seconds between shots of one necklace.")]
        [SerializeField, Min(0.2f)] private float necklaceFireInterval = 2f;
        [Tooltip("The aim line shows this long before each necklace shot.")]
        [SerializeField, Min(0.05f)] private float necklaceAimTime = 0.5f;
        [SerializeField] private Projectile necklaceBullet;
        [SerializeField, Min(0f)] private float necklaceBulletSpeed = 9f;
        [SerializeField, Range(0f, 2f)] private float necklaceDamageMultiplier = 0.7f;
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
        [SerializeField, Range(0f, 2f)] private float fireDamageMultiplier = 0.35f;

        [SerializeField, Min(0f)] private float bulletLifetime = 3f;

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
            if (!Health.IsDead)
                UpdateNecklaces();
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
                    default: return PhaseTelegraph(breathTelegraph);
                }
            }
        }

        private Attack ChooseAttack()
        {
            var options = new List<Attack> { Attack.AxeSlam, Attack.Sweep };
            if (!NecklacesActive)
                options.Add(Attack.Necklaces);
            if (InPhase2)
            {
                options.Add(Attack.FireBreath);
                options.Add(Attack.FireBreath);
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
            necklacesEndTime = Time.time + necklaceDuration;
            for (int i = 0; i < necklaces.Count; i++)
            {
                // Staggered so they fire one after another, not all at once.
                necklaces[i].NextShot = Time.time + necklaceAimTime + necklaceFireInterval * i / necklaces.Count;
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
                    n.NextShot = Time.time + necklaceFireInterval;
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

        protected override void OnBossDeath() => StopNecklaces();
    }
}
