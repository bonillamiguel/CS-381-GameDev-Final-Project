using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Forwards the player scripts' local events to GameEvents, so audio, HUD and effects can listen
    /// without a reference to the player: PlayerWeapon.Fired -> GameEvents.PlayerAttacked,
    /// PlayerDash.Dashed -> GameEvents.PlayerDashed.
    /// (PlayerMelee raises PlayerAttacked itself.)
    /// </summary>
    public class PlayerEventRelay : MonoBehaviour
    {
        private PlayerWeapon ranged;
        private PlayerDash dash;

        private void Awake()
        {
            ranged = GetComponent<PlayerWeapon>();
            dash = GetComponent<PlayerDash>();
        }

        private void OnEnable()
        {
            if (ranged != null)
                ranged.Fired += HandleFired;
            if (dash != null)
                dash.Dashed += GameEvents.RaisePlayerDashed;
        }

        private void OnDisable()
        {
            if (ranged != null)
                ranged.Fired -= HandleFired;
            if (dash != null)
                dash.Dashed -= GameEvents.RaisePlayerDashed;
        }

        private void HandleFired(Vector2 direction) => GameEvents.RaisePlayerAttacked(ranged.Weapon);
    }
}
