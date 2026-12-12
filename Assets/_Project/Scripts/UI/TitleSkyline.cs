using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The title screen's animated backdrop (S8 item 12): a low, near-black data-center skyline at night in two layers
    /// drifting at different speeds, a few lit windows that blink on and off, an orange glow along the horizon, rain, and
    /// now and then a short glitch on the game's title. Built at runtime under this RectTransform, which is the first
    /// child of the title screen, so all of it is behind the menu; unscaled time, so it runs on any screen.
    /// S8 build 2 (look review): plain block silhouettes (the tile sprites had holes the glow showed through), kept under
    /// the menu; the glow is a soft gradient; rain never crosses the title / menu column or the hint at the bottom; a dark
    /// band under the hint keeps it readable.
    /// Look pass 2: the city itself (buildings, windows, glow) comes from the shared SkylineData, the same skyline as the
    /// ending's walk-out and the apartment window (WorldSkyline).
    /// </summary>
    public class TitleSkyline : MonoBehaviour
    {
        [SerializeField] private Sprite square;
        [Tooltip("The shared skyline style (Data/Art/Skyline.asset): the same city as the ending's walk-out and the apartment window.")]
        [SerializeField] private Game.Art.SkylineData skyline;
        [Header("Drift (pixels per second; the near layer moves faster)")]
        [SerializeField] private float farSpeed = 6f;
        [SerializeField] private float nearSpeed = 14f;        [Header("Ground band under the hint text")]
        [SerializeField] private Color groundColor = new Color(0.008f, 0.008f, 0.012f, 0.94f);
        [SerializeField, Min(0f)] private float groundHeight = 64f;
        [Header("Rain")]
        [SerializeField, Min(0)] private int rainCount = 90;
        [SerializeField] private Color rainColor = new Color(0.6f, 0.75f, 1f, 0.14f);
        [SerializeField] private Vector2 rainVelocity = new Vector2(-180f, -1100f);
        [Tooltip("Where rain never shows, as fractions of the screen (x, y from the bottom-left, width, height): the title " +
                 "and menu column.")]
        [SerializeField] private Rect rainClearZone = new Rect(0.28f, 0.18f, 0.44f, 0.82f);
        [Tooltip("Rain fades out over this many pixels towards the clear zone.")]
        [SerializeField, Min(1f)] private float rainSoftEdge = 80f;
        [Header("Title glitch")]
        [SerializeField] private RectTransform title;
        [SerializeField, Min(0.5f)] private float glitchEvery = 4f;
        [SerializeField, Min(0.02f)] private float glitchTime = 0.12f;
        [SerializeField, Min(0f)] private float glitchOffset = 10f;

        private class Layer
        {
            public readonly List<RectTransform> Items = new List<RectTransform>();
            public float Speed, Spacing;
        }

        private readonly List<Layer> layers = new List<Layer>();
        private readonly List<Image> windows = new List<Image>();
        private readonly List<Image> rain = new List<Image>();
        private readonly List<(Image strip, float alpha)> glow = new List<(Image, float)>();
        private RectTransform rect;
        private Vector2 titleHome;
        private float nextGlitch, glitchUntil;
        private readonly System.Random random = new System.Random(2241);
        private Game.Art.SkylineStyle style;

        /// <summary>Smoke: built, moving, blinking, glitching.</summary>
        /// <summary>The shared skyline style it was built from (look pass 2).</summary>
        public Game.Art.SkylineData Data => skyline;
        public int Buildings => layers.Count > 0 ? layers[0].Items.Count + (layers.Count > 1 ? layers[1].Items.Count : 0) : 0;
        public int Windows => windows.Count;
        public int RainDrops => rain.Count;
        public int Blinks { get; private set; }
        public int Glitches { get; private set; }
        public float FarOffset => layers.Count > 0 && layers[0].Items.Count > 0 ? layers[0].Items[0].anchoredPosition.x : 0f;
        /// <summary>Smoke / look review: the tallest building top (reference pixels from the bottom).</summary>
        public float TallestTop { get; private set; }

        private float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        private float R(Vector2 range) => R(range.x, range.y);

        private void Awake()
        {
            rect = (RectTransform)transform;
            style = skyline != null ? skyline.style : new Game.Art.SkylineStyle();
            // Back to front: rain, the horizon glow, far buildings, near buildings, the ground band (the hint sits on it).
            for (int i = 0; i < rainCount; i++)
            {
                Image drop = Make("Rain", rect, rainColor, new Vector2(R(0f, 1920f), R(0f, 1080f)), new Vector2(2f, R(26f, 44f)));
                drop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -9f);
                rain.Add(drop);
            }
            int strips = Mathf.Max(1, style.glowStrips);
            for (int i = 0; i < strips; i++)
            {
                float k = 1f - (float)i / strips;
                Image strip = Make("Glow", rect, style.glowColor, new Vector2(0f, i * style.glowHeight / strips),
                    new Vector2(0f, style.glowHeight / strips + 1f), stretchX: true);
                glow.Add((strip, style.glowColor.a * k * k));
            }
            layers.Add(BuildLayer("Far", true, style.farColor, farSpeed));
            layers.Add(BuildLayer("Near", false, style.nearColor, nearSpeed));
            if (groundHeight > 0f)
                Make("Ground", rect, groundColor, Vector2.zero, new Vector2(0f, groundHeight), stretchX: true);
            if (title != null)
                titleHome = title.anchoredPosition;
            nextGlitch = Time.unscaledTime + glitchEvery;
            Update();
        }

        private Layer BuildLayer(string name, bool far, Color colour, float speed)
        {
            var layer = new Layer { Speed = speed };
            if (square == null)
                return layer;
            foreach (Game.Art.SkylineLayout.Building b in Game.Art.SkylineLayout.Layer(style, far, 1920f, random, out layer.Spacing))
            {
                Image body = Make($"{name} {layer.Items.Count}", rect, colour, new Vector2(b.X, 0f), new Vector2(b.Width, b.Height));
                RectTransform rt = body.rectTransform;
                layer.Items.Add(rt);
                if (b.TopHeight > 0f)
                    Child(rt, "Top", colour, new Vector2(0.5f, 1f), new Vector2(b.TopWidth, b.TopHeight));
                if (b.AntennaHeight > 0f)
                    Child(rt, "Antenna", colour, new Vector2(b.AntennaAt, 1f), new Vector2(style.antennaWidth, b.AntennaHeight)).rectTransform.SetAsFirstSibling();
                TallestTop = Mathf.Max(TallestTop, b.Top);
                foreach (Game.Art.SkylineLayout.Window w in b.Windows)
                {
                    Image win = Child(rt, "Window", w.Alt ? style.windowColorAlt : style.windowColor, w.At, style.windowSize, pivotY: 0.5f);
                    win.enabled = w.Lit;
                    windows.Add(win);
                }
            }
            return layer;
        }
        /// <summary>A block on top of / inside a building, anchored at a point of it (bottom-centre pivot, on that point).</summary>
        private Image Child(RectTransform parent, string name, Color colour, Vector2 anchor, Vector2 size, float pivotY = 0f)
        {
            Image image = Make(name, parent, colour, Vector2.zero, size);
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, pivotY);
            rt.anchoredPosition = Vector2.zero;
            return image;
        }

        private Image Make(string name, RectTransform parent, Color colour, Vector2 position, Vector2 size, bool stretchX = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            if (stretchX)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = position;
                rt.sizeDelta = new Vector2(0f, size.y);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = position;
                rt.sizeDelta = size;
            }
            var image = go.AddComponent<Image>();
            image.sprite = square;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>0 inside the clear zone (or the ground band), 1 from Rain Soft Edge pixels away, smooth in between.</summary>
        private float RainVisibility(Vector2 p, float width, float height)
        {
            var zone = new Rect(rainClearZone.x * width, rainClearZone.y * height, rainClearZone.width * width, rainClearZone.height * height);
            float dx = Mathf.Max(zone.xMin - p.x, 0f, p.x - zone.xMax);
            float dy = Mathf.Max(zone.yMin - p.y, 0f, p.y - zone.yMax);
            float fromZone = Mathf.Sqrt(dx * dx + dy * dy);
            float fromGround = p.y - groundHeight;
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(fromZone, fromGround) / rainSoftEdge);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            float width = rect.rect.width > 0f ? rect.rect.width : 1920f, height = rect.rect.height > 0f ? rect.rect.height : 1080f;
            foreach (Layer layer in layers)
            {
                float span = layer.Spacing * layer.Items.Count;
                foreach (RectTransform item in layer.Items)
                {
                    Vector2 p = item.anchoredPosition;
                    p.x -= layer.Speed * dt;
                    if (p.x < -layer.Spacing * 1.5f)
                        p.x += span;
                    item.anchoredPosition = p;
                }
            }
            float pulse = 1f + style.glowPulse * Mathf.Sin(t * 0.8f);
            foreach (var (strip, alpha) in glow)
                strip.color = new Color(style.glowColor.r, style.glowColor.g, style.glowColor.b, alpha * pulse);
            if (windows.Count > 0 && random.NextDouble() < style.blinksPerSecond * dt)
            {
                Image w = windows[random.Next(windows.Count)];
                w.enabled = !w.enabled;
                Blinks++;
            }
            foreach (Image drop in rain)
            {
                RectTransform rt = drop.rectTransform;
                Vector2 p = rt.anchoredPosition + rainVelocity * dt;
                if (p.y < -60f) { p.y += height + 120f; p.x = R(0f, width + 200f); }
                if (p.x < -40f) p.x += width + 80f;
                rt.anchoredPosition = p;
                float a = rainColor.a * RainVisibility(p, width, height);
                drop.enabled = a > 0.002f;
                drop.color = new Color(rainColor.r, rainColor.g, rainColor.b, a);
            }
            if (title != null)
            {
                if (t >= nextGlitch)
                {
                    nextGlitch = t + glitchEvery * R(0.6f, 1.4f);
                    glitchUntil = t + glitchTime;
                    Glitches++;
                }
                title.anchoredPosition = t < glitchUntil
                    ? titleHome + new Vector2(R(-glitchOffset, glitchOffset), R(-glitchOffset * 0.3f, glitchOffset * 0.3f))
                    : titleHome;
            }
        }
    }
}
