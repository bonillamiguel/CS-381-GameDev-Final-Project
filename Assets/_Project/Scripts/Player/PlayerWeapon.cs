using System;
using System.Collections;
using Game.Combat;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Fires the equipped ranged WeaponData: hold Attack to shoot, Reload to reload (also automatic on empty).
    /// Spread blooms by spreadPerShot each shot up to maxSpread and recovers once you stop firing.
    /// Player stats scale it: Damage x RangedDamage, FireRate, ReloadTime, CritChance/CritMultiplier, Knockback,
    /// ProjectileHoming (bullets curve toward enemies).
    /// Ammo changes go out on GameEvents.PlayerAmmoChanged; reload progress on GameEvents.PlayerAbilityChanged
    /// (Id "reload": seconds left and total).
    /// Timing (fire rate, bursts, reload, spread) runs on PlayerClock, so slow motion doesn't slow the player's
    /// shooting; the bullets themselves keep full speed too (Projectile, player team).
    /// </summary>
    public class PlayerWeapon : MonoBehaviour
    {
        [SerializeField] private WeaponData startingWeapon;
        [Tooltip("Where projectiles spawn. Make it a child of AimPivot, just in front of the player.")]
        [SerializeField] private Transform muzzle;
        [Tooltip("Player/Attack from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference attackAction;
        [Tooltip("Player/Reload from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference reloadAction;

        private PlayerAim aim;
        private PlayerStatsHolder statsHolder;
        private Health health;

        private WeaponData weapon;
        private int ammo;
        private float nextFireTime;
        private float lastShotTime = float.NegativeInfinity;
        private float currentSpread;
        private bool firingBurst;
        private bool reloading; // set before the reload coroutine starts, so IsReloading is already true inside it
        private float reloadStartTime;
        private float reloadDuration;
        private readonly AbilityStatusSender reloadStatus = new AbilityStatusSender();

        /// <summary>Raised for every projectile fired, with its direction. For muzzle flash, sound, recoil.</summary>
        public event Action<Vector2> Fired;
        /// <summary>Where shots leave from (muzzle flash).</summary>
        public Transform Muzzle => muzzle != null ? muzzle : transform;
        public event Action ReloadStarted;
        public event Action ReloadFinished;

        public WeaponData Weapon => weapon;
        public int Ammo => ammo;
        public bool IsReloading => reloading;
        public float CurrentSpread => currentSpread;
        public float ReloadProgress => IsReloading ? Mathf.Clamp01((PlayerClock.Time - reloadStartTime) / reloadDuration) : 0f;
        /// <summary>Seconds until the reload finishes (0 when not reloading).</summary>
        public float ReloadSecondsLeft => IsReloading ? Mathf.Max(0f, reloadStartTime + reloadDuration - PlayerClock.Time) : 0f;
        public float ReloadDuration => reloadDuration;
        private bool InfiniteAmmo => weapon != null && weapon.MagazineSize <= 0;
        private bool IsDead => health != null && health.IsDead;
        private bool CanUseWeapon => weapon != null && weapon.Kind == WeaponKind.Ranged && !IsDead;

        private void Awake()
        {
            aim = GetComponent<PlayerAim>();
            statsHolder = GetComponent<PlayerStatsHolder>();
            health = GetComponent<Health>();
            if (muzzle == null)
                muzzle = transform;
        }

        private void Start()
        {
            SetWeapon(startingWeapon);
        }

        private void OnEnable()
        {
            EnableAction(attackAction);
            EnableAction(reloadAction);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            reloading = false;
            firingBurst = false;
            reloadStatus.Hide(PlayerAbilityStatus.ReloadId);
        }

        /// <summary>Equips a weapon with a full magazine. Melee weapons are handled by another component.</summary>
        public void SetWeapon(WeaponData newWeapon)
        {
            StopAllCoroutines();
            reloading = false;
            firingBurst = false;
            weapon = newWeapon;
            if (weapon != null && weapon.Kind != WeaponKind.Ranged)
                Debug.LogWarning($"PlayerWeapon only fires ranged weapons; {weapon.name} is {weapon.Kind}.", this);
            ammo = weapon != null ? weapon.MagazineSize : 0;
            currentSpread = weapon != null ? weapon.BaseSpread : 0f;
            nextFireTime = 0f;
            SendAmmo();
            SendReload();
        }

        private void Update()
        {
            SendReload();
            if (!CanUseWeapon)
                return;

            RecoverSpread();

            if (Pressed(reloadAction))
                TryReload();

            if (Held(attackAction))
                TryFire();
        }

        /// <summary>Fires one shot (or burst) if able. Starts a reload when the magazine is empty.</summary>
        public bool TryFire()
        {
            if (!CanUseWeapon || firingBurst || IsReloading || PlayerClock.Time < nextFireTime)
                return false;
            if (!InfiniteAmmo && ammo <= 0)
            {
                TryReload();
                return false;
            }

            nextFireTime = PlayerClock.Time + 1f / Mathf.Max(0.01f, weapon.AttacksPerSecond * Stat(StatType.FireRate, 1f));
            if (weapon.BurstCount > 1)
                StartCoroutine(FireBurst());
            else
                FireOne();
            return true;
        }

        public bool TryReload()
        {
            if (!CanUseWeapon || InfiniteAmmo || IsReloading || firingBurst || ammo >= weapon.MagazineSize)
                return false;
            reloading = true;
            StartCoroutine(Reload());
            return true;
        }

        private IEnumerator FireBurst()
        {
            firingBurst = true;
            for (int i = 0; i < weapon.BurstCount; i++)
            {
                if (IsDead || (!InfiniteAmmo && ammo <= 0))
                    break;
                FireOne();
                if (i < weapon.BurstCount - 1)
                    yield return WaitPlayerSeconds(weapon.BurstInterval);
            }
            firingBurst = false;
            if (!InfiniteAmmo && ammo <= 0)
                TryReload();
        }

        private IEnumerator Reload()
        {
            reloadStartTime = PlayerClock.Time;
            reloadDuration = Mathf.Max(0.01f, weapon.ReloadTime * Stat(StatType.ReloadTime, 1f));
            ReloadStarted?.Invoke();
            SendAmmo();
            SendReload();
            yield return WaitPlayerSeconds(reloadDuration);
            ammo = weapon.MagazineSize;
            reloading = false;
            ReloadFinished?.Invoke();
            SendAmmo();
            SendReload();
        }

        /// <summary>Like WaitForSeconds, but on PlayerClock (not slowed by slow motion).</summary>
        private static IEnumerator WaitPlayerSeconds(float seconds)
        {
            float end = PlayerClock.Time + seconds;
            while (PlayerClock.Time < end)
                yield return null;
        }

        private void SendReload() => reloadStatus.Send(new PlayerAbilityStatus
        {
            Id = PlayerAbilityStatus.ReloadId,
            KeyHint = "R",
            Visible = IsReloading,
            SecondsLeft = ReloadSecondsLeft,
            TotalSeconds = IsReloading ? reloadDuration : 0f,
        });

        private void FireOne()
        {
            if (weapon.ProjectilePrefab == null)
            {
                Debug.LogWarning($"{weapon.name} has no Projectile Prefab.", this);
                return;
            }

            Vector2 aimDir = aim != null ? aim.AimDirection : (Vector2)muzzle.right;
            float offset = UnityEngine.Random.Range(-currentSpread, currentSpread) * 0.5f;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * aimDir;

            bool crit = UnityEngine.Random.value < Stat(StatType.CritChance, 0f);
            float damage = weapon.Damage * Stat(StatType.Damage, 1f) * Stat(StatType.RangedDamage, 1f);
            if (crit)
                damage *= Stat(StatType.CritMultiplier, 2f);
            var hit = new DamageInfo(damage, Team.Player, gameObject, dir,
                                     weapon.Knockback * Stat(StatType.Knockback, 1f), crit);

            Projectile projectile = ProjectilePool.Spawn(weapon.ProjectilePrefab, muzzle.position);
            if (projectile != null)
            {
                projectile.Launch(hit, dir * weapon.ProjectileSpeed, weapon.ProjectileLifetime);
                projectile.SetHoming(Stat(StatType.ProjectileHoming, 0f)); // Smart-ish Link
            }
            else
                Debug.LogWarning($"{weapon.ProjectilePrefab.name} has no Projectile component.", this);

            if (!InfiniteAmmo)
                ammo--;
            lastShotTime = PlayerClock.Time;
            currentSpread = Mathf.Min(weapon.MaxSpread, currentSpread + weapon.SpreadPerShot);
            Fired?.Invoke(dir);
            SendAmmo();

            if (!InfiniteAmmo && ammo <= 0 && !firingBurst)
                TryReload();
        }

        /// <summary>Spread only recovers once you stop firing (longer than one shot interval since the last shot).</summary>
        private void RecoverSpread()
        {
            float interval = 1f / Mathf.Max(0.01f, weapon.AttacksPerSecond * Stat(StatType.FireRate, 1f));
            if (PlayerClock.Time - lastShotTime > interval)
                currentSpread = Mathf.MoveTowards(currentSpread, weapon.BaseSpread, weapon.SpreadRecovery * PlayerClock.DeltaTime);
        }

        private float Stat(StatType stat, float fallback) =>
            statsHolder != null ? statsHolder.Stats.Get(stat) : fallback;

        private void SendAmmo() =>
            GameEvents.RaisePlayerAmmoChanged(ammo, weapon != null ? weapon.MagazineSize : 0, IsReloading);

        private static void EnableAction(InputActionReference reference)
        {
            if (reference != null && reference.action != null && !reference.action.enabled)
                reference.action.Enable();
        }

        private static bool Pressed(InputActionReference reference) =>
            reference != null && reference.action != null && reference.action.WasPressedThisFrame();

        private static bool Held(InputActionReference reference) =>
            reference != null && reference.action != null && reference.action.IsPressed();
    }
}
