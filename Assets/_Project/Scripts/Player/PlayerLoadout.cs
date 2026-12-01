using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// The weapons the player carries and which one is in hand. Next / Previous (2 or Q / 1, d-pad on
    /// a gamepad) cycle through them. Ranged weapons are fired by PlayerWeapon, melee weapons by
    /// PlayerMelee; only the one matching the weapon in hand is enabled.
    /// Raises GameEvents.PlayerWeaponChanged, and PlayerAmmoChanged so the HUD updates on a swap.
    /// </summary>
    [RequireComponent(typeof(PlayerWeapon), typeof(PlayerMelee))]
    public class PlayerLoadout : MonoBehaviour
    {
        [Tooltip("Weapons carried, in swap order. The first one is equipped at the start.")]
        [SerializeField] private List<WeaponData> weapons = new List<WeaponData>();
        [Tooltip("Player/Next from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference nextAction;
        [Tooltip("Player/Previous from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference previousAction;

        private PlayerWeapon ranged;
        private PlayerMelee melee;
        private Health health;
        private InputAction next, previous;
        private int index = -1;

        public WeaponData CurrentWeapon => index >= 0 && index < weapons.Count ? weapons[index] : null;
        public IReadOnlyList<WeaponData> Weapons => weapons;

        /// <summary>Raised after a swap, with the weapon now in hand.</summary>
        public event Action<WeaponData> WeaponChanged;
        /// <summary>Raised when the weapons carried or the one in hand change (pickups, swaps). For the HUD and build screen.</summary>
        public event Action LoadoutChanged;

        private void Awake()
        {
            ranged = GetComponent<PlayerWeapon>();
            melee = GetComponent<PlayerMelee>();
            health = GetComponent<Health>();
            next = InputLookup.Resolve(nextAction, "Player/Next");
            previous = InputLookup.Resolve(previousAction, "Player/Previous");
        }

        private void OnEnable()
        {
            InputLookup.EnableIfNeeded(next);
            InputLookup.EnableIfNeeded(previous);
        }

        private void Start()
        {
            weapons.RemoveAll(w => w == null);
            if (weapons.Count > 0)
                Equip(0);
        }

        private void Update()
        {
            if (weapons.Count < 2 || (health != null && health.IsDead))
                return;
            if (InputLookup.Pressed(next))
                Equip(index + 1);
            else if (InputLookup.Pressed(previous))
                Equip(index - 1);
        }

        /// <summary>Equips the weapon at the index (wraps around).</summary>
        public void Equip(int newIndex)
        {
            if (weapons.Count == 0)
                return;
            index = ((newIndex % weapons.Count) + weapons.Count) % weapons.Count;
            WeaponData weapon = weapons[index];

            if (weapon.Kind == WeaponKind.Ranged)
            {
                melee.enabled = false;
                ranged.enabled = true;
                if (ranged.Weapon != weapon)
                    ranged.SetWeapon(weapon); // sends the ammo event itself
                else
                    GameEvents.RaisePlayerAmmoChanged(ranged.Ammo, weapon.MagazineSize, ranged.IsReloading);
            }
            else
            {
                ranged.enabled = false;
                melee.SetWeapon(weapon);
                melee.enabled = true;
                GameEvents.RaisePlayerAmmoChanged(0, 0, false); // melee: no ammo
            }

            WeaponChanged?.Invoke(weapon);
            GameEvents.RaisePlayerWeaponChanged(weapon);
            LoadoutChanged?.Invoke();
        }

        /// <summary>Adds a weapon (e.g. a pickup) and optionally equips it.</summary>
        public void AddWeapon(WeaponData weapon, bool equip)
        {
            if (weapon == null)
                return;
            if (!weapons.Contains(weapon))
            {
                weapons.Add(weapon);
                LoadoutChanged?.Invoke();
            }
            if (equip)
                Equip(weapons.IndexOf(weapon));
        }
    }
}
