using System.Collections.Generic;
using Game.Dungeon;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Art
{
    /// <summary>
    /// Plays the floor's FloorAtmosphereData (S8 item 10): sprite particles kept in a box around the camera (rain,
    /// embers, leaves, floating words), ripples in the room on screen, neon that cuts out (the dressing's lights),
    /// glitching dressing sprites, and parallax backdrops in the void around the rooms (each room gets a backing in the
    /// void colour, so the backdrops don't show through the floor tiles' gaps). Visual only, own randomness.
    /// Runs after the camera has moved (execution order), so the backdrops don't lag a frame.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class Atmosphere : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [SerializeField] private RoomDressing dressing;
        [SerializeField] private List<FloorAtmosphereData> floors = new List<FloorAtmosphereData>();
        [Tooltip("A story scene without a floor: this atmosphere plays from the start (S8 item 12).")]
        [SerializeField] private FloorAtmosphereData place;
        [Tooltip("Particles over the rooms (rain, embers, leaves): under the HUD, over the world. Motes sit just over the floor.")]
        [SerializeField] private int overOrder = 19;
        [SerializeField] private int underOrder = 1;
        [SerializeField] private int backingOrder = -5;
        [SerializeField] private int rippleOrder = 1;
        [Tooltip("The particle box reaches this far past the edges of the view.")]
        [SerializeField, Min(0f)] private float margin = 1.5f;

        private class Bit
        {
            public Transform T;
            /// <summary>Its sprite, or a whole word's letters.</summary>
            public SpriteRenderer[] Rs;
            public Vector2 Pos, Vel;
            public float Phase, Spin, Alpha;
            public FloorAtmosphereData.Particles Kind;
            /// <summary>Floats near the player for Life seconds, then fades out and comes back ahead of him.</summary>
            public bool Near;
            public float Age, Life;
        }

        private class Ring
        {
            public SpriteRenderer R;
            public float Age, Fade;
        }

        /// <summary>Seconds a word near the player takes to fade in or out.</summary>
        private const float NearFade = 1f;

        private class Glitched
        {
            public SpriteRenderer R;
            public Vector3 Home;
            public Color Colour;
            public float Until;
        }

        private readonly List<Bit> bits = new List<Bit>();
        private readonly List<Ring> rings = new List<Ring>();
        private readonly List<Glitched> glitched = new List<Glitched>();
        private readonly List<(Light2D light, float intensity, SpriteRenderer sprite)> neon = new List<(Light2D, float, SpriteRenderer)>();
        private readonly List<SpriteRenderer> glitchable = new List<SpriteRenderer>();
        private readonly List<(Transform t, FloorAtmosphereData.Backdrop b, int index)> backdrop = new List<(Transform, FloorAtmosphereData.Backdrop, int)>();
        private readonly List<SpriteRenderer> backings = new List<SpriteRenderer>();
        private System.Random random = new System.Random(1);
        private Transform root;
        private Camera cam;
        private float rippleDebt, glitchDebt;
        private bool dressingTaken;
        private static Sprite white;

        public FloorAtmosphereData Current { get; private set; }
        public int ParticleCount => bits.Count;
        public int BackdropCount => backdrop.Count;
        public int BackingCount => backings.Count;
        public int NeonCount => neon.Count;
        /// <summary>Totals since the floor started (smoke).</summary>
        public int RipplesSpawned { get; private set; }
        /// <summary>Particles drawn as whole words, and the shortest of them in letters (smoke: no stray single letters).</summary>
        public int WordParticles { get; private set; }
        public int ShortestWord { get; private set; }
        public int Glitches { get; private set; }
        public int NeonCuts { get; private set; }

        private void OnEnable()
        {
            if (generator != null)
                generator.Generated += HandleGenerated;
        }

        private void OnDisable()
        {
            if (generator != null)
                generator.Generated -= HandleGenerated;
        }

        private void Start()
        {
            if (generator != null && generator.AllRooms.Count > 0 && Current == null)
                HandleGenerated(generator);
            else if (generator == null && place != null && Current == null)
                Setup(place, 1);
        }

        private FloorAtmosphereData Find(int level, int floor)
        {
            foreach (FloorAtmosphereData d in floors)
                if (d != null && d.level == level && d.floor == floor)
                    return d;
            return null;
        }

        private void HandleGenerated(FloorGenerator _)
        {
            FloorAtmosphereData data = generator.Floor != null ? Find(generator.Floor.LevelNumber, generator.Floor.FloorNumber) : null;
            Setup(data, generator.UsedSeed * 17 + (data != null ? data.level * 5 + data.floor : 0));
        }

        private void Setup(FloorAtmosphereData data, int seed)
        {
            if (root != null)
                Destroy(root.gameObject);
            bits.Clear(); rings.Clear(); glitched.Clear(); neon.Clear(); glitchable.Clear(); backdrop.Clear(); backings.Clear();
            RipplesSpawned = Glitches = NeonCuts = WordParticles = 0;
            ShortestWord = int.MaxValue;
            dressingTaken = false;
            cam = Camera.main;
            Current = data;
            if (Current == null || cam == null)
                return;
            random = new System.Random(seed);
            root = new GameObject("Atmosphere").transform;

            Color backingColour = Current.roomBacking.a > 0f ? Current.roomBacking : cam.backgroundColor;
            if (Current.backdrops.Count > 0 && generator != null)
                foreach (Room room in generator.AllRooms)
                {
                    if (room == null)
                        continue;
                    SpriteRenderer b = Sprite(room.transform, "Backing", White, backingColour, backingOrder);
                    b.transform.localScale = new Vector3(room.Size.x, room.Size.y, 1f);
                    backings.Add(b);
                }

            foreach (FloorAtmosphereData.Backdrop b in Current.backdrops)
                for (int i = 0; i < b.count && b.sprites.Count > 0; i++)
                {
                    SpriteRenderer r = Sprite(root, b.name, b.sprites[i % b.sprites.Count], b.tint, b.order);
                    r.transform.localScale = new Vector3(b.scale.x, b.scale.y, 1f);
                    backdrop.Add((r.transform, b, i));
                }

            Vector2 half = Half();
            Vector2 centre = cam.transform.position;
            foreach (FloorAtmosphereData.Particles kind in Current.particles)
            {
                bool words = kind.words != null && kind.words.Count > 0 && kind.sprites.Count >= 26;
                int near = Mathf.RoundToInt(kind.count * kind.nearPlayer);
                for (int i = 0; i < kind.count && kind.sprites.Count > 0; i++)
                {
                    Transform t;
                    SpriteRenderer[] rs;
                    if (words)
                        t = Word(root, kind, kind.words[random.Next(kind.words.Count)], out rs);
                    else
                    {
                        SpriteRenderer r = Sprite(root, kind.name, kind.sprites[random.Next(kind.sprites.Count)], kind.tint,
                            kind.overRooms ? overOrder : underOrder);
                        t = r.transform;
                        rs = new[] { r };
                    }
                    float size = 1f + Range(-kind.sizeJitter, kind.sizeJitter);
                    t.localScale = new Vector3(kind.scale.x * size, kind.scale.y * size, 1f);
                    t.rotation = Quaternion.Euler(0f, 0f, kind.angle);
                    var bit = new Bit
                    {
                        T = t, Rs = rs, Kind = kind,
                        Pos = centre + new Vector2(Range(-half.x, half.x), Range(-half.y, half.y)),
                        Vel = new Vector2(Range(kind.velocityMin.x, kind.velocityMax.x), Range(kind.velocityMin.y, kind.velocityMax.y)),
                        Phase = Range(0f, 100f),
                        Spin = kind.spin * (random.Next(2) == 0 ? -1f : 1f),
                        Alpha = Range(kind.alphaMin, kind.alphaMax),
                        Near = i < near,
                    };
                    if (bit.Near)
                    {
                        Respawn(bit, Vector2.zero);
                        bit.Age = Range(0f, bit.Life); // not all fading in together
                    }
                    bits.Add(bit);
                }
            }
        }

        /// <summary>A whole word in the alphabet sprites (A-Z in order), centred on its object; the object is the particle.</summary>
        private Transform Word(Transform parent, FloorAtmosphereData.Particles kind, string word, out SpriteRenderer[] letters)
        {
            var go = new GameObject($"{kind.name} {word}");
            go.transform.SetParent(parent, false);
            var list = new List<SpriteRenderer>();
            int order = kind.overRooms ? overOrder : underOrder;
            for (int i = 0; i < word.Length; i++)
            {
                int index = char.ToUpperInvariant(word[i]) - 'A';
                if (index < 0 || index >= 26)
                    continue;
                SpriteRenderer r = Sprite(go.transform, word[i].ToString(), kind.sprites[index], kind.tint, order);
                r.transform.localPosition = new Vector3((i - (word.Length - 1) * 0.5f) * kind.letterSpacing, 0f, 0f);
                list.Add(r);
            }
            letters = list.ToArray();
            WordParticles++;
            ShortestWord = Mathf.Min(ShortestWord, letters.Length);
            return go.transform;
        }

        /// <summary>A word near the player starts again: a new spot around him, a bit ahead of where he's going.</summary>
        private void Respawn(Bit b, Vector2 playerVelocity)
        {
            Transform player = Game.Combat.PlayerLocator.PlayerTransform;
            Vector2 at = player != null ? (Vector2)player.position : (Vector2)cam.transform.position;
            float r = b.Kind.nearRadius;
            Vector2 ahead = playerVelocity.sqrMagnitude > 0.25f ? playerVelocity.normalized * r * 0.8f : Vector2.zero;
            float angle = Range(0f, Mathf.PI * 2f), distance = Range(r * 0.35f, r);
            b.Pos = at + ahead + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            b.Life = Range(b.Kind.nearLifetime.x, Mathf.Max(b.Kind.nearLifetime.x, b.Kind.nearLifetime.y));
            b.Age = 0f;
        }

        private float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

        private Vector2 Half() => new Vector2(cam.orthographicSize * cam.aspect + margin, cam.orthographicSize + margin);

        private static Sprite White
        {
            get
            {
                if (white != null)
                    return white;
                var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                white = UnityEngine.Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                return white;
            }
        }

        private static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Color tint, int order)
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? "Atmosphere" : name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = tint;
            r.sortingOrder = order;
            return r;
        }

        private void TakeDressing()
        {
            if (dressingTaken || dressing == null || !dressing.Dressed)
                return;
            dressingTaken = true;
            foreach (DressingRoot d in FindObjectsByType<DressingRoot>())
            {
                if (Current.neonFlicker > 0f)
                    foreach (Light2D light in d.GetComponentsInChildren<Light2D>())
                        if (light.transform.parent != d.transform && // a prop's own light, not a room light
                            !(light.transform.parent.TryGetComponent(out IdleMotion m) && (m.Motion == IdleMotion.Kind.Flame || m.Motion == IdleMotion.Kind.Neon))) // that flickers itself
                            neon.Add((light, light.intensity, light.transform.parent.GetComponent<SpriteRenderer>()));
                if (Current.glitch.perSecond > 0f)
                    glitchable.AddRange(d.GetComponentsInChildren<SpriteRenderer>());
            }
        }

        private void LateUpdate()
        {
            if (Current == null || cam == null)
                return;
            TakeDressing();
            float dt = Time.deltaTime;
            float t = Time.time;
            Vector2 centre = cam.transform.position;
            Vector2 half = Half();

            Vector2 playerVelocity = Vector2.zero;
            GameObject player = Game.Combat.PlayerLocator.Player;
            if (player != null && player.TryGetComponent(out Rigidbody2D playerBody))
                playerVelocity = playerBody.linearVelocity;
            foreach (Bit b in bits)
            {
                b.Pos += b.Vel * dt;
                b.Age += dt;
                if (b.Near)
                {
                    if (b.Age > b.Life + NearFade)
                        Respawn(b, playerVelocity);
                }
                else
                {
                    // Keep it in the box around the camera (wraps to the other side).
                    Vector2 d = b.Pos - centre;
                    if (d.x < -half.x) b.Pos.x += half.x * 2f; else if (d.x > half.x) b.Pos.x -= half.x * 2f;
                    if (d.y < -half.y) b.Pos.y += half.y * 2f; else if (d.y > half.y) b.Pos.y -= half.y * 2f;
                }
                float sway = b.Kind.sway > 0f ? Mathf.Sin(t * b.Kind.swaySpeed + b.Phase) * b.Kind.sway : 0f;
                b.T.position = new Vector3(b.Pos.x + sway, b.Pos.y, 0f);
                if (b.Spin != 0f)
                    b.T.Rotate(0f, 0f, b.Spin * dt);
                float a = b.Alpha;
                if (b.Kind.twinkle > 0f)
                    a *= 1f - b.Kind.twinkle * (0.5f + 0.5f * Mathf.Sin(t * 6f + b.Phase * 3f));
                if (b.Near)
                    a *= Mathf.Clamp01(b.Age / NearFade) * Mathf.Clamp01((b.Life + NearFade - b.Age) / NearFade);
                Color c = b.Kind.tint;
                var colour = new Color(c.r, c.g, c.b, c.a * a);
                foreach (SpriteRenderer r in b.Rs)
                    r.color = colour;
            }

            foreach (var (tr, b, i) in backdrop)
            {
                float span = b.count * b.spacing;
                float x = (i - (b.count - 1) * 0.5f) * b.spacing + b.x - centre.x * (1f - b.parallax);
                x = Mathf.Repeat(x + span * 0.5f, span) - span * 0.5f;
                float y = b.y - centre.y * (1f - b.parallax) * 0.25f;
                tr.position = new Vector3(centre.x + x, centre.y + y, 0f);
            }

            UpdateRipples(dt);
            UpdateNeon(t);
            UpdateGlitch(dt, t);
        }

        private void UpdateRipples(float dt)
        {
            FloorAtmosphereData.Ripples r = Current.ripples;
            if (r == null || r.sprite == null || r.perSecond <= 0f)
                return;
            rippleDebt += r.perSecond * dt;
            while (rippleDebt >= 1f)
            {
                rippleDebt -= 1f;
                Room room = RoomOnScreen();
                if (room == null)
                    break;
                Vector2 h = room.Size * 0.5f - Vector2.one * 1.5f;
                Vector2 at = (Vector2)room.transform.position + new Vector2(Range(-h.x, h.x), Range(-h.y, h.y));
                // Look pass 3: a few soft rings one after the other, each fainter (not one dotted circle like a target).
                for (int k = 0; k < Mathf.Max(1, r.rings); k++)
                {
                    SpriteRenderer s = Sprite(root, "Ripple", r.sprite, Color.clear, rippleOrder);
                    s.transform.position = at;
                    s.transform.localScale = Vector3.zero;
                    rings.Add(new Ring { R = s, Age = -k * r.ringDelay, Fade = Mathf.Max(0.2f, 1f - 0.35f * k) });
                }
                RipplesSpawned++;
            }
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                Ring ring = rings[i];
                ring.Age += dt;
                float k = ring.Age / r.lifetime;
                if (k >= 1f || ring.R == null)
                {
                    if (ring.R != null)
                        Destroy(ring.R.gameObject);
                    rings.RemoveAt(i);
                    continue;
                }
                if (k < 0f)
                    continue; // a later ring of the same ripple, not started yet
                float grow = 1f - (1f - k) * (1f - k); // quick at first, then slower, like a ring on water
                float s = Mathf.Lerp(r.startScale, r.endScale, grow);
                ring.R.transform.localScale = new Vector3(s, s * 0.6f, 1f);
                float a = k < 0.1f ? k / 0.1f : Mathf.Pow(1f - (k - 0.1f) / 0.9f, 1.5f); // eases in, fades out
                ring.R.color = new Color(r.tint.r, r.tint.g, r.tint.b, r.tint.a * a * ring.Fade);
            }
        }

        private Room RoomOnScreen()
        {
            if (generator == null)
                return null;
            Vector2 c = cam.transform.position;
            foreach (Room room in generator.AllRooms)
                if (room != null && room.WorldBounds.Contains(new Vector3(c.x, c.y, room.transform.position.z)))
                    return room;
            return null;
        }

        private void UpdateNeon(float t)
        {
            if (Current.neonFlicker <= 0f)
                return;
            for (int i = 0; i < neon.Count; i++)
            {
                var (light, intensity, sprite) = neon[i];
                if (light == null)
                    continue;
                // Mostly on; now and then a short stutter.
                float n = Mathf.PerlinNoise(i * 7.13f, t * 2.2f);
                bool cut = n < Current.neonFlicker * 0.35f;
                bool wasOn = light.intensity > intensity * 0.5f;
                light.intensity = cut ? intensity * 0.1f : intensity;
                if (sprite != null)
                {
                    Color c = sprite.color;
                    sprite.color = new Color(c.r, c.g, c.b, cut ? 0.45f : 1f);
                }
                if (cut && wasOn)
                    NeonCuts++;
            }
        }

        private void UpdateGlitch(float dt, float t)
        {
            FloorAtmosphereData.Glitch g = Current.glitch;
            if (g == null || g.perSecond <= 0f || glitchable.Count == 0)
                return;
            glitchDebt += g.perSecond * dt;
            while (glitchDebt >= 1f)
            {
                glitchDebt -= 1f;
                SpriteRenderer r = glitchable[random.Next(glitchable.Count)];
                if (r == null || glitched.Exists(x => x.R == r))
                    continue;
                glitched.Add(new Glitched { R = r, Home = r.transform.localPosition, Colour = r.color, Until = t + g.duration });
                r.transform.localPosition = r.transform.localPosition + new Vector3(Range(-g.offset, g.offset), Range(-g.offset * 0.3f, g.offset * 0.3f), 0f);
                Color c = random.Next(2) == 0 ? g.colorA : g.colorB;
                r.color = new Color(c.r, c.g, c.b, r.color.a);
                r.flipX = !r.flipX;
                Glitches++;
            }
            for (int i = glitched.Count - 1; i >= 0; i--)
            {
                Glitched x = glitched[i];
                if (t < x.Until && x.R != null)
                    continue;
                if (x.R != null)
                {
                    x.R.transform.localPosition = x.Home;
                    x.R.color = x.Colour;
                    x.R.flipX = !x.R.flipX;
                }
                glitched.RemoveAt(i);
            }
        }

        private void OnDestroy()
        {
            if (root != null)
                Destroy(root.gameObject);
        }
    }
}
