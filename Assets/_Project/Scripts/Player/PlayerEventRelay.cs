using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Forwards the player scripts' local events to GameEvents, so audio, HUD and effects can listen
    /// without a reference to the player: PlayerWeapon.Fired -> GameEvents.PlayerAttacked.
    /// (PlayerMelee raises PlayerAttacked itself.)
    /// </summary>
    public class PlayerEventRelay : MonoBehaviour
    {
        private PlayerWeapon ranged;

        private void Awake()
        {
            ranged = GetComponent<PlayerWeapon>();
        }

        private void OnEnable()
        {
            if (ranged != null)
                ranged.Fired += HandleFired;
        }

        private void OnDisable()
        {
            if (ranged != null)
                ranged.Fired -= HandleFired;
        }

        private void HandleFired(Vector2 direction) => GameEvents.RaisePlayerAttacked(ranged.Weapon);
    }
}
