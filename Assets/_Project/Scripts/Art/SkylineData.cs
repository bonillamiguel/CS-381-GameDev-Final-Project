using System.Collections.Generic;
using UnityEngine;
using Serializable = System.SerializableAttribute;

namespace Game.Art
{
    /// <summary>
    /// How the night skyline of data centers looks (look pass 2 item F): one style shared by the title screen
    /// (TitleSkyline), the ending's walk-out and the apartment window (WorldSkyline). Varied building widths and heights,
    /// near-black silhouettes, a few lit windows, a soft orange gradient glow behind them.
    /// Sizes are in reference pixels (the title screen's 1920 x 1080); a world skyline scales them to units.
    /// </summary>
    [Serializable]
    public class SkylineStyle
    {
        [Tooltip("Behind everything (world skylines; the title has its own background).")]
        public Color skyColor = new Color(0.035f, 0.028f, 0.05f, 1f);

        [Header("Buildings")]
        public Color farColor = new Color(0.05f, 0.047f, 0.065f, 1f);
        public Color nearColor = new Color(0.016f, 0.016f, 0.022f, 1f);
        [Tooltip("Average distance between buildings of a layer.")]
        [Min(10f)] public float farSpacing = 120f;
        [Min(10f)] public float nearSpacing = 160f;
        [Tooltip("Body width and height ranges (x..y).")]
        public Vector2 farWidth = new Vector2(70f, 150f);
        public Vector2 farHeight = new Vector2(70f, 140f);
        public Vector2 nearWidth = new Vector2(90f, 190f);
        public Vector2 nearHeight = new Vector2(40f, 95f);
        [Tooltip("Chance of a narrower stepped top on a building, and its height range.")]
        [Range(0f, 1f)] public float steppedTopChance = 0.5f;
        public Vector2 steppedTopHeight = new Vector2(12f, 30f);
        [Tooltip("Chance of an antenna on a far building, and its height range.")]
        [Range(0f, 1f)] public float antennaChance = 0.3f;
        public Vector2 antennaHeight = new Vector2(14f, 30f);
        [Min(1f)] public float antennaWidth = 3f;

        [Header("Glow")]
        [Tooltip("The horizon glow's colour at the bottom; it fades out upwards over Glow Height (a gradient, not a band).")]
        public Color glowColor = new Color(1f, 0.42f, 0.12f, 0.32f);
        [Min(0f)] public float glowHeight = 170f;
        [Min(1)] public int glowStrips = 10;
        [Min(0f)] public float glowPulse = 0.2f;

        [Header("Windows")]
        public Color windowColor = new Color(1f, 0.72f, 0.38f, 0.75f);
        public Color windowColorAlt = new Color(0.45f, 0.85f, 1f, 0.55f);
        public Vector2 windowSize = new Vector2(4f, 5f);
        [Min(0)] public int farWindows = 2;
        [Min(0)] public int nearWindows = 1;
        [Tooltip("Chance a window starts lit (most of the city is dark).")]
        [Range(0f, 1f)] public float litChance = 0.35f;
        [Min(0f)] public float blinksPerSecond = 2f;
    }

    /// <summary>Data/Art/Skyline.asset (made by SkylineBuilder): the one skyline style every skyline uses.</summary>
    [CreateAssetMenu(menuName = "Game/Skyline", fileName = "Skyline")]
    public class SkylineData : ScriptableObject
    {
        public SkylineStyle style = new SkylineStyle();
    }

    /// <summary>Lays out one layer of a skyline from a style (shared by the UI and world skylines).</summary>
    public static class SkylineLayout
    {
        public struct Window
        {
            /// <summary>Fractions of the body (0..1 from its bottom-left).</summary>
            public Vector2 At;
            public bool Alt, Lit;
        }

        public class Building
        {
            /// <summary>Centre of the body, from the layer's left edge (reference pixels).</summary>
            public float X, Width, Height;
            public float TopWidth, TopHeight;
            /// <summary>Antenna: where along the body (0..1) and how far above the body's top (0 = none).</summary>
            public float AntennaAt, AntennaHeight;
            public readonly List<Window> Windows = new List<Window>();
            public float Top => Height + Mathf.Max(TopHeight, AntennaHeight);
        }

        /// <summary>Buildings over width (plus one spare each side, for drifting layers).</summary>
        public static List<Building> Layer(SkylineStyle s, bool far, float width, System.Random random, out float spacing)
        {
            spacing = far ? s.farSpacing : s.nearSpacing;
            int count = Mathf.CeilToInt(width / spacing) + 2;
            var list = new List<Building>();
            for (int i = 0; i < count; i++)
            {
                var b = new Building
                {
                    X = i * spacing + R(random, -0.2f, 0.2f) * spacing,
                    Width = R(random, far ? s.farWidth : s.nearWidth),
                    Height = R(random, far ? s.farHeight : s.nearHeight),
                };
                if (random.NextDouble() < s.steppedTopChance)
                {
                    b.TopHeight = R(random, s.steppedTopHeight);
                    b.TopWidth = b.Width * R(random, 0.4f, 0.7f);
                }
                if (far && random.NextDouble() < s.antennaChance)
                {
                    b.AntennaAt = R(random, 0.3f, 0.7f);
                    b.AntennaHeight = b.TopHeight + R(random, s.antennaHeight);
                }
                int windows = far ? s.farWindows : s.nearWindows;
                for (int w = 0; w < windows; w++)
                    b.Windows.Add(new Window
                    {
                        At = new Vector2(R(random, 0.2f, 0.8f), R(random, 0.3f, 0.85f)),
                        Alt = w % 3 == 2,
                        Lit = random.NextDouble() < s.litChance,
                    });
                list.Add(b);
            }
            return list;
        }

        public static float R(System.Random random, float a, float b) => a + (float)random.NextDouble() * (b - a);
        public static float R(System.Random random, Vector2 range) => R(random, range.x, range.y);
    }
}
