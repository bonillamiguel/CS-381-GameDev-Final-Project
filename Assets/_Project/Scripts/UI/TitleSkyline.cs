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
    /// </summary>
    public class TitleSkyline : MonoBehaviour
    {
        [SerializeField] private Sprite square;
        [Header("Layers (sizes in reference pixels, 1920 x 1080)")]
        [SerializeField] private Color farColor = new Color(0.05f, 0.047f, 0.065f, 1f);
        [SerializeField] private Color nearColor = new Color(0.016f, 0.016f, 0.022f, 1f);
        [SerializeField, Min(1)] private int farCount = 18;
        [SerializeField, Min(1)] private int nearCount = 14;
        [Tooltip("Body width and height ranges of a far building (x..y).")]
        [SerializeField] private Vector2 farWidth = new Vector2(70f, 150f);
        [SerializeField] private Vector2 farHeight = new Vector2(70f, 140f);
        [SerializeField] private Vector2 nearWidth = new Vector2(90f, 190f);
        [SerializeField] private Vector2 nearHeight = new Vector2(40f, 95f);
        [Tooltip("Chance of a narrower stepped top on a building, and its height range.")]
        [SerializeField, Range(0f, 1f)] private float steppedTopChance = 0.5f;
        [SerializeField] private Vector2 steppedTopHeight = new Vector2(12f, 30f);
        [Tooltip("Chance of an antenna on a far building, and its height range.")]
        [SerializeField, Range(0f, 1f)] private float antennaChance = 0.3f;
        [SerializeField] private Vector2 antennaHeight = new Vector2(14f, 30f);
        [Tooltip("Pixels per second (the near layer moves faster).")]
        [SerializeField] private float farSpeed = 6f;
        [SerializeField] private float nearSpeed = 14f;
        [Header("Glow and windows")]
        [Tooltip("The horizon glow's colour at the bottom; it fades out upwards over Glow Height.")]
        [SerializeField] private Color glowColor = new Color(1f, 0.42f, 0.12f, 0.32f);
        [SerializeField, Min(0f)] private float glowHeight = 170f;
        [SerializeField, Min(1)] private int glowStrips = 10;
        [SerializeField, Min(0f)] private float glowPulse = 0.2f;
        [SerializeField] private Color windowColor = new Color(1f, 0.72f, 0.38f, 0.75f);
        [SerializeField] private Color windowColorAlt = new Color(0.45f, 0.85f, 1f, 0.55f);
        [SerializeField] private Vector2 windowSize = new Vector2(4f, 5f);
        [SerializeField, Min(0)] private int farWindows = 2;
        [SerializeField, Min(0)] private int nearWindows = 1;
        [Tooltip("Chance a window starts lit (most of the city is dark).")]
        [SerializeField, Range(0f, 1f)] private float litChance = 0.35f;
        [SerializeField, Min(0f)] private float blinksPerSecond = 2f;
        [Header("Ground band under the hint text")]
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

        /// <summary>Smoke: built, moving, blinking, glitching.</summary>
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
            // Back to front: rain, the horizon glow, far buildings, near buildings, the ground band (the hint sits on it).
            for (int i = 0; i < rainCount; i++)
            {
                Image drop = Make("Rain", rect, rainColor, new Vector2(R(0f, 1920f), R(0f, 1080f)), new Vector2(2f, R(26f, 44f)));
                drop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -9f);
                rain.Add(drop);
            }
            int strips = Mathf.Max(1, glowStrips);
            for (int i = 0; i < strips; i++)
            {
                float k = 1f - (float)i / strips;
                Image strip = Make("Glow", rect, glowColor, new Vector2(0f, i * glowHeight / strips), new Vector2(0f, glowHeight / strips + 1f), stretchX: true);
                glow.Add((strip, glowColor.a * k * k));
            }
            layers.Add(BuildLayer("Far", farCount, farWidth, farHeight, farColor, farSpeed, farWindows, antennas: true));
            layers.Add(BuildLayer("Near", nearCount, nearWidth, nearHeight, nearColor, nearSpeed, nearWindows, antennas: false));
            if (groundHeight > 0f)
                Make("Ground", rect, groundColor, Vector2.zero, new Vector2(0f, groundHeight), stretchX: true);
            if (title != null)
                titleHome = title.anchoredPosition;
            nextGlitch = Time.unscaledTime + glitchEvery;
            Update();
        }

        private Layer BuildLayer(string name, int count, Vector2 width, Vector2 height, Color colour, float speed, int windowsEach, bool antennas)
        {
            var layer = new Layer { Speed = speed, Spacing = 1920f / Mathf.Max(1, count - 2) };
            for (int i = 0; i < count && square != null; i++)
            {
                var size = new Vector2(R(width), R(height));
                Image body = Make($"{name} {i}", rect, colour, new Vector2(i * layer.Spacing + R(-0.2f, 0.2f) * layer.Spacing, 0f), size);
                RectTransform b = body.rectTransform;
                layer.Items.Add(b);
                float top = size.y;
                if (random.NextDouble() < steppedTopChance)
                {
                    float h = R(steppedTopHeight);
                    Child(b, "Top", colour, new Vector2(0.5f, 1f), new Vector2(size.x * R(0.4f, 0.7f), h));
                    top += h;
                }
                if (antennas && random.NextDouble() < antennaChance)
                {
                    float h = R(antennaHeight);
                    Image antenna = Child(b, "Antenna", colour, new Vector2(R(0.3f, 0.7f), 1f), new Vector2(3f, top - size.y + h));
                    top += h;
                    antenna.rectTransform.SetAsFirstSibling();
                }
                TallestTop = Mathf.Max(TallestTop, top);
                for (int w = 0; w < windowsEach; w++)
                {
                    Image win = Child(b, "Window", w % 3 == 2 ? windowColorAlt : windowColor,
                        new Vector2(R(0.2f, 0.8f), R(0.3f, 0.85f)), windowSize, pivotY: 0.5f);
                    win.enabled = random.NextDouble() < litChance;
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
            float pulse = 1f + glowPulse * Mathf.Sin(t * 0.8f);
            foreach (var (strip, alpha) in glow)
                strip.color = new Color(glowColor.r, glowColor.g, glowColor.b, alpha * pulse);
            if (windows.Count > 0 && random.NextDouble() < blinksPerSecond * dt)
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
