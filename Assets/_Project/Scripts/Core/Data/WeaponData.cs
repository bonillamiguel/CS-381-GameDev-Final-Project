using UnityEngine;

namespace Game.Core
{
    public enum WeaponKind
    {
        Ranged,
        Melee
    }

    /// <summary>What the right-click special does. Add new entries at the END only.</summary>
    public enum WeaponSpecial
    {
        None = 0,
        Blink = 1, // Debugger "Step Over": teleport toward the cursor, hurting enemies on the way
        Leap = 2,  // Knives "Pounce": jump toward the cursor, hurting enemies where you land
        Wave = 3,  // Noonveil "Transient Noonlight": fires the weapon's Projectile Prefab as a wave that passes through enemies
    }

    /// <summary>
    /// All tunable numbers for one weapon. Damage here is the base value;
    /// the player's Damage / RangedDamage / MeleeDamage stats multiply it.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon_", menuName = "Unprompted/Weapon")]
    public class WeaponData : ScriptableObject
    {
        [Header("Display")]
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField] private Sprite icon;
        [Tooltip("What the player holds on the aim pivot, drawn pointing right (+X). Set by Tools > Art > Apply Art Library " +
                 "from the art library (weapon.<name>.held); empty keeps the previous weapon's look.")]
        [SerializeField] private Sprite heldSprite;
        [Tooltip("Mirror the held sprite (e.g. a gun drawn pointing left).")]
        [SerializeField] private bool heldSpriteFlipX;
        [SerializeField] private WeaponKind kind = WeaponKind.Ranged;

        [Header("Primary attack (left click)")]
        [SerializeField, Min(0f)] private float damage = 10f;
        [Tooltip("Attacks per second. For burst weapons, bursts per second.")]
        [SerializeField, Min(0.01f)] private float attacksPerSecond = 3f;
        [SerializeField, Min(0f)] private float knockback = 2f;

        [Header("Ranged (and the Wave special's projectile)")]
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField, Min(0f)] private float projectileSpeed = 18f;
        [SerializeField, Min(0f)] private float projectileLifetime = 1.5f;
        [SerializeField, Min(1)] private int burstCount = 1;
        [SerializeField, Min(0f)] private float burstInterval = 0.06f;
        [Tooltip("0 = infinite ammo, no reload.")]
        [SerializeField, Min(0)] private int magazineSize = 12;
        [SerializeField, Min(0f)] private float reloadTime = 1.2f;

        [Header("Spread bloom (degrees)")]
        [SerializeField, Min(0f)] private float baseSpread = 2f;
        [SerializeField, Min(0f)] private float spreadPerShot = 1.5f;
        [SerializeField, Min(0f)] private float maxSpread = 12f;
        [Tooltip("Degrees per second the spread recovers when not firing.")]
        [SerializeField, Min(0f)] private float spreadRecovery = 20f;

        [Header("Melee")]
        [SerializeField, Min(0f)] private float meleeRange = 1.5f;
        [SerializeField, Range(0f, 360f)] private float meleeArc = 120f;
        [SerializeField, Min(1)] private int comboHits = 1;
        [Tooltip("Time after the last swing before the combo resets.")]
        [SerializeField, Min(0f)] private float comboResetTime = 0.6f;

        [Header("Special (right click)")]
        [SerializeField] private string specialName;
        [SerializeField, Min(0f)] private float specialCooldown = 4f;
        [SerializeField, Min(0f)] private float specialDamage = 20f;
        [SerializeField] private WeaponSpecial specialType = WeaponSpecial.None;
        [Tooltip("Blink or leap distance in world units. Wave: how far the wave travels.")]
        [SerializeField, Min(0f)] private float specialRange = 5f;
        [Tooltip("Width of the blink path / radius of the leap landing that deals damage.")]
        [SerializeField, Min(0f)] private float specialRadius = 1.5f;

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Sprite HeldSprite => heldSprite;
        public bool HeldSpriteFlipX => heldSpriteFlipX;
        public WeaponKind Kind => kind;
        public float Damage => damage;
        public float AttacksPerSecond => attacksPerSecond;
        public float Knockback => knockback;
        public GameObject ProjectilePrefab => projectilePrefab;
        public float ProjectileSpeed => projectileSpeed;
        public float ProjectileLifetime => projectileLifetime;
        public int BurstCount => burstCount;
        public float BurstInterval => burstInterval;
        public int MagazineSize => magazineSize;
        public float ReloadTime => reloadTime;
        public float BaseSpread => baseSpread;
        public float SpreadPerShot => spreadPerShot;
        public float MaxSpread => maxSpread;
        public float SpreadRecovery => spreadRecovery;
        public float MeleeRange => meleeRange;
        public float MeleeArc => meleeArc;
        public int ComboHits => comboHits;
        public float ComboResetTime => comboResetTime;
        public string SpecialName => specialName;
        public float SpecialCooldown => specialCooldown;
        public float SpecialDamage => specialDamage;
        public WeaponSpecial SpecialType => specialType;
        public float SpecialRange => specialRange;
        public float SpecialRadius => specialRadius;
    }
}
