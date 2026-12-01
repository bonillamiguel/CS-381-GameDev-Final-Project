using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// A weapon lying in a room. Walking over it adds the weapon to the player's PlayerLoadout and puts it in
    /// hand (GameEvents.PlayerWeaponChanged updates the HUD), then the pickup disappears. The RunManager carries
    /// the loadout into the next level. Needs a trigger Collider2D. The visual bobs and pulses so it reads as
    /// something to grab.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WeaponPickup : MonoBehaviour
    {
        [SerializeField] private WeaponData weapon;
        [Tooltip("Sprite that bobs up and down. Optional.")]
        [SerializeField] private Transform visual;
        [SerializeField, Min(0f)] private float bobHeight = 0.15f;
        [SerializeField, Min(0f)] private float bobSpeed = 2.5f;
        [SerializeField, Min(0f)] private float pulseAmount = 0.08f;

        private Vector3 visualBase;
        private Vector3 visualScale = Vector3.one;
        private bool taken;

        public WeaponData Weapon => weapon;

        private void Awake()
        {
            if (visual != null)
            {
                visualBase = visual.localPosition;
                visualScale = visual.localScale;
            }
            var trigger = GetComponent<Collider2D>();
            if (!trigger.isTrigger)
                Debug.LogWarning($"WeaponPickup '{name}': the collider should have Is Trigger ticked.", this);
        }

        private void Update()
        {
            if (visual == null)
                return;
            float t = Time.time * bobSpeed;
            visual.localPosition = visualBase + Vector3.up * Mathf.Sin(t) * bobHeight;
            visual.localScale = visualScale * (1f + Mathf.Sin(t * 2f) * pulseAmount);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || weapon == null)
                return;
            var loadout = other.GetComponentInParent<PlayerLoadout>();
            if (loadout == null)
                return;
            taken = true;
            loadout.AddWeapon(weapon, equip: true);
            Debug.Log($"[WeaponPickup] Picked up {weapon.DisplayName}.", this);
            Destroy(gameObject);
        }
    }
}
