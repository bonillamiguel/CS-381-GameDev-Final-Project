using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEngine;
using Style = Game.Story.SpeakerStyleData.Style;

namespace Game.Story.EditorTools
{
    /// <summary>
    /// Makes Data/UI/SpeakerStyles.asset (S8 item 12): the dialogue box's colours per speaker. Create-only: tune it in
    /// the Inspector. Daniel (4471) gets the player's green, ASSIST violet, system text a terminal green, 4472's notes
    /// and note.txt paper and amber, the archived voices their game's colours, the players' messages warm orange.
    /// </summary>
    public static class SpeakerStyleBuilder
    {
        public const string Path = "Assets/_Project/Data/UI/SpeakerStyles.asset";

        private static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

        private static Style S(string speaker, Color box, Color stripe, Color name, bool prefix = false) =>
            new Style { speaker = speaker, prefix = prefix, box = box, stripe = stripe, name = name };

        public static SpeakerStyleData Build()
        {
            var data = EditorAssetUtil.LoadOrCreate<SpeakerStyleData>(Path);
            Color neonBox = C(0.04f, 0.05f, 0.11f, 0.97f), eldenBox = C(0.09f, 0.08f, 0.06f, 0.97f), paper = C(0.12f, 0.1f, 0.07f, 0.97f);
            Color cyan = C(0.35f, 0.95f, 1f), pink = C(1f, 0.45f, 0.78f), gold = C(1f, 0.84f, 0.45f), stone = C(0.82f, 0.74f, 0.52f);
            var styles = new List<Style>
            {
                S("4471", C(0.05f, 0.08f, 0.08f, 0.97f), C(0.45f, 1f, 0.55f), C(0.55f, 1f, 0.62f)),
                S("ASSIST", C(0.08f, 0.05f, 0.13f, 0.97f), C(0.72f, 0.52f, 1f), C(0.85f, 0.72f, 1f)),
                S("system", C(0.02f, 0.05f, 0.03f, 0.97f), C(0.42f, 0.85f, 0.55f), C(0.42f, 0.85f, 0.55f)),
                S("EMPLOYEE 4472", paper, C(1f, 0.78f, 0.42f), C(1f, 0.84f, 0.55f), prefix: true),
                S("note.txt", paper, C(1f, 0.78f, 0.42f), C(1f, 0.84f, 0.55f)),
                S("MELINDA", eldenBox, gold, gold),
                S("JACKIE BELLS", neonBox, cyan, cyan),
                S("JOHNNY SILVERWARE", neonBox, pink, pink),
                S("ADAM SMASHED", neonBox, pink, C(1f, 0.6f, 0.85f)),
                S("GODRICK", eldenBox, stone, stone),
                S("CASTLE GUARD", eldenBox, stone, stone),
                S("NARRATOR", eldenBox, stone, C(0.9f, 0.86f, 0.75f)),
                S("left by ", C(0.1f, 0.07f, 0.04f, 0.97f), C(1f, 0.68f, 0.3f), C(1f, 0.75f, 0.45f), prefix: true),
            };
            EditorAssetUtil.Set(data, ("styles", styles));
            return data;
        }
    }
}
