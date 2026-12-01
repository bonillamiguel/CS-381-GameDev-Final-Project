using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Hub
{
    /// <summary>
    /// Him in the Hub: walks with the project's Player/Move action (WASD / arrows), nothing else (no weapons in his
    /// apartment). Stops while the game is paused (menus, dialogue), since GamePause turns the Player map off.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class HubWalker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 5f;

        private Rigidbody2D body;
        private InputAction move;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            move = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
        }

        private void OnEnable()
        {
            if (move != null && !GamePause.PlayerInputLocked)
                move.actionMap?.Enable();
        }

        private void FixedUpdate()
        {
            Vector2 input = move != null && move.enabled ? move.ReadValue<Vector2>() : Vector2.zero;
            body.linearVelocity = Vector2.ClampMagnitude(input, 1f) * speed;
        }
    }
}
