using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// The shared night skyline (SkylineData, look pass 2 item F) drawn in the world: the ending's walk-out and the
    /// apartment window. Back to front: the sky, the orange glow as a soft gradient, far and near near-black buildings
    /// (varied widths and heights, stepped tops, antennas), a few lit windows that blink now and then. Built at runtime
    /// from the shared style, scaled from reference pixels to units and clipped to its width (and height).
    /// The transform is the bottom-centre of the skyline. Unlit (optional material), so the scene's lights don't tint it.
    /// </summary>
    public class WorldSkyline : MonoBehaviour
    {
        [SerializeField] private SkylineData skyline;
        [Tooltip("A solid square sprite (one unit at scale 1).")]
        [SerializeField] private Sprite square;
        [Tooltip("Optional: an unlit sprite material, so the skyline keeps its colours under the scene's lights.")]
        [SerializeField] private Material material;
        [SerializeField, Min(0.5f)] private float width = 20f;
        [Tooltip("Height of the sky behind it (and the clip for the buildings).")]
        [SerializeField, Min(0.2f)] private float height = 6f;
        [Tooltip("World units per reference pixel of the style (the title is 1080 pixels tall).")]
        [SerializeField, Min(0.0001f)] private float unitsPerPixel = 0.02f;
        [SerializeField] private int baseOrder = -8;
        [Tooltip("The glow's strength here, times the shared style's (a small window needs more to read; capped at opaque).")]
        [SerializeField, Min(0f)] private float glowBoost = 1f;
        [Tooltip("How far up the glow reaches here, times the shared style's.")]
        [SerializeField, Min(0.1f)] private float glowReach = 1f;
        [SerializeField] private int seed = 4471;

        private readonly List<SpriteRenderer> windows = new List<SpriteRenderer>();
        private readonly List<(SpriteRenderer strip, float alpha)> glow = new List<(SpriteRenderer, float)>();
        private System.Random random;
        private SkylineStyle style;

        public SkylineData Data => skyline;
        /// <summary>Smoke: buildings and windows built, windows that blinked.</summary>
        public int Buildings { get; private set; }
        public int Windows => windows.Count;
        public int Blinks { get; private set; }
        public float TallestTop { get; private set; }
        public float Height => height;
        /// <summary>The glow's alpha at the horizon (its strongest strip, before the pulse).</summary>
        public float BottomGlow { get; private set; }

        private void Awake()
        {
            style = skyline != null ? skyline.style : new SkylineStyle();
            random = new System.Random(seed);
            if (square == null)
                return;
            float u = unitsPerPixel;
            float widthPx = width / u, heightPx = height / u;

            Block("Sky", new Rect(0f, 0f, widthPx, heightPx), style.skyColor, 0);
            int strips = Mathf.Max(1, style.glowStrips);
            float glowPx = Mathf.Min(style.glowHeight * glowReach, heightPx);
            for (int i = 0; i < strips; i++)
            {
                float k = 1f - (float)i / strips;
                SpriteRenderer s = Block("Glow", new Rect(0f, i * glowPx / strips, widthPx, glowPx / strips + 0.5f), style.glowColor, 1);
                float alpha = Mathf.Min(1f, style.glowColor.a * glowBoost * k * k);
                glow.Add((s, alpha));
                BottomGlow = Mathf.Max(BottomGlow, alpha);
            }
            Layer(true, widthPx, heightPx, 2);
            Layer(false, widthPx, heightPx, 3);
            Update();
        }

        private void Layer(bool far, float widthPx, float heightPx, int order)
        {
            Color colour = far ? style.farColor : style.nearColor;
            foreach (SkylineLayout.Building b in SkylineLayout.Layer(style, far, widthPx, random, out float spacing))
            {
                float x = b.X - spacing * 0.5f; // the spare building on the left starts half off the edge
                var body = new Rect(x - b.Width * 0.5f, 0f, b.Width, b.Height);
                if (Block(far ? "Far" : "Near", body, colour, order, widthPx, heightPx) == null)
                    continue;
                Buildings++;
                if (b.TopHeight > 0f)
                    Block("Top", new Rect(x - b.TopWidth * 0.5f, b.Height, b.TopWidth, b.TopHeight), colour, order, widthPx, heightPx);
                if (b.AntennaHeight > 0f)
                    Block("Antenna", new Rect(body.xMin + b.Width * b.AntennaAt - style.antennaWidth * 0.5f, b.Height, style.antennaWidth, b.AntennaHeight),
                        colour, order, widthPx, heightPx);
                TallestTop = Mathf.Max(TallestTop, b.Top * unitsPerPixel);
                foreach (SkylineLayout.Window w in b.Windows)
                {
                    Vector2 at = new Vector2(body.xMin + body.width * w.At.x, body.height * w.At.y);
                    SpriteRenderer win = Block("Window", new Rect(at - style.windowSize * 0.5f, style.windowSize),
                        w.Alt ? style.windowColorAlt : style.windowColor, 4, widthPx, heightPx);
                    if (win == null)
                        continue;
                    win.enabled = w.Lit;
                    windows.Add(win);
                }
            }
        }

        /// <summary>A solid block (reference pixels from the bottom-left), clipped to the skyline; null when nothing is left.</summary>
        private SpriteRenderer Block(string name, Rect px, Color colour, int order, float clipW = float.MaxValue, float clipH = float.MaxValue)
        {
            float xMin = Mathf.Max(px.xMin, 0f), xMax = Mathf.Min(px.xMax, clipW);
            float yMin = Mathf.Max(px.yMin, 0f), yMax = Mathf.Min(px.yMax, clipH);
            if (xMax - xMin < 0.5f || yMax - yMin < 0.5f)
                return null;
            float u = unitsPerPixel;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3((xMin + xMax) * 0.5f * u - width * 0.5f, (yMin + yMax) * 0.5f * u, 0f);
            go.transform.localScale = new Vector3((xMax - xMin) * u, (yMax - yMin) * u, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = colour;
            sr.sortingOrder = baseOrder + order;
            if (material != null)
                sr.sharedMaterial = material;
            return sr;
        }

        private void Update()
        {
            if (style == null)
                return;
            float pulse = 1f + style.glowPulse * Mathf.Sin(Time.unscaledTime * 0.8f);
            foreach (var (strip, alpha) in glow)
                if (strip != null)
                    strip.color = new Color(style.glowColor.r, style.glowColor.g, style.glowColor.b, Mathf.Min(1f, alpha * pulse));
            if (windows.Count > 0 && random.NextDouble() < style.blinksPerSecond * Time.unscaledDeltaTime)
            {
                SpriteRenderer w = windows[random.Next(windows.Count)];
                w.enabled = !w.enabled;
                Blinks++;
            }
        }
    }
}
