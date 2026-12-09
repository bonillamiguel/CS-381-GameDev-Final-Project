using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Game.Controls
{
    /// <summary>
    /// Which kind of controls the player is using right now (stretch #10): a gamepad, or the keyboard and mouse. Switches
    /// to the gamepad when a gamepad button is pressed or a stick or trigger is pushed past Stick Threshold, and back
    /// when a key is pressed, the mouse is clicked or moved by Mouse Move Threshold pixels, or the last gamepad is
    /// unplugged. Read by the prompts (InputPrompts), the menus' selection (GamepadSelection), the aim (PlayerAim) and the
    /// controls panels. The thresholds are set by the InputPrompts component (its serialized fields).
    /// </summary>
    public static class ControlScheme
    {
        public static bool UsingGamepad { get; private set; }

        /// <summary>Raised with the new value when it changes.</summary>
        public static event Action<bool> Changed;

        /// <summary>How far a stick or trigger has to move to count as using the gamepad (0..1).</summary>
        public static float StickThreshold { get; set; } = 0.35f;

        /// <summary>How far (pixels, in one event) the mouse has to move to count as using the mouse.</summary>
        public static float MouseMoveThreshold { get; set; } = 4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            UsingGamepad = false;
            Changed = null;
            InputSystem.onEvent -= HandleEvent;
            InputSystem.onEvent += HandleEvent;
            InputSystem.onDeviceChange -= HandleDeviceChange;
            InputSystem.onDeviceChange += HandleDeviceChange;
        }

        private static void Set(bool gamepad)
        {
            if (UsingGamepad == gamepad)
                return;
            UsingGamepad = gamepad;
            Changed?.Invoke(gamepad);
        }

        private static void HandleEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>())
                return;
            if (device is Gamepad)
            {
                if (!UsingGamepad && Actuated(eventPtr, device, StickThreshold))
                    Set(true);
            }
            else if (device is Mouse mouse)
            {
                if (!UsingGamepad)
                    return;
                bool moved = mouse.delta.ReadValueFromEvent(eventPtr, out Vector2 delta) && delta.magnitude >= MouseMoveThreshold;
                bool clicked = mouse.leftButton.ReadValueFromEvent(eventPtr, out float left) && left > 0.5f ||
                               mouse.rightButton.ReadValueFromEvent(eventPtr, out float right) && right > 0.5f;
                if (moved || clicked)
                    Set(false);
            }
            else if (device is Keyboard)
            {
                if (UsingGamepad && Actuated(eventPtr, device, 0.5f))
                    Set(false);
            }
        }

        private static bool Actuated(InputEventPtr eventPtr, InputDevice device, float threshold)
        {
            foreach (InputControl _ in eventPtr.EnumerateChangedControls(device, threshold))
                return true;
            return false;
        }

        private static void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected) &&
                (Gamepad.all.Count == 0 || Gamepad.all.Count == 1 && Gamepad.all[0] == device))
                Set(false);
        }
    }
}
