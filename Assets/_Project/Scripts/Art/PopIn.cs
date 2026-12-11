using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// A reward appearing with a pop (look pass 3): it grows from nothing a little past its size and settles, while a ring
    /// spreads and a few sparkles fly out (world objects only). Plays when enabled (an upgrade card as the screen opens,
    /// the weapon pickup when it drops), or when told to (FragmentVisual: the first time you walk into its room).
    /// A UI card grows from its centre whatever its pivot. Unscaled time by default: rewards often appear while something
    /// pauses the game, and a pop frozen at scale 0 would hide them. Visual only: the ring and sparkles have no collider, and they
    /// sit beside the object (not under it), so the pop doesn't scale them.
    /// </summary>
    public class PopIn : MonoBehaviour
    {
        [SerializeField] private bool playOnEnable = true;
        [SerializeField, Min(0.05f)] private float time = 0.4f;
        [Tooltip("How far past its size it grows before it settles (ease-out-back strength: 1.7 = about 10%, 3 = about 20%).")]
        [SerializeField, Min(0f)] private float overshoot = 2.2f;
        [Tooltip("Seconds before it starts (cards: one after another).")]
        [SerializeField, Min(0f)] private float delay;
        [Tooltip("Runs while the game is paused (the upgrade screen, a dialogue, the fragment screen): on for every reward.")]
        [SerializeField] private bool unscaledTime = true;

        [Header("Ring and sparkles (world objects)")]
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Sprite sparkleSprite;
        [SerializeField] private Color color = new Color(1f, 0.9f, 0.5f, 0.9f);
        [SerializeField, Min(0.1f)] private float ringSize = 2f;
        [SerializeField, Min(0)] private int sparkles = 6;
        [SerializeField, Min(0f)] private float sparkleDistance = 1f;
        [SerializeField] private int sortingOrder = 20;

        private Vector3 baseScale;
        private Vector2 baseAnchored;
        private RectTransform rect;
        private float start = -1f;
        private SpriteRenderer ring;
        private readonly List<(SpriteRenderer r, Vector2 dir)> bits = new List<(SpriteRenderer, Vector2)>();

        /// <summary>Pops played since the game started (smoke).</summary>
        public static int Pops { get; private set; }
        public bool Playing => start >= 0f;
        /// <summary>At its full size (not popping, or done).</summary>
        public bool Settled => start < 0f && (transform.localScale - baseScale).sqrMagnitude < 1e-6f;

        private float Now => unscaledTime ? Time.unscaledTime : Time.time;

        private void Awake()
        {
            baseScale = transform.localScale;
            rect = transform as RectTransform;
            if (rect != null)
                baseAnchored = rect.anchoredPosition;
        }

        private void OnEnable()
        {
            if (playOnEnable)
                Play();
        }

        private void OnDisable() => Finish();

        /// <summary>Starts the pop (again, if it is playing).</summary>
        public void Play()
        {
            Finish();
            start = Now + delay;
            Pops++;
            Apply(0f);
            if (rect != null)
                return;
            Vector3 at = transform.position;
            Transform parent = transform.parent;
            SpriteRenderer own = GetComponentInChildren<SpriteRenderer>();
            if (ringSprite != null)
                ring = Make("Pop ring", ringSprite, at, parent, own);
            for (int i = 0; i < sparkles && sparkleSprite != null; i++)
            {
                float angle = (i + Random.Range(-0.25f, 0.25f)) * Mathf.PI * 2f / sparkles;
                bits.Add((Make("Pop sparkle", sparkleSprite, at, parent, own), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))));
            }
        }

        private SpriteRenderer Make(string name, Sprite sprite, Vector3 at, Transform parent, SpriteRenderer like)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = Color.clear;
            r.sortingOrder = sortingOrder;
            if (like != null)
            {
                r.sortingLayerID = like.sortingLayerID;
                r.sharedMaterial = like.sharedMaterial;
            }
            return r;
        }

        private void LateUpdate()
        {
            if (start < 0f)
                return;
            float k = (Now - start) / time;
            if (k < 0f)
            {
                Apply(0f);
                return;
            }
            Apply(Mathf.Clamp01(k));

            // The ring and the sparkles take a little longer than the pop.
            float f = Mathf.Clamp01(k / 1.6f);
            float ease = 1f - (1f - f) * (1f - f);
            if (ring != null)
            {
                float s = Mathf.Lerp(0.2f, ringSize, ease);
                ring.transform.localScale = new Vector3(s, s, 1f);
                ring.color = new Color(color.r, color.g, color.b, color.a * (1f - f));
            }
            Vector3 centre = transform.position;
            foreach (var (r, dir) in bits)
            {
                r.transform.position = centre + (Vector3)(dir * (sparkleDistance * ease));
                float s = 0.5f * (1f - f * 0.6f);
                r.transform.localScale = new Vector3(s, s, 1f);
                r.color = new Color(color.r, color.g, color.b, color.a * (1f - f * f));
            }
            if (f >= 1f)
                Finish();
        }

        /// <summary>The scale at time k (0..1): from nothing, past its size, back to it (ease-out-back).</summary>
        private void Apply(float k)
        {
            float c = overshoot;
            float x = k - 1f;
            float s = k >= 1f ? 1f : 1f + (c + 1f) * x * x * x + c * x * x;
            s = Mathf.Max(0f, s);
            transform.localScale = baseScale * s;
            if (rect != null) // grow from the card's centre, whatever its pivot
                rect.anchoredPosition = baseAnchored + (1f - s) * Vector2.Scale(rect.rect.size, new Vector2(0.5f, 0.5f) - rect.pivot);
        }

        private void Finish()
        {
            if (start >= 0f)
            {
                transform.localScale = baseScale;
                if (rect != null)
                    rect.anchoredPosition = baseAnchored;
            }
            start = -1f;
            if (ring != null)
                Destroy(ring.gameObject);
            ring = null;
            foreach (var (r, _) in bits)
                if (r != null)
                    Destroy(r.gameObject);
            bits.Clear();
        }
    }
}
