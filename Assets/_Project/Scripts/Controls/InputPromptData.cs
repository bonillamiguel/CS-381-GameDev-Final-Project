using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Controls
{
    /// <summary>
    /// The key labels the prompts switch between (stretch #10): each pair is a keyboard label and its gamepad label, as
    /// written in the UI text, e.g. "[E]" and "[Y]". InputPrompts swaps one for the other in every label on screen when
    /// the player changes controls. Data/UI/InputPrompts.asset (InputPromptsBuilder).
    /// </summary>
    [CreateAssetMenu(fileName = "InputPrompts", menuName = "Unprompted/Input Prompts")]
    public class InputPromptData : ScriptableObject
    {
        [Serializable]
        public class Pair
        {
            public string keyboard;
            public string gamepad;
        }

        [SerializeField] private List<Pair> pairs = new List<Pair>();

        public IReadOnlyList<Pair> Pairs => pairs;

        /// <summary>
        /// The text (written with keyboard labels) for the controls in use: unchanged for the keyboard, every keyboard
        /// label swapped for its gamepad label for the gamepad.
        /// </summary>
        public string Convert(string text, bool gamepad)
        {
            if (!gamepad || string.IsNullOrEmpty(text))
                return text;
            foreach (Pair pair in pairs)
                if (pair != null && !string.IsNullOrEmpty(pair.keyboard) && pair.gamepad != null && text.Contains(pair.keyboard))
                    text = text.Replace(pair.keyboard, pair.gamepad);
            return text;
        }
    }
}
