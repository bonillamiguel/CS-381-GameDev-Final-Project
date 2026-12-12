using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Swings the equipped melee WeaponData (Mantis Butter Knives). Hold Attack to keep swinging.
    /// Each swing hits every enemy inside meleeRange and within meleeArc of the aim direction, once, unless a wall
    /// is in the way (LineOfSight). Timing runs on PlayerClock, so slow motion doesn't slow the swings.
    /// Swings chain into a combo of comboHits; the last hit of the combo is the finisher (more damage and
    /// knockback, slightly longer recovery). The combo resets after comboResetTime without swinging.
    /// Player stats scale it: Damage x MeleeDamage, FireRate (swing speed), CritChance/CritMultiplier, Knockback.
    /// PlayerLoadout enables this only while a melee weapon is in hand.
    /// </summary>
    public class PlayerMelee : MonoBehaviour
    {
        [Tooltip("Player/Attack from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference attackAction;

        [Header("Combo finisher")]
        [SerializeField, Min(1f)] private float finisherDamageMultiplier = 1.75f;
        public float FinisherDamageMultiplier => finisherDamageMultiplier;

        [SerializeField, Min(1f)] private float finisherKnockbackMultiplier = 2.5f;
        [Tooltip("The finisher's recovery is this many times a normal swing interval.")]
        [SerializeField, Min(1f)] private float finisherRecoveryMultiplier = 1.6f;

        [Header("Visual (optional)")]
        [Tooltip("Sprite shown briefly in front of the player for each swing. It is switched on and off.")]
        [SerializeField] private SpriteRenderer slashVisual;
        [SerializeField, Min(0.01f)] private float slashShowTime = 0.09f;

        private PlayerAim aim;
        private PlayerStatsHolder statsHolder;
        private Health health;
        private InputAction attack;

        private WeaponData weapon;
        private int comboStep;
        private float nextSwingTime;
        private float lastSwingTime = float.NegativeInfinity;
        private float hideSlashTime;
        private bool flipSlash;
        private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();

        /// <summary>Raised on every swing with the combo step (0-based) and whether it was the finisher.</summary>
        public event Action<int, bool> Swung;

        public WeaponData Weapon => weapon;
        public int ComboStep => comboStep;

        private void Awake()
        {
            aim = GetComponent<PlayerAim>();
            statsHolder = GetComponent<PlayerStatsHolder>();
            health = GetComponent<Health>();
            attack = InputLookup.Resolve(attackAction, "Player/Attack");
            if (slashVisual != null)
                slashVisual.gameObject.SetActive(false);
        }

        private void OnEnable() => InputLookup.EnableIfNeeded(attack);

        private void OnDisable()
        {
            comboStep = 0;
            if (slashVisual != null)
                slashVisual.gameObject.SetActive(false);
        }

        public void SetWeapon(WeaponData newWeapon)
        {
            weapon = newWeapon;
            comboStep = 0;
            if (weapon != null && weapon.Kind != WeaponKind.Melee)
                Debug.LogWarning($"PlayerMelee only swings melee weapons; {weapon.name} is {weapon.Kind}.", this);
        }

        private void Update()
        {
            if (slashVisual != null && slashVisual.gameObject.activeSelf && PlayerClock.Time >= hideSlashTime)
                slashVisual.gameObject.SetActive(false);

            if (weapon == null || weapon.Kind != WeaponKind.Melee || (health != null && health.IsDead))
                return;

            if (PlayerClock.Time - lastSwingTime > weapon.ComboResetTime)
                comboStep = 0;

            if (InputLookup.Held(attack) && PlayerClock.Time >= nextSwingTime)
                Swing();
        }

        /// <summary>Does one swing of the combo right now (ignores the swing timer).</summary>
        public void Swing()
        {
            int hits = Mathf.Max(1, weapon.ComboHits);
            bool finisher = hits > 1 && comboStep == hits - 1;
            float interval = 1f / Mathf.Max(0.01f, weapon.AttacksPerSecond * Stat(StatType.FireRate, 1f));
            nextSwingTime = PlayerClock.Time + interval * (finisher ? finisherRecoveryMultiplier : 1f);
            lastSwingTime = PlayerClock.Time;

            Vector2 origin = transform.position;
            Vector2 dir = aim != null ? aim.AimDirection : Vector2.right;
            DealDamage(origin, dir, finisher);
            ShowSlash(origin, dir, finisher);

            Swung?.Invoke(comboStep, finisher);
            GameEvents.RaisePlayerAttacked(weapon);
            comboStep = (comboStep + 1) % hits;
        }

        private void DealDamage(Vector2 origin, Vector2 dir, bool finisher)
        {
            hitThisSwing.Clear();
            float halfArc = weapon.MeleeArc * 0.5f;
            foreach (Collider2D col in Physics2D.OverlapCircleAll(origin, weapon.MeleeRange))
            {
                if (col.transform.IsChildOf(transform))
                    continue;
                var target = col.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target.Team == Team.Player || hitThisSwing.Contains(target))
                    continue;

                Vector2 toTarget = col.ClosestPoint(origin) - origin;
                if (toTarget.sqrMagnitude > 0.0001f && Vector2.Angle(dir, toTarget) > halfArc)
                    continue;
                if (!LineOfSight.CanReach(origin, col, transform))
                    continue; // behind a wall

                hitThisSwing.Add(target);
                bool crit = UnityEngine.Random.value < Stat(StatType.CritChance, 0f);
                float damage = weapon.Damage * Stat(StatType.Damage, 1f) * Stat(StatType.MeleeDamage, 1f);
                if (finisher)
                    damage *= finisherDamageMultiplier;
                if (crit)
                    damage *= Stat(StatType.CritMultiplier, 2f);
                float knockback = weapon.Knockback * Stat(StatType.Knockback, 1f) * (finisher ? finisherKnockbackMultiplier : 1f);
                Vector2 hitDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : dir;
                target.TakeDamage(new DamageInfo(damage, Team.Player, gameObject, hitDir, knockback, crit));
            }
        }

        private void ShowSlash(Vector2 origin, Vector2 dir, bool finisher)
        {
            if (slashVisual == null)
                return;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Transform t = slashVisual.transform;
            t.position = origin + dir * (weapon.MeleeRange * 0.55f);
            t.rotation = Quaternion.Euler(0f, 0f, angle);
            float size = weapon.MeleeRange * (finisher ? 1.3f : 1f);
            // Divide by the parent's scale so the slash is the same size however the player is scaled.
            Vector3 parentScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
            flipSlash = !flipSlash;
            t.localScale = new Vector3(size / Mathf.Max(0.01f, parentScale.x),
                                       (flipSlash ? size : -size) / Mathf.Max(0.01f, parentScale.y), 1f);
            slashVisual.gameObject.SetActive(true);
            hideSlashTime = PlayerClock.Time + slashShowTime;
        }

        private float Stat(StatType stat, float fallback) =>
            statsHolder != null ? statsHolder.Stats.Get(stat) : fallback;

        private void OnDrawGizmosSelected()
        {
            if (weapon == null)
                return;
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, weapon.MeleeRange);
        }
    }
}
