using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The title screen's animated backdrop (S8 item 12): the data-center skyline at night in two layers drifting at
    /// different speeds, windows that blink on and off, the orange glow of the data centers along the horizon, rain,
    /// and now and then a short glitch on the game's title. Built at runtime under this RectTransform (behind the menu);
    /// unscaled time, so it runs on any screen.
    /// </summary>
    public class TitleSkyline : MonoBehaviour
    {
        [SerializeField] private List<Sprite> buildings = new List<Sprite>();
        [SerializeField] private Sprite square;
        [Header("Layers")]
        [SerializeField] private Color farColor = new Color(0.07f, 0.08f, 0.16f, 1f);
        [SerializeField] private Color nearColor = new Color(0.03f, 0.035f, 0.07f, 1f);
        [SerializeField, Min(1)] private int farCount = 16;
        [SerializeField, Min(1)] private int nearCount = 12;
        [SerializeField] private Vector2 farSize = new Vector2(190f, 300f);
        [SerializeField] private Vector2 nearSize = new Vector2(260f, 220f);
        [Tooltip("Pixels per second (the near layer moves faster).")]
        [SerializeField] private float farSpeed = 6f;
        [SerializeField] private float nearSpeed = 14f;
        [Header("Glow and windows")]
        [SerializeField] private Color glowColor = new Color(1f, 0.45f, 0.15f, 0.22f);
        [SerializeField, Min(0f)] private float glowHeight = 260f;
        [SerializeField, Min(0f)] private float glowPulse = 0.25f;
        [SerializeField] private Color windowColor = new Color(1f, 0.75f, 0.4f, 0.8f);
        [SerializeField] private Color windowColorAlt = new Color(0.45f, 0.9f, 1f, 0.7f);
        [SerializeField, Min(0)] private int windowsPerBuilding = 3;
        [SerializeField, Min(0f)] private float blinksPerSecond = 3f;
        [Header("Rain")]
        [SerializeField, Min(0)] private int rainCount = 90;
        [SerializeField] private Color rainColor = new Color(0.6f, 0.75f, 1f, 0.18f);
        [SerializeField] private Vector2 rainVelocity = new Vector2(-180f, -1100f);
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
        private readonly List<RectTransform> rain = new List<RectTransform>();
        private Image glow;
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

        private float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

        private void Awake()
        {
            rect = (RectTransform)transform;
            glow = Make("Glow", square, glowColor, new Vector2(0f, 0f), new Vector2(0f, glowHeight), stretchX: true);
            layers.Add(BuildLayer("Far", farCount, farSize, farColor, farSpeed, 0f, true));
            layers.Add(BuildLayer("Near", nearCount, nearSize, nearColor, nearSpeed, -20f, false));
            for (int i = 0; i < rainCount; i++)
            {
                Image drop = Make("Rain", square, rainColor, new Vector2(R(0f, 1920f), R(0f, 1080f)), new Vector2(2f, R(26f, 44f)));
                drop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -9f);
                rain.Add(drop.rectTransform);
            }
            if (title != null)
                titleHome = title.anchoredPosition;
            nextGlitch = Time.unscaledTime + glitchEvery;
        }

        private Layer BuildLayer(string name, int count, Vector2 size, Color colour, float speed, float y, bool lit)
        {
            var layer = new Layer { Speed = speed, Spacing = 1920f / Mathf.Max(1, count - 2) };
            for (int i = 0; i < count && buildings.Count > 0; i++)
            {
                Vector2 s = new Vector2(size.x * R(0.8f, 1.2f), size.y * R(0.7f, 1.3f));
                Image b = Make($"{name} {i}", buildings[random.Next(buildings.Count)], colour, new Vector2(i * layer.Spacing, y), s);
                layer.Items.Add(b.rectTransform);
                if (!lit || square == null)
                    continue;
                for (int w = 0; w < windowsPerBuilding; w++)
                {
                    Image win = Make("Window", square, w % 2 == 0 ? windowColor : windowColorAlt, Vector2.zero, new Vector2(8f, 8f));
                    win.rectTransform.SetParent(b.rectTransform, false);
                    win.rectTransform.anchorMin = win.rectTransform.anchorMax = new Vector2(R(0.25f, 0.75f), R(0.3f, 0.85f));
                    win.rectTransform.anchoredPosition = Vector2.zero;
                    win.enabled = random.NextDouble() < 0.6;
                    windows.Add(win);
                }
            }
            return layer;
        }

        private Image Make(string name, Sprite sprite, Color colour, Vector2 position, Vector2 size, bool stretchX = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(rect, false);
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
            image.sprite = sprite;
            image.color = colour;
            image.raycastTarget = false;
            return image;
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
            if (glow != null)
            {
                float k = 1f + glowPulse * Mathf.Sin(t * 0.8f);
                glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * k);
            }
            if (windows.Count > 0 && random.NextDouble() < blinksPerSecond * dt)
            {
                Image w = windows[random.Next(windows.Count)];
                w.enabled = !w.enabled;
                Blinks++;
            }
            foreach (RectTransform drop in rain)
            {
                Vector2 p = drop.anchoredPosition + rainVelocity * dt;
                if (p.y < -60f) { p.y += height + 120f; p.x = R(0f, width + 200f); }
                if (p.x < -40f) p.x += width + 80f;
                drop.anchoredPosition = p;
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
