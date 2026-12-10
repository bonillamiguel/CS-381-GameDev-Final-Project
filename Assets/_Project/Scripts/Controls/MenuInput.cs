using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Game.Controls
{
    /// <summary>
    /// The menu keys (stretch #10), each from the keyboard or any gamepad, for "was it pressed this frame" checks in
    /// Update. Menus move and click through the EventSystem (arrows / stick / d-pad, Enter / A); these are the rest:
    ///   Pause   Esc, Start                (opens the pause menu)
    ///   Back    Esc, B, Start             (closes a menu or goes back a panel)
    ///   Build   Tab, View (Select)        (the build screen)
    ///   Reroll  R, Y                      (the upgrade screen)
    ///   Advance Space, Enter, click, A    (dialogue)
    /// </summary>
    public static class MenuInput
    {
        public static bool PausePressed => Key(k => k.escapeKey) || Pad(p => p.startButton);
        public static bool BackPressed => Key(k => k.escapeKey) || Pad(p => p.buttonEast) || Pad(p => p.startButton);
        public static bool BuildPressed => Key(k => k.tabKey) || Pad(p => p.selectButton);
        public static bool RerollPressed => Key(k => k.rKey) || Pad(p => p.buttonNorth);

        public static bool AdvancePressed =>
            Key(k => k.spaceKey) || Key(k => k.enterKey) || Key(k => k.numpadEnterKey) ||
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame || Pad(p => p.buttonSouth);

        private static bool Key(Func<Keyboard, KeyControl> key) =>
            Keyboard.current != null && key(Keyboard.current).wasPressedThisFrame;

        private static bool Pad(Func<Gamepad, ButtonControl> button)
        {
            foreach (Gamepad pad in Gamepad.all)
                if (button(pad).wasPressedThisFrame)
                    return true;
            return false;
        }
    }
}
