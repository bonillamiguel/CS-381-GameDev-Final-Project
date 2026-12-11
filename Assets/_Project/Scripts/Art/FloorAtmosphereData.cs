using System.Collections.Generic;
using UnityEngine;
using Serializable = System.SerializableAttribute;

namespace Game.Art
{
    /// <summary>
    /// One floor's atmosphere (S8 item 10): drifting sprite particles (rain, embers, leaves, floating words), ripples,
    /// flickering neon, glitching tiles, and parallax backdrops seen in the void around the rooms (the data-center
    /// skyline, the golden tree, the white void). Played by Atmosphere. Purely visual: no colliders, own randomness.
    /// Data/Art/Atmosphere/Atmosphere_L{level}-{floor}.asset, made create-only by FloorAtmosphereBuilder.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Floor Atmosphere", fileName = "Atmosphere_")]
    public class FloorAtmosphereData : ScriptableObject
    {
        [Serializable]
        public class Particles
        {
            public string name;
            [Tooltip("One is picked per particle.")]
            public List<Sprite> sprites = new List<Sprite>();
            public Color tint = Color.white;
            [Min(0)] public int count = 40;
            public Vector2 velocityMin = new Vector2(0f, -1f);
            public Vector2 velocityMax = new Vector2(0f, -1f);
            [Tooltip("Side-to-side drift (units) and how fast it sways.")]
            [Min(0f)] public float sway;
            [Min(0f)] public float swaySpeed = 1f;
            [Tooltip("Degrees per second (random sign).")]
            [Min(0f)] public float spin;
            [Tooltip("Fixed rotation in degrees (rain's slant).")]
            public float angle;
            public Vector2 scale = Vector2.one;
            [Range(0f, 1f)] public float sizeJitter = 0.3f;
            [Range(0f, 1f)] public float alphaMin = 0.3f;
            [Range(0f, 1f)] public float alphaMax = 0.7f;
            [Tooltip("Alpha flicker (embers twinkle).")]
            [Range(0f, 1f)] public float twinkle;
            [Tooltip("Drawn over the rooms (rain) or just over the floor (motes).")]
            public bool overRooms = true;

            [Header("Whole words (look pass 3)")]
            [Tooltip("Each particle is one of these words, spelled with Sprites as the alphabet (A-Z in order). Empty = single sprites.")]
            public List<string> words = new List<string>();
            [Tooltip("Letter to letter, in letters (1 = touching).")]
            [Min(0.1f)] public float letterSpacing = 1f;
            [Tooltip("Share of the particles that float near the player: each lives a while, fades out and comes back ahead of him.")]
            [Range(0f, 1f)] public float nearPlayer;
            [Min(0.5f)] public float nearRadius = 3f;
            [Tooltip("Seconds one of them stays near the player before it moves on (random in this range).")]
            public Vector2 nearLifetime = new Vector2(6f, 10f);

            [Header("Outside the rooms (S12)")]
            [Tooltip("The free-floating ones stay in the void around the rooms or along their walls: one that drifts further into a room fades out and comes back outside. The near-player ones still float near him.")]
            public bool outsideRooms;
            [Tooltip("How far inside a room's bounds (its walls included) one may still float: the band along the edges (units).")]
            [Min(0f)] public float edgeBand = 1.5f;
            [Tooltip("Most of these floating near the player inside a room (caps Near Player). -1 = no cap.")]
            [Min(-1)] public int maxInRoom = -1;
        }

        [Serializable]
        public class Ripples
        {
            public Sprite sprite;
            public Color tint = Color.white;
            [Min(0f)] public float perSecond;
            [Min(0.1f)] public float lifetime = 1.6f;
            [Min(0f)] public float startScale = 0.4f;
            [Min(0f)] public float endScale = 2.2f;
            [Tooltip("Rings per ripple, each a little later and fainter than the last (look pass 3: soft rings that spread and fade).")]
            [Min(1)] public int rings = 1;
            [Min(0f)] public float ringDelay = 0.35f;
        }

        [Serializable]
        public class Glitch
        {
            [Tooltip("Dressing sprites that glitch per second (Training Set).")]
            [Min(0f)] public float perSecond;
            [Min(0.02f)] public float duration = 0.18f;
            [Min(0f)] public float offset = 0.3f;
            public Color colorA = new Color(0.3f, 1f, 1f);
            public Color colorB = new Color(1f, 0.85f, 0.35f);
        }

        [Serializable]
        public class Backdrop
        {
            public string name;
            public List<Sprite> sprites = new List<Sprite>();
            public Color tint = Color.white;
            [Min(1)] public int count = 8;
            [Tooltip("Distance between copies (units).")]
            [Min(0.1f)] public float spacing = 4f;
            public Vector2 scale = Vector2.one * 3f;
            [Tooltip("Screen height of the row (0 = middle of the view).")]
            public float y;
            [Tooltip("Sideways offset of the row: pieces of one picture (the golden tree's trunk, canopy and glow) share a parallax and differ in x and y.")]
            public float x;
            [Tooltip("1 = stays on screen like the sky, 0 = moves like the rooms.")]
            [Range(0f, 1f)] public float parallax = 0.9f;
            public int order = -20;
        }

        [Header("Which floor")]
        [Min(1)] public int level = 1;
        [Min(1)] public int floor = 1;

        public List<Particles> particles = new List<Particles>();
        public Ripples ripples = new Ripples();
        [Tooltip("Neon (the dressing's lights and lit props) cuts out now and then: 0 = never.")]
        [Range(0f, 1f)] public float neonFlicker;
        public Glitch glitch = new Glitch();
        public List<Backdrop> backdrops = new List<Backdrop>();
        [Tooltip("Under each room so the backdrops don't show through the floor tiles' gaps (alpha 0 = the camera's background colour).")]
        public Color roomBacking = new Color(0f, 0f, 0f, 0f);
        [Tooltip("Which FloorAtmosphereBuilder pass made this asset (an older one is rebuilt once).")]
        public int builderVersion;
    }
}
