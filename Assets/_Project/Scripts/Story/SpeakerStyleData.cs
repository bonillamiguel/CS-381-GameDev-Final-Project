using System.Collections.Generic;
using UnityEngine;
using Serializable = System.SerializableAttribute;

namespace Game.Story
{
    /// <summary>
    /// The dialogue box's colours per speaker (S8 item 12): the box, its side stripe and the name. A speaker not listed
    /// keeps the box's own colours. Matched on the speaker label as in docs/story.md (`system` for system text; with
    /// Prefix on, every label that starts with it, e.g. "left by " for the players' messages).
    /// Data/UI/SpeakerStyles.asset, made create-only by SpeakerStyleBuilder.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Speaker Styles", fileName = "SpeakerStyles")]
    public class SpeakerStyleData : ScriptableObject
    {
        [Serializable]
        public class Style
        {
            public string speaker;
            public bool prefix;
            public Color box = new Color(0.06f, 0.07f, 0.09f, 0.97f);
            public Color stripe = Color.white;
            public Color name = Color.white;
        }

        public List<Style> styles = new List<Style>();

        /// <summary>The style for a speaker label, or null.</summary>
        public Style For(string speaker)
        {
            if (string.IsNullOrEmpty(speaker))
                return null;
            foreach (Style s in styles)
                if (s != null && !s.prefix && string.Equals(s.speaker, speaker, System.StringComparison.OrdinalIgnoreCase))
                    return s;
            foreach (Style s in styles)
                if (s != null && s.prefix && !string.IsNullOrEmpty(s.speaker) &&
                    speaker.StartsWith(s.speaker, System.StringComparison.OrdinalIgnoreCase))
                    return s;
            return null;
        }
    }
}
