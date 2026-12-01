using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Right-click special of the weapon in hand (WeaponData.SpecialType), with that weapon's cooldown.
    ///   Blink (Debugger "Step Over"): teleport toward the cursor up to specialRange, stopping at walls,
    ///         and damage every enemy on the path (path width = specialRadius). Short invincibility.
    ///   Leap (Knives "Pounce"): jump toward the cursor over leapDuration (invincible), then damage
    ///         everything within specialRadius of the landing spot.
    ///   Wave (Noonveil "Transient Noonlight"): fires the weapon's Projectile Prefab (a glowing wave that passes
    ///         through enemies) toward the cursor at Projectile Speed; it travels specialRange.
    /// Damage = specialDamage x Damage x SpecialDamage stats (can crit).
    /// The cooldown is shared: swapping weapons doesn't reset it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerMovement), typeof(PlayerLoadout))]
    public class PlayerSpecial : MonoBehaviour
    {
        [Tooltip("Player/Special from the project-wide InputSystem_Actions asset (right mouse button).")]
        [SerializeField] private InputActionReference specialAction;

        [Header("Blink")]
        [SerializeField, Min(0f)] private float blinkInvincibility = 0.3f;
        [Tooltip("Roughly the player's collider radius, so a blink never ends inside a wall.")]
        [SerializeField, Min(0f)] private float bodyRadius = 0.45f;
        [Tooltip("Shortest blink, used when the cursor is right on top of the player.")]
        [SerializeField, Min(0f)] private float minDistance = 1.5f;

        [Header("Leap")]
        [SerializeField, Min(0.05f)] private float leapDuration = 0.3f;
        [SerializeField, Min(0f)] private float leapLandingInvincibility = 0.15f;
        [Tooltip("How much bigger the player looks at the top of the leap.")]
        [SerializeField, Min(1f)] private float leapScale = 1.35f;

        [Header("Wave")]
        [Tooltip("How far in front of the player the wave starts.")]
        [SerializeField, Min(0f)] private float waveSpawnOffset = 0.9f;

        [Header("Visuals (optional)")]
        [Tooltip("Stretched sprite shown along the blink path for a moment.")]
        [SerializeField] private SpriteRenderer blinkPathVisual;
        [Tooltip("Circle sprite shown where a leap lands.")]
        [SerializeField] private SpriteRenderer landingVisual;
        [SerializeField, Min(0.01f)] private float visualTime = 0.15f;

        private Rigidbody2D body;
        private PlayerMovement movement;
        private PlayerLoadout loadout;
        private PlayerDash dash;
        private PlayerAim aim;
        private Health health;
        private PlayerStatsHolder statsHolder;
        private InputAction special;

        private float readyTime;
        private float cooldownLength = 1f;
        private bool leaping;
        private float leapTimer;
        private Vector2 leapVelocity;
        private WeaponData leapWeapon;
        private Vector3 baseScale;
        private float hideVisualsTime;
        private readonly HashSet<IDamageable> hitOnce = new HashSet<IDamageable>();

        /// <summary>Raised when a special starts, with the weapon whose special it was.</summary>
        public event Action<WeaponData> SpecialUsed;

        public bool IsLeaping => leaping;
        public bool IsReady => Time.time >= readyTime;
        /// <summary>0 right after use, 1 when ready.</summary>
        public float CooldownProgress => IsReady ? 1f : 1f - (readyTime - Time.time) / Mathf.Max(0.01f, cooldownLength);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            movement = GetComponent<PlayerMovement>();
            loadout = GetComponent<PlayerLoadout>();
            dash = GetComponent<PlayerDash>();
            aim = GetComponent<PlayerAim>();
            health = GetComponent<Health>();
            statsHolder = GetComponent<PlayerStatsHolder>();
            special = InputLookup.Resolve(specialAction, "Player/Special");
            baseScale = transform.localScale;

            // The effects stay where they happened, so they must not move with the player.
            Detach(blinkPathVisual);
            Detach(landingVisual);
        }

        private void OnEnable() => InputLookup.EnableIfNeeded(special);

        private void OnDisable()
        {
            if (leaping)
                EndLeap(false);
        }

        private void OnDestroy()
        {
            if (blinkPathVisual != null) Destroy(blinkPathVisual.gameObject);
            if (landingVisual != null) Destroy(landingVisual.gameObject);
        }

        private void Update()
        {
            if (Time.time >= hideVisualsTime)
            {
                SetVisual(blinkPathVisual, false);
                SetVisual(landingVisual, false);
            }

            if (health != null && health.IsDead)
                return;
            if (InputLookup.Pressed(special))
                TryUse();
        }

        private void FixedUpdate()
        {
            if (!leaping)
                return;
            body.linearVelocity = leapVelocity;
            leapTimer -= Time.fixedDeltaTime;
            float t = 1f - Mathf.Clamp01(leapTimer / leapDuration);
            transform.localScale = baseScale * Mathf.Lerp(1f, leapScale, Mathf.Sin(t * Mathf.PI));
            if (leapTimer <= 0f)
                EndLeap(true);
        }

        /// <summary>Uses the special of the weapon in hand if it is off cooldown. Returns true if it did.</summary>
        public bool TryUse()
        {
            WeaponData weapon = loadout.CurrentWeapon;
            if (weapon == null || weapon.SpecialType == WeaponSpecial.None)
                return false;
            if (!IsReady || leaping || (dash != null && dash.IsDashing))
                return false;

            bool used;
            switch (weapon.SpecialType)
            {
                case WeaponSpecial.Blink: used = Blink(weapon); break;
                case WeaponSpecial.Leap: used = StartLeap(weapon); break;
                case WeaponSpecial.Wave: used = FireWave(weapon); break;
                default: used = false; break;
            }
            if (!used)
                return false;
            cooldownLength = Mathf.Max(0.01f, weapon.SpecialCooldown);
            readyTime = Time.time + cooldownLength;
            SpecialUsed?.Invoke(weapon);
            return true;
        }

        // ---------- Blink ----------

        private bool Blink(WeaponData weapon)
        {
            Vector2 origin = body.position;
            Vector2 dir = AimDirection();
            float distance = WantedDistance(weapon, origin);

            // Stop before the first wall (solid collider that isn't something we can hurt).
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(origin, bodyRadius, dir, distance))
            {
                if (IsObstacle(hit.collider))
                {
                    distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.05f));
                    break;
                }
            }
            if (distance < 0.1f)
                return false; // pressed against a wall

            // Damage everything on the path.
            hitOnce.Clear();
            float pathWidth = Mathf.Max(0.1f, weapon.SpecialRadius);
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(origin, pathWidth * 0.5f, dir, distance))
                TryDamage(hit.collider, weapon, dir);

            Vector2 end = origin + dir * distance;
            body.position = end;
            transform.position = end;
            body.linearVelocity = Vector2.zero;
            if (health != null)
                health.SetInvincibleFor(blinkInvincibility);

            if (blinkPathVisual != null)
            {
                Transform t = blinkPathVisual.transform;
                t.position = (origin + end) * 0.5f;
                t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                t.localScale = new Vector3(distance, pathWidth, 1f);
                ShowVisual(blinkPathVisual);
            }
            return true;
        }

        // ---------- Leap ----------

        private bool StartLeap(WeaponData weapon)
        {
            Vector2 origin = body.position;
            Vector2 dir = AimDirection();
            float distance = WantedDistance(weapon, origin);
            leapWeapon = weapon;
            leapVelocity = dir * (distance / leapDuration);
            leapTimer = leapDuration;
            leaping = true;
            movement.InputEnabled = false;
            if (health != null)
                health.SetInvincibleFor(leapDuration + leapLandingInvincibility);
            return true;
        }

        private void EndLeap(bool land)
        {
            leaping = false;
            transform.localScale = baseScale;
            body.linearVelocity = Vector2.zero;
            movement.InputEnabled = true;
            if (!land || leapWeapon == null)
                return;

            Vector2 center = body.position;
            float radius = Mathf.Max(0.1f, leapWeapon.SpecialRadius);
            hitOnce.Clear();
            foreach (Collider2D col in Physics2D.OverlapCircleAll(center, radius))
            {
                Vector2 away = (Vector2)col.transform.position - center;
                TryDamage(col, leapWeapon, away.sqrMagnitude > 0.0001f ? away.normalized : AimDirection());
            }

            if (landingVisual != null)
            {
                landingVisual.transform.position = center;
                landingVisual.transform.localScale = Vector3.one * radius * 2f;
                ShowVisual(landingVisual);
            }
        }

        // ---------- Wave ----------

        private bool FireWave(WeaponData weapon)
        {
            if (weapon.ProjectilePrefab == null)
            {
                Debug.LogWarning($"{weapon.name}: the Wave special needs a Projectile Prefab.", this);
                return false;
            }
            Vector2 dir = AimDirection();
            bool crit = UnityEngine.Random.value < Stat(StatType.CritChance, 0f);
            float damage = weapon.SpecialDamage * Stat(StatType.Damage, 1f) * Stat(StatType.SpecialDamage, 1f);
            if (crit)
                damage *= Stat(StatType.CritMultiplier, 2f);
            var hit = new DamageInfo(damage, Team.Player, gameObject, dir, weapon.Knockback * 2f * Stat(StatType.Knockback, 1f), crit);

            float speed = Mathf.Max(0.1f, weapon.ProjectileSpeed);
            Projectile wave = ProjectilePool.Spawn(weapon.ProjectilePrefab, body.position + dir * waveSpawnOffset);
            if (wave == null)
                return false;
            wave.Launch(hit, dir * speed, weapon.SpecialRange / speed);
            return true;
        }

        // ---------- Helpers ----------

        private void TryDamage(Collider2D col, WeaponData weapon, Vector2 dir)
        {
            if (col == null || col.transform.IsChildOf(transform))
                return;
            var target = col.GetComponentInParent<IDamageable>();
            if (target == null || target.IsDead || target.Team == Team.Player || !hitOnce.Add(target))
                return;

            bool crit = UnityEngine.Random.value < Stat(StatType.CritChance, 0f);
            float damage = weapon.SpecialDamage * Stat(StatType.Damage, 1f) * Stat(StatType.SpecialDamage, 1f);
            if (crit)
                damage *= Stat(StatType.CritMultiplier, 2f);
            float knockback = weapon.Knockback * 2f * Stat(StatType.Knockback, 1f);
            target.TakeDamage(new DamageInfo(damage, Team.Player, gameObject, dir, knockback, crit));
        }

        private bool IsObstacle(Collider2D col)
        {
            if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                return false;
            return col.GetComponentInParent<IDamageable>() == null;
        }

        private Vector2 AimDirection() => aim != null ? aim.AimDirection : Vector2.right;

        /// <summary>Toward the cursor, capped at the weapon's range, at least minDistance.</summary>
        private float WantedDistance(WeaponData weapon, Vector2 origin)
        {
            float toCursor = aim != null ? Vector2.Distance(origin, aim.AimPoint) : weapon.SpecialRange;
            return Mathf.Clamp(toCursor, Mathf.Min(minDistance, weapon.SpecialRange), weapon.SpecialRange);
        }

        private float Stat(StatType stat, float fallback) =>
            statsHolder != null ? statsHolder.Stats.Get(stat) : fallback;

        private void ShowVisual(SpriteRenderer visual)
        {
            SetVisual(visual, true);
            hideVisualsTime = Time.time + visualTime;
        }

        private static void SetVisual(SpriteRenderer visual, bool on)
        {
            if (visual != null && visual.gameObject.activeSelf != on)
                visual.gameObject.SetActive(on);
        }

        private static void Detach(SpriteRenderer visual)
        {
            if (visual == null)
                return;
            visual.transform.SetParent(null, true);
            visual.gameObject.SetActive(false);
        }
    }
}
