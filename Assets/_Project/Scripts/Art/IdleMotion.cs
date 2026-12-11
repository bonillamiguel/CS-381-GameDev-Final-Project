using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Art
{
    /// <summary>
    /// Small idle motion on a decoration sprite (look pass 3): a word floating on the Data Lake bobs, a ring spreads out
    /// over the water and fades, a fire flickers (its light with it), a neon letter stutters, the Site of Lace pulses,
    /// a thing you can use glows softly, a drawing on the fridge sways. Visual only: it moves, scales and fades its own
    /// sprite (and its own light), never a solid collider; Glow only adds a soft glow under the sprite, so it suits solid
    /// things too. Phase and timing are random per object, so rows of them don't move in step.
    /// RoomDressing adds it to the pieces whose data asks for a motion; other scenes add it in their builders.
    /// </summary>
    public class IdleMotion : MonoBehaviour
    {
        public enum Kind
        {
            None,
            /// <summary>Floats up and down.</summary>
            Bob,
            /// <summary>Spreads out from small to big and fades, then waits and starts again (a ring on water).</summary>
            Ripple,
            /// <summary>Flickers like a flame: stretches and squashes a little, brightens and dims, and so does its light.</summary>
            Flame,
            /// <summary>A neon tube: steady with a faint buzz, and now and then a short stutter (and its light with it).</summary>
            Neon,
            /// <summary>Gently swells and fades, a slow heartbeat.</summary>
            Pulse,
            /// <summary>A soft round glow under the sprite that slowly breathes (the sprite itself doesn't move).</summary>
            Glow,
            /// <summary>Turns a few degrees one way and the other (paper in a draught).</summary>
            Sway,
        }

        private const int GlowTextureSize = 64;
        private static Sprite softCircle;

        [SerializeField] private Kind kind = Kind.Bob;
        [Tooltip("Strength: 1 = the kind's normal amount.")]
        [SerializeField, Min(0f)] private float amount = 1f;
        [Tooltip("1 = the kind's normal speed.")]
        [SerializeField, Min(0.01f)] private float speed = 1f;
        [Tooltip("Glow: its colour (clear: the sprite's own, softened).")]
        [SerializeField] private Color tint = Color.clear;

        [Header("Bob")]
        [SerializeField, Min(0f)] private float bobHeight = 0.07f;
        [SerializeField, Min(0.01f)] private float bobPeriod = 2.6f;

        [Header("Ripple")]
        [Tooltip("Scale at the start and the end of one ring, times the object's own scale.")]
        [SerializeField, Min(0f)] private float rippleFrom = 0.35f;
        [SerializeField, Min(0f)] private float rippleTo = 1.2f;
        [SerializeField, Min(0.1f)] private float rippleTime = 2.6f;
        [Tooltip("Seconds between rings (random in this range).")]
        [SerializeField] private Vector2 rippleGap = new Vector2(0.6f, 2.2f);

        [Header("Flame")]
        [SerializeField, Min(0f)] private float flameStretch = 0.12f;
        [SerializeField, Min(0f)] private float flameDim = 0.2f;
        [Tooltip("The light: this share of its brightness comes and goes.")]
        [SerializeField, Range(0f, 1f)] private float flameLight = 0.35f;

        [Header("Neon")]
        [Tooltip("Share of the time it is stuttering.")]
        [SerializeField, Range(0f, 1f)] private float neonCut = 0.07f;
        [SerializeField, Range(0f, 1f)] private float neonCutAlpha = 0.3f;

        [Header("Pulse / Glow / Sway")]
        [SerializeField, Min(0f)] private float pulseScale = 0.07f;
        [SerializeField, Min(0.1f)] private float pulsePeriod = 2.4f;
        [Tooltip("Glow: width of the glow, times the sprite's width.")]
        [SerializeField, Min(0.1f)] private float glowSize = 1.9f;
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.4f;
        [SerializeField, Min(0.1f)] private float glowPeriod = 3.2f;
        [SerializeField, Min(0f)] private float swayDegrees = 4f;
        [SerializeField, Min(0.1f)] private float swayPeriod = 3.4f;

        private static readonly List<IdleMotion> live = new List<IdleMotion>();

        private SpriteRenderer sprite, glow;
        private Light2D lamp;
        private float lampIntensity;
        private Vector3 basePosition, baseScale;
        private Quaternion baseRotation;
        private Color baseColor;
        private float phase, cycleStart, cycleLength;
        private bool captured;

        public Kind Motion => kind;
        /// <summary>The soft glow under it (Glow).</summary>
        public SpriteRenderer SoftGlow => glow;
        /// <summary>Its own light (Flame, Neon), if it has one.</summary>
        public Light2D Lamp => lamp;
        /// <summary>Every IdleMotion that is on right now (smoke).</summary>
        public static IReadOnlyList<IdleMotion> Live => live;
        /// <summary>Neon stutters since the game started (smoke).</summary>
        public static int NeonCuts { get; private set; }

        public static int Count(Kind k)
        {
            int n = 0;
            foreach (IdleMotion m in live)
                if (m != null && m.kind == k)
                    n++;
            return n;
        }

        /// <summary>Sets the motion (call right after AddComponent).</summary>
        public void Set(Kind motion, float strength = 1f, float rate = 1f)
        {
            kind = motion;
            amount = strength;
            speed = rate;
        }

        /// <summary>Glow: its colour (call right after Set).</summary>
        public void SetTint(Color colour) => tint = colour;

        private void Awake() => Capture();

        private void Capture()
        {
            sprite = GetComponent<SpriteRenderer>();
            lamp = GetComponentInChildren<Light2D>();
            lampIntensity = lamp != null ? lamp.intensity : 0f;
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            baseRotation = transform.localRotation;
            baseColor = sprite != null ? sprite.color : Color.white;
            phase = Random.value * 100f;
            cycleStart = Time.time - Random.value * rippleTime; // rings already on the water at the start
            cycleLength = rippleTime + Random.Range(rippleGap.x, rippleGap.y);
            captured = true;
        }

        private void OnEnable() => live.Add(this);

        private void Start()
        {
            if (kind == Kind.Glow && sprite != null && glow == null)
            {
                var go = new GameObject("Soft glow");
                go.transform.SetParent(transform, false);
                glow = go.AddComponent<SpriteRenderer>();
                glow.sprite = SoftCircle();
                glow.sortingLayerID = sprite.sortingLayerID;
                glow.sortingOrder = sprite.sortingOrder - 1;
                glow.sharedMaterial = sprite.sharedMaterial;
            }
        }

        private void OnDisable()
        {
            live.Remove(this);
            if (!captured)
                return;
            // Put back only what this kind moves (something else may own the rest, e.g. a note's tint and size).
            switch (kind)
            {
                case Kind.Bob:
                    transform.localPosition = basePosition;
                    break;
                case Kind.Ripple:
                case Kind.Pulse:
                case Kind.Flame:
                    transform.localScale = baseScale;
                    if (sprite != null)
                        sprite.color = baseColor;
                    break;
                case Kind.Neon:
                    if (sprite != null)
                        sprite.color = baseColor;
                    break;
                case Kind.Sway:
                    transform.localRotation = baseRotation;
                    break;
            }
            if (lamp != null && (kind == Kind.Flame || kind == Kind.Neon))
                lamp.intensity = lampIntensity;
        }

        /// <summary>Takes the current position, scale, colour and light as the rest pose (after something else moved it).</summary>
        public void Rebase() => Capture();

        private void LateUpdate()
        {
            float t = Time.time * speed + phase;
            switch (kind)
            {
                case Kind.Bob:
                    transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / bobPeriod) * bobHeight * amount);
                    break;
                case Kind.Ripple:
                    Ripple();
                    break;
                case Kind.Flame:
                    Flame(t);
                    break;
                case Kind.Neon:
                    Neon(t);
                    break;
                case Kind.Pulse:
                {
                    float s = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / pulsePeriod);
                    transform.localScale = baseScale * (1f + pulseScale * amount * s);
                    if (sprite != null)
                        sprite.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (0.7f + 0.3f * s));
                    break;
                }
                case Kind.Glow:
                    Glow(t);
                    break;
                case Kind.Sway:
                    transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f,
                        swayDegrees * amount * Mathf.Sin(t * Mathf.PI * 2f / swayPeriod));
                    break;
            }
        }

        private void Flame(float t)
        {
            // Two noises: a quick lick and a slower breath, so it never repeats like a sine.
            float n = Mathf.PerlinNoise(phase, t * 7f) * 0.65f + Mathf.PerlinNoise(phase + 31f, t * 2.3f) * 0.35f; // 0..1
            float k = n * 2f - 1f;
            float stretch = flameStretch * amount * k;
            transform.localScale = new Vector3(baseScale.x * (1f - stretch * 0.45f), baseScale.y * (1f + stretch), baseScale.z);
            if (sprite != null)
            {
                float dim = 1f - flameDim * amount * (1f - n);
                sprite.color = new Color(baseColor.r * dim, baseColor.g * dim, baseColor.b * dim, baseColor.a);
            }
            if (lamp != null)
                lamp.intensity = lampIntensity * (1f - flameLight * amount * 0.5f + flameLight * amount * (n - 0.5f));
        }

        private void Neon(float t)
        {
            float n = Mathf.PerlinNoise(phase, t * 2.4f);
            bool cut = n < neonCut * amount * 2.2f; // Perlin noise is rarely below ~0.15: a short stutter now and then
            float buzz = 0.94f + 0.06f * Mathf.PerlinNoise(phase + 17f, t * 30f);
            float a = cut ? neonCutAlpha : buzz;
            if (sprite != null)
            {
                bool wasOn = sprite.color.a > baseColor.a * 0.6f;
                sprite.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * a);
                if (cut && wasOn)
                    NeonCuts++;
            }
            if (lamp != null)
                lamp.intensity = lampIntensity * (cut ? 0.15f : buzz);
        }

        private void Glow(float t)
        {
            if (glow == null || sprite == null)
                return;
            float breath = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / glowPeriod);
            Color c = tint.a > 0f ? tint : sprite.color;
            float width = sprite.sprite != null ? sprite.sprite.bounds.size.x : 1f;
            glow.transform.localScale = Vector3.one * width * glowSize * (0.92f + 0.08f * breath);
            glow.color = new Color(c.r, c.g, c.b, glowAlpha * amount * (0.55f + 0.45f * breath) * (tint.a > 0f ? tint.a : 1f));
            glow.enabled = sprite.enabled;
        }

        private void Ripple()
        {
            float age = (Time.time - cycleStart) * speed;
            if (age >= cycleLength)
            {
                cycleStart = Time.time;
                cycleLength = rippleTime + Random.Range(rippleGap.x, rippleGap.y);
                age = 0f;
            }
            float k = Mathf.Clamp01(age / rippleTime);
            float grow = 1f - (1f - k) * (1f - k); // fast at first, then slower, like a ring on water
            float s = Mathf.Lerp(rippleFrom, rippleTo, grow) * amount;
            transform.localScale = new Vector3(baseScale.x * s, baseScale.y * s, baseScale.z);
            if (sprite != null)
            {
                // Fades in for the first tenth, then out: never a hard ring that sits there like a target marker.
                float a = k < 0.1f ? k / 0.1f : Mathf.Pow(1f - (k - 0.1f) / 0.9f, 1.5f);
                sprite.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (age < rippleTime ? a : 0f));
            }
        }

        /// <summary>A white disc that fades out to the edge, one world unit wide (made once, no texture asset).</summary>
        private static Sprite SoftCircle()
        {
            if (softCircle != null)
                return softCircle;
            var tex = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "IdleMotionSoftGlow",
            };
            float r = GlowTextureSize * 0.5f;
            var px = new Color[GlowTextureSize * GlowTextureSize];
            for (int y = 0; y < GlowTextureSize; y++)
                for (int x = 0; x < GlowTextureSize; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    px[y * GlowTextureSize + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            softCircle = Sprite.Create(tex, new Rect(0, 0, GlowTextureSize, GlowTextureSize), new Vector2(0.5f, 0.5f), GlowTextureSize);
            softCircle.name = "Soft glow";
            return softCircle;
        }
    }
}
