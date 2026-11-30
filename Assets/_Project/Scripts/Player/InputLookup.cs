using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Resolves an input action: the InputActionReference if one is assigned, otherwise the action of that
    /// name in the project-wide actions (InputSystem.actions), e.g. "Player/Special".
    /// Use once in Awake and keep the result.
    /// </summary>
    public static class InputLookup
    {
        public static InputAction Resolve(InputActionReference reference, string fallbackPath)
        {
            InputAction action = reference != null ? reference.action : null;
            if (action == null && !string.IsNullOrEmpty(fallbackPath) && InputSystem.actions != null)
                action = InputSystem.actions.FindAction(fallbackPath);
            return action;
        }

        /// <summary>Project-wide actions are enabled automatically; this covers actions from another asset.</summary>
        public static void EnableIfNeeded(InputAction action)
        {
            if (action != null && !action.enabled && (action.actionMap == null || action.actionMap.enabled))
                action.Enable();
        }

        public static bool Pressed(InputAction action) => action != null && action.WasPressedThisFrame();
        public static bool Held(InputAction action) => action != null && action.IsPressed();
    }
}
