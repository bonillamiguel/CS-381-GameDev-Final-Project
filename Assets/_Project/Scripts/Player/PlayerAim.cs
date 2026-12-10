using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Turns an aim pivot toward the mouse cursor in world space. Weapons should be children of the pivot
    /// and fire along its right (+X) axis, or read AimDirection / AimPoint directly.
    /// Rotates a child pivot instead of the player root so the body sprite stays upright.
    /// With a gamepad (stretch #10, Game.Controls.ControlScheme): aims where the right stick points; with the stick
    /// let go, where the player is walking (Aim Where Moving), else it keeps the last aim.
    /// </summary>
    public class PlayerAim : MonoBehaviour
    {
        [Tooltip("Child transform that rotates to face the cursor. Its +X axis points at the mouse.")]
        [SerializeField] private Transform aimPivot;
        [Tooltip("Camera used to convert the cursor to world space. Empty = the MainCamera-tagged camera.")]
        [SerializeField] private Camera aimCamera;
        [Tooltip("Optional sprite to flip so the character faces the side the cursor is on.")]
        [SerializeField] private SpriteRenderer bodySprite;
        [Tooltip("Ignore the cursor when it is closer than this to the pivot, so aim doesn't jitter.")]
        [SerializeField, Min(0f)] private float deadZone = 0.1f;

        [Header("Gamepad")]
        [Tooltip("The right stick has to be pushed this far (0..1) to aim.")]
        [SerializeField, Range(0f, 1f)] private float stickDeadZone = 0.25f;
        [Tooltip("With the right stick let go, aim where the left stick is walking.")]
        [SerializeField] private bool aimWhereMoving = true;
        [Tooltip("With a gamepad, AimPoint is this far along the aim (world units).")]
        [SerializeField, Min(0f)] private float stickAimDistance = 4f;
        [Tooltip("Player/Move, for Aim Where Moving. Empty = the project-wide actions' Player/Move.")]
        [SerializeField] private InputActionReference moveAction;

        private InputAction move;

        /// <summary>Normalized world-space direction from the pivot to the cursor.</summary>
        public Vector2 AimDirection { get; private set; } = Vector2.right;

        /// <summary>Cursor position in world space.</summary>
        public Vector2 AimPoint { get; private set; }

        /// <summary>Aim angle in degrees, 0 = right, counter-clockwise.</summary>
        public float AimAngle { get; private set; }

        private void Awake()
        {
            if (aimCamera == null)
                aimCamera = Camera.main;
            if (aimPivot == null)
                aimPivot = transform;
            move = InputLookup.Resolve(moveAction, "Player/Move");
        }

        private void Update()
        {
            if (Game.Controls.ControlScheme.UsingGamepad)
            {
                if (TryStick(out Vector2 direction))
                    Apply(direction);
                AimPoint = (Vector2)aimPivot.position + AimDirection * stickAimDistance;
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || aimCamera == null)
                return;

            Vector2 screen = mouse.position.ReadValue();
            Vector3 world = aimCamera.ScreenToWorldPoint(
                new Vector3(screen.x, screen.y, aimPivot.position.z - aimCamera.transform.position.z));
            AimPoint = world;

            Vector2 toCursor = AimPoint - (Vector2)aimPivot.position;
            if (toCursor.sqrMagnitude < deadZone * deadZone)
                return;
            Apply(toCursor.normalized);
        }

        /// <summary>The right stick's direction, or (Aim Where Moving) the walking direction. False if neither is pushed.</summary>
        private bool TryStick(out Vector2 direction)
        {
            direction = Vector2.zero;
            Gamepad pad = Gamepad.current;
            Vector2 stick = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
            if (stick.magnitude >= stickDeadZone)
            {
                direction = stick.normalized;
                return true;
            }
            Vector2 walk = aimWhereMoving && move != null ? move.ReadValue<Vector2>() : Vector2.zero;
            if (walk.magnitude >= stickDeadZone)
            {
                direction = walk.normalized;
                return true;
            }
            return false;
        }

        private void Apply(Vector2 direction)
        {
            AimDirection = direction;
            AimAngle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
            if (aimPivot != transform)
                aimPivot.rotation = Quaternion.Euler(0f, 0f, AimAngle);

            if (bodySprite != null)
                bodySprite.flipX = AimDirection.x < 0f;
        }
    }
}
