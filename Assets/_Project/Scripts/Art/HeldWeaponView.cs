using Game.Core;
using Game.Player;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// The item in the player's hand (on the aim pivot): shows the current weapon's Held Sprite (WeaponData, set from the
    /// art library) and swaps whenever the weapon changes (Q, 1 / 2, a pickup), through GameEvents.PlayerWeaponChanged.
    /// A weapon with no Held Sprite keeps whatever is showing.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class HeldWeaponView : MonoBehaviour
    {
        private SpriteRenderer sprite;

        /// <summary>The weapon whose sprite is showing.</summary>
        public WeaponData Shown { get; private set; }
        public Sprite Sprite => sprite != null ? sprite.sprite : null;

        private void Awake() => sprite = GetComponent<SpriteRenderer>();
        private void OnEnable() => GameEvents.PlayerWeaponChanged += Show;
        private void OnDisable() => GameEvents.PlayerWeaponChanged -= Show;

        private void Start()
        {
            var loadout = GetComponentInParent<PlayerLoadout>();
            if (loadout != null && loadout.CurrentWeapon != null)
                Show(loadout.CurrentWeapon);
        }

        private void Show(WeaponData weapon)
        {
            if (weapon == null || weapon.HeldSprite == null || sprite == null)
                return;
            sprite.sprite = weapon.HeldSprite;
            sprite.flipX = weapon.HeldSpriteFlipX;
            Shown = weapon;
        }
    }
}
