using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Makes one of Employee 4472's notes stand out from the players' messages on the ground (S5 playtest): its own tint
    /// and size, and a soft round glow under it that slowly breathes. The NoteSpawner adds it to the note it places and
    /// hands it the look (its own serialized fields), so it applies to the existing Note4472 prefab too. The glow is a
    /// radial gradient made once at runtime (no texture asset).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class NoteBeacon : MonoBehaviour
    {
        private const int GlowTextureSize = 64;
        private static Sprite softCircle;

        private SpriteRenderer glow;
        private Color glowColor;
        private float glowPulse, pulseSpeed;

        /// <summary>The soft glow under the note (null until Configure).</summary>
        public SpriteRenderer Glow => glow;
        public Color NoteTint { get; private set; }
        /// <summary>Width of the glow in world units.</summary>
        public float GlowDiameter { get; private set; }

        /// <summary>Tints and scales the note and puts the glow under it.</summary>
        public void Configure(Color noteTint, float noteScale, Color glowTint, float glowDiameter, float pulse, float speed)
        {
            var note = GetComponent<SpriteRenderer>();
            NoteTint = noteTint;
            note.color = noteTint;
            transform.localScale = Vector3.one * Mathf.Max(0.1f, noteScale);
            glowColor = glowTint;
            glowPulse = pulse;
            pulseSpeed = speed;
            GlowDiameter = glowDiameter;

            if (glow == null)
            {
                var go = new GameObject("SoftGlow");
                go.transform.SetParent(transform, false);
                glow = go.AddComponent<SpriteRenderer>();
            }
            glow.sprite = SoftCircle();
            glow.sortingLayerID = note.sortingLayerID;
            glow.sortingOrder = note.sortingOrder - 3; // under the note and its halo (GlowBob draws at -2)
            glow.transform.localScale = Vector3.one * (glowDiameter / transform.localScale.x);
            glow.color = glowTint;
        }

        private void Update()
        {
            if (glow == null)
                return;
            float breath = 1f - glowPulse * 0.5f * (1f + Mathf.Sin(Time.time * pulseSpeed));
            glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * breath);
        }

        /// <summary>A white disc that fades out to the edge, one world unit wide.</summary>
        private static Sprite SoftCircle()
        {
            if (softCircle != null)
                return softCircle;
            var tex = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "NoteSoftGlow",
            };
            float half = (GlowTextureSize - 1) * 0.5f;
            var pixels = new Color32[GlowTextureSize * GlowTextureSize];
            for (int y = 0; y < GlowTextureSize; y++)
                for (int x = 0; x < GlowTextureSize; x++)
                {
                    float d = Mathf.Clamp01(new Vector2((x - half) / half, (y - half) / half).magnitude);
                    float a = (1f - d) * (1f - d);
                    pixels[y * GlowTextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            softCircle = Sprite.Create(tex, new Rect(0f, 0f, GlowTextureSize, GlowTextureSize), new Vector2(0.5f, 0.5f), GlowTextureSize);
            softCircle.name = "NoteSoftGlow";
            return softCircle;
        }
    }
}
