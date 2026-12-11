using System.Collections.Generic;
using Game.Bosses;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Art
{
    /// <summary>
    /// Makes a boss a presence (look pass 3), on the boss's root; draws around its "Body" sprite and never moves a collider:
    ///   - a bigger body (Adam Smashed), a soft glow of its own shape behind it and a light (stronger in phase 2);
    ///   - a phase-2 piece popped on with a few marks where it is attached: Adam's implant (a spinning gear with its own
    ///     pulsing light, bolted on), Godrick's dragon head (glued on);
    ///   - a slow pulse and a soft dark aura (ASSIST), and glitch flickers that come more often as its HP drops.
    /// Colours and sprites are set per boss by ArtApplier; a field left empty turns that part off.
    /// </summary>
    public class BossPresence : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [Tooltip("The body drawn this much bigger (the collider keeps its size).")]
        [SerializeField, Min(0.1f)] private float bodyScale = 1f;

        [Header("Pulse")]
        [Tooltip("How much the body swells and shrinks (share of its size); 0: still.")]
        [SerializeField, Min(0f)] private float pulseAmount;
        [SerializeField, Min(0.1f)] private float pulsePeriod = 3f;

        [Header("Glow (its own shape, behind it)")]
        [SerializeField] private Color glowColor = Color.clear;
        [SerializeField] private Color phase2GlowColor = Color.clear;
        [SerializeField, Min(1f)] private float glowScale = 1.2f;
        [SerializeField, Min(1f)] private float phase2GlowScale = 1.35f;
        [Tooltip("A light on the boss (0: none).")]
        [SerializeField, Min(0f)] private float lightRadius;
        [SerializeField, Min(0f)] private float lightIntensity = 0.7f;

        [Header("Aura (dark, two soft layers)")]
        [SerializeField] private Color auraColor = Color.clear;
        [SerializeField, Min(1f)] private float auraScale = 1.4f;

        [Header("Phase 2 piece")]
        [SerializeField] private Sprite phase2Sprite;
        [SerializeField] private Color phase2Color = Color.white;
        [Tooltip("Where it sits, in the boss's own units (from its centre).")]
        [SerializeField] private Vector2 phase2Offset;
        [SerializeField, Min(0.05f)] private float phase2Size = 1f;
        [SerializeField] private float phase2Tilt;
        [SerializeField] private bool phase2FlipX;
        [Tooltip("Degrees per second (a gear); 0: it bobs instead.")]
        [SerializeField] private float phase2Spin;
        [Tooltip("A pulsing light on the piece (0: none).")]
        [SerializeField, Min(0f)] private float phase2LightRadius;
        [SerializeField] private Color phase2LightColor = Color.white;
        [Tooltip("Bolts or glue marks where it is attached.")]
        [SerializeField] private Sprite seamSprite;
        [SerializeField] private Color seamColor = Color.white;
        [SerializeField, Min(0)] private int seams = 3;
        [SerializeField, Min(0.05f)] private float popTime = 0.45f;

        [Header("Glitch (more often as HP drops)")]
        [SerializeField] private Sprite glitchSprite;
        [SerializeField] private Color glitchColorA = Color.clear;
        [SerializeField] private Color glitchColorB = Color.clear;
        [Tooltip("Seconds between flickers at full HP, and near death.")]
        [SerializeField, Min(0.05f)] private float glitchGapFull = 2.6f;
        [SerializeField, Min(0.05f)] private float glitchGapLow = 0.25f;
        [SerializeField, Min(0.02f)] private float glitchTime = 0.1f;
        [Tooltip("How far the body jumps sideways in a flicker (units, at full HP; double near death).")]
        [SerializeField, Min(0f)] private float glitchShift = 0.08f;

        private static readonly List<BossPresence> live = new List<BossPresence>();

        private IPhasedBoss phased;
        private Health health;
        private Transform bodyT;
        private Vector3 bodyHome, bodyBaseScale;
        private SpriteRenderer glow, auraNear, auraFar, piece;
        private readonly List<SpriteRenderer> seamMarks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> slices = new List<SpriteRenderer>();
        private Light2D bossLight, pieceLight;
        private float pieceShownAt = -1f, nextGlitch, glitchEnds = -1f;
        private bool started;

        public static IReadOnlyList<BossPresence> Live => live;
        /// <summary>The phase-2 piece is on (and how big it is drawn, in world units).</summary>
        public bool PieceShown => piece != null && piece.enabled && pieceShownAt >= 0f;
        public float PieceSize => piece != null ? piece.bounds.size.y : 0f;
        public bool Glowing => glow != null && glow.enabled && glow.color.a > 0.05f;
        public bool HasAura => auraNear != null && auraNear.color.a > 0.05f;
        public bool HasLight => bossLight != null && bossLight.enabled;
        public float BodyScale => bodyScale;
        public float DrawnHeight => body != null ? body.bounds.size.y : 0f;
        public int Glitches { get; private set; }
        /// <summary>Seconds between glitch flickers right now (0: it doesn't glitch).</summary>
        public float GlitchGap => glitchSprite != null ? Mathf.Lerp(glitchGapLow, glitchGapFull, HealthLeft) : 0f;

        private float HealthLeft => health != null ? Mathf.Clamp01(health.Normalized) : 1f;

        private void Awake()
        {
            phased = GetComponent<IPhasedBoss>();
            health = GetComponent<Health>();
        }

        private void OnEnable() => live.Add(this);

        private void OnDisable()
        {
            live.Remove(this);
            if (started && bodyT != null)
            {
                bodyT.localPosition = bodyHome;
                bodyT.localScale = bodyBaseScale;
            }
        }

        private void Start()
        {
            if (body == null)
                return;
            bodyT = body.transform;
            bodyHome = bodyT.localPosition;
            bodyBaseScale = bodyT.localScale * bodyScale;
            bodyT.localScale = bodyBaseScale;
            started = true;

            // The bar above the head moves up with the bigger body.
            if (bodyScale > 1f && transform.Find("HealthBar") is Transform bar)
                bar.localPosition += Vector3.up * (body.sprite != null ? body.sprite.bounds.extents.y : 0.5f) *
                                     (bodyBaseScale.y - bodyBaseScale.y / bodyScale);

            int order = body.sortingOrder;
            if (auraColor.a > 0f)
            {
                auraFar = Copy("Aura far", order - 3);
                auraNear = Copy("Aura", order - 2);
            }
            if (glowColor.a > 0f || phase2GlowColor.a > 0f)
                glow = Copy("Glow", order - 1);
            if (lightRadius > 0f)
                bossLight = AddLight("Boss light", transform, lightRadius, glowColor, lightIntensity);
            if (phase2Sprite != null)
            {
                piece = Make("Phase 2 piece", transform, phase2Sprite, phase2Color, order + 1);
                piece.flipX = phase2FlipX;
                piece.enabled = false;
                if (phase2LightRadius > 0f)
                {
                    pieceLight = AddLight("Phase 2 light", piece.transform, phase2LightRadius, phase2LightColor, 0f);
                    pieceLight.enabled = false;
                }
                if (seamSprite != null)
                    for (int i = 0; i < seams; i++)
                    {
                        SpriteRenderer mark = Make($"Seam {i + 1}", transform, seamSprite, seamColor, order + 2);
                        mark.enabled = false;
                        seamMarks.Add(mark);
                    }
            }
            nextGlitch = Time.time + glitchGapFull * Random.Range(0.4f, 1f);
        }

        private SpriteRenderer Copy(string name, int order)
        {
            var r = Make(name, bodyT, body.sprite, Color.clear, order);
            r.transform.localPosition = Vector3.zero;
            return r;
        }

        private SpriteRenderer Make(string name, Transform parent, Sprite sprite, Color colour, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = colour;
            r.sortingLayerID = body.sortingLayerID;
            r.sortingOrder = order;
            r.sharedMaterial = body.sharedMaterial;
            return r;
        }

        private static Light2D AddLight(string name, Transform parent, float radius, Color colour, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.2f;
            l.color = new Color(colour.r, colour.g, colour.b, 1f);
            l.intensity = intensity;
            l.falloffIntensity = 0.7f;
            return l;
        }

        private void LateUpdate()
        {
            if (!started || body == null)
                return;
            bool phase2 = phased != null && phased.InPhase2;
            bool dead = health != null && health.IsDead;
            float t = Time.time;

            float pulse = pulseAmount > 0f ? 1f + pulseAmount * Mathf.Sin(t * 2f * Mathf.PI / pulsePeriod) : 1f;
            bodyT.localScale = bodyBaseScale * pulse;

            float breathe = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / 2.2f);
            if (glow != null)
            {
                Color c = phase2 && phase2GlowColor.a > 0f ? phase2GlowColor : glowColor;
                float scale = phase2 ? phase2GlowScale : glowScale;
                Follow(glow, scale * (1f + 0.04f * breathe), c * new Color(1f, 1f, 1f, (0.75f + 0.25f * breathe) * body.color.a));
            }
            if (auraNear != null)
            {
                Follow(auraNear, auraScale * (1f + 0.05f * breathe), auraColor * new Color(1f, 1f, 1f, body.color.a));
                Follow(auraFar, auraScale * (1.35f + 0.1f * breathe), auraColor * new Color(1f, 1f, 1f, 0.45f * body.color.a));
            }
            if (bossLight != null)
            {
                bossLight.color = phase2 && phase2GlowColor.a > 0f ? Opaque(phase2GlowColor) : Opaque(glowColor);
                bossLight.intensity = lightIntensity * (phase2 ? 1.5f : 1f) * (0.85f + 0.15f * breathe);
                bossLight.enabled = !dead;
            }

            UpdatePiece(phase2 && !dead, t);
            UpdateGlitch(dead, t);
        }

        /// <summary>A copy of the body's current frame behind it, bigger.</summary>
        private void Follow(SpriteRenderer r, float scale, Color colour)
        {
            r.sprite = body.sprite;
            r.flipX = body.flipX;
            r.transform.localScale = Vector3.one * scale;
            r.color = colour;
            r.enabled = body.enabled;
            r.sharedMaterial = body.sharedMaterial;
        }

        private static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);

        private void UpdatePiece(bool on, float t)
        {
            if (piece == null)
                return;
            if (on && pieceShownAt < 0f)
                pieceShownAt = t;
            piece.enabled = on;
            if (pieceLight != null)
                pieceLight.enabled = on;
            foreach (SpriteRenderer mark in seamMarks)
                mark.enabled = on;
            if (!on)
                return;

            // Pops on (a little too big, then settles), then spins (a gear) or bobs (a head) where it is attached.
            float k = Mathf.Clamp01((t - pieceShownAt) / popTime);
            float pop = k < 1f ? Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.35f * Mathf.Sin(k * Mathf.PI)) : 1f;
            Vector3 at = phase2Offset;
            float tilt = phase2Tilt;
            if (Mathf.Approximately(phase2Spin, 0f))
            {
                at.y += 0.06f * Mathf.Sin(t * 2.4f);
                tilt += 5f * Mathf.Sin(t * 1.7f);
            }
            else
                tilt += phase2Spin * (t - pieceShownAt);
            piece.transform.localPosition = at;
            piece.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            float size = phase2Size / Mathf.Max(0.01f, phase2Sprite.bounds.size.y);
            piece.transform.localScale = Vector3.one * size * pop;
            piece.color = phase2Color * new Color(1f, 1f, 1f, body.color.a);
            if (pieceLight != null)
                pieceLight.intensity = 0.6f + 0.5f * (0.5f + 0.5f * Mathf.Sin(t * 5f));

            // The marks sit on the seam between the piece and the body (from the piece towards the centre).
            for (int i = 0; i < seamMarks.Count; i++)
            {
                float along = 0.35f + 0.2f * i / Mathf.Max(1, seamMarks.Count - 1);
                Vector2 side = new Vector2(-phase2Offset.y, phase2Offset.x).normalized * (0.22f * (i - (seamMarks.Count - 1) * 0.5f));
                seamMarks[i].transform.localPosition = (Vector3)(phase2Offset * (1f - along) + side);
                seamMarks[i].transform.localScale = Vector3.one * 0.45f * pop;
                seamMarks[i].transform.localRotation = Quaternion.Euler(0f, 0f, 20f * i);
            }
        }

        private void UpdateGlitch(bool dead, float t)
        {
            if (glitchSprite == null)
                return;
            bool on = !dead && t < glitchEnds;
            if (!dead && t >= nextGlitch && !on)
            {
                Glitches++;
                glitchEnds = t + glitchTime * Random.Range(0.7f, 1.4f);
                float gap = GlitchGap;
                nextGlitch = t + gap * Random.Range(0.6f, 1.4f);
                on = true;
                float hurt = 1f - HealthLeft;
                int count = 1 + Mathf.RoundToInt(hurt * 3f);
                while (slices.Count < count)
                    slices.Add(Make($"Glitch {slices.Count + 1}", bodyT, glitchSprite, Color.clear, body.sortingOrder + 1));
                Bounds b = body.sprite != null ? body.sprite.bounds : new Bounds(Vector3.zero, Vector3.one);
                for (int i = 0; i < slices.Count; i++)
                {
                    SpriteRenderer s = slices[i];
                    bool use = i < count;
                    s.enabled = use;
                    if (!use)
                        continue;
                    float y = Random.Range(b.min.y, b.max.y);
                    float x = Random.Range(-0.2f, 0.2f) * b.size.x;
                    float w = b.size.x * Random.Range(0.6f, 1.3f) / Mathf.Max(0.01f, glitchSprite.bounds.size.x);
                    float h = b.size.y * Random.Range(0.05f, 0.11f) / Mathf.Max(0.01f, glitchSprite.bounds.size.y);
                    s.transform.localPosition = new Vector3(x, y, 0f);
                    s.transform.localScale = new Vector3(w, h, 1f);
                    s.color = i % 2 == 0 ? glitchColorA : glitchColorB;
                }
                float shift = glitchShift * (1f + hurt) * (Random.value < 0.5f ? -1f : 1f);
                bodyT.localPosition = bodyHome + Vector3.right * shift;
            }
            if (!on)
            {
                bodyT.localPosition = bodyHome;
                foreach (SpriteRenderer s in slices)
                    s.enabled = false;
            }
        }
    }
}
