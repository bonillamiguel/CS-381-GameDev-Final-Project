using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>One line of a conversation: who says it, what they say, and an optional portrait.</summary>
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("Shown above the text, e.g. ASSIST.")]
        public string speaker;
        [TextArea(2, 6)] public string text;
        [Tooltip("Optional. No portrait = the text uses the whole box.")]
        public Sprite portrait;
    }

    /// <summary>
    /// A conversation, all in data: its lines in order. Played by the DialogueRunner (Scripts/Story), which raises
    /// GameEvents.DialogueStarted / DialogueEnded with this asset. Create with Create > Unprompted > Dialogue
    /// (Data/Dialogue/). Never put dialogue lines in code.
    /// </summary>
    [CreateAssetMenu(fileName = "Dialogue_", menuName = "Unprompted/Dialogue")]
    public class DialogueData : ScriptableObject
    {
        [Tooltip("Stable id for code and saves, e.g. l1-intro.")]
        [SerializeField] private string id;
        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        public string Id => id;
        public IReadOnlyList<DialogueLine> Lines => lines;
    }
}
