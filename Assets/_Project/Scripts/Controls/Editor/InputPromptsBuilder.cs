using System.Collections.Generic;
using Game.Tools.EditorTools;

namespace Game.Controls.EditorTools
{
    /// <summary>
    /// Data/UI/InputPrompts.asset (stretch #10): the keyboard labels written in the UI and the gamepad labels shown for
    /// them while a gamepad is in use. Create-only like the other builders (tune it in the Inspector, or reset with
    /// Tools > Playtest > Reset Assets). UiFactory.EventSystem puts it on every scene's InputPrompts. Longer phrases come
    /// first so they're swapped before their parts.
    /// </summary>
    public static class InputPromptsBuilder
    {
        public const string Path = "Assets/_Project/Data/UI/InputPrompts.asset";

        public static InputPromptData Build()
        {
            EditorAssetUtil.EnsureFolder("Assets/_Project/Data/UI");
            var pairs = new List<InputPromptData.Pair>
            {
                Pair("[1] [2] [3] or click to pick", "[A] to pick"),
                Pair("left  [R]", "left  [Y]"), // the upgrade screen's reroll (the HUD's reload [R] is X)
                Pair("[Space]", "[A]"),
                Pair("[Esc]", "[B]"),
                Pair("[Tab]", "[View]"),
                Pair("[E]", "[Y]"),
                Pair("[R]", "[X]"),
                Pair("[RMB]", "[LT]"),
            };
            var data = EditorAssetUtil.LoadOrCreate<InputPromptData>(Path);
            EditorAssetUtil.Set(data, ("pairs", pairs));
            return data;
        }

        private static InputPromptData.Pair Pair(string keyboard, string gamepad) =>
            new InputPromptData.Pair { keyboard = keyboard, gamepad = gamepad };
    }
}
