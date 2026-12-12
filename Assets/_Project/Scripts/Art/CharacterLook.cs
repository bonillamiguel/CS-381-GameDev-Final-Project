using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// A character that moves like one (look pass 3: the player was a single static sprite). On the object with the
    /// Rigidbody2D; drives its body sprite (the root's own for the player, the "Body" child for enemies):
    ///   - a walk cycle while it moves (WalkFrames: left foot, right foot, a one-pixel bounce), steps tied to the distance
    ///     covered, and an idle breath (one pixel up and down) while it stands;
    ///   - optionally faces where it walks (enemies; the player's PlayerAim already turns him toward his aim);
    ///   - a small soft shadow under its feet (drawn under telegraphs, so they stay brightest);
    ///   - optionally a short spawn-in when it first appears (enemies): it drops in through a beam of its own colour with
    ///     a ring spreading on the floor.
    /// Only sprites change (the frames move the drawing by a pixel through their pivots): no transform with a collider
    /// moves, so play is untouched. Runs before SpriteOutline, so the outline copies the new frame the same frame.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CharacterLook : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        [Header("Walk")]
        [SerializeField] private bool walkCycle = true;
        [Tooltip("Steps per unit walked (one step = one foot lifted and put down).")]
        [SerializeField, Min(0.1f)] private float stepsPerUnit = 2.4f;
        [Tooltip("Slower than this (units per second) counts as standing.")]
        [SerializeField, Min(0f)] private float walkSpeed = 0.35f;
        [Tooltip("Seconds for one idle breath (up, then down).")]
        [SerializeField, Min(0.2f)] private float breathTime = 1.6f;

        [Header("Facing")]
        [Tooltip("Turn the body to face where it walks.")]
        [SerializeField] private bool faceMovement;

        [Header("Shadow")]
        [SerializeField] private Sprite shadowSprite;
        [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.35f);
        [Tooltip("Width as a share of the body's width; height as a share of the width.")]
        [SerializeField, Min(0.1f)] private float shadowWidth = 0.8f;
        [SerializeField, Min(0.05f)] private float shadowFlatness = 0.32f;
        [Tooltip("Under the telegraphs (3), over the floor and its decals.")]
        [SerializeField] private int shadowOrder = 2;

        [Header("Spawn-in")]
        [SerializeField] private bool spawnIn;
        [SerializeField, Min(0.05f)] private float spawnTime = 0.45f;
        [SerializeField, Min(0f)] private float dropHeight = 0.6f;
        [Tooltip("A ring spreading on the floor where it lands.")]
        [SerializeField] private Sprite ringSprite;
        [Tooltip("A solid cell, stretched into the beam it comes down through.")]
        [SerializeField] private Sprite beamSprite;

        private static readonly List<CharacterLook> live = new List<CharacterLook>();

        private Rigidbody2D motion;
        private Sprite source;
        private Sprite[] frames;
        private Vector3 bodyHome;
        private bool baseFlip, facingLeft;
        private Vector2 lastPosition;
        private float phase;
        private SpriteRenderer shadow, ring, beam;
        private float spawnStart = -1f;
        private bool started;
        private readonly HashSet<int> framesShown = new HashSet<int>();

        /// <summary>Spawn-ins played since the game started (smoke).</summary>
        public static int SpawnIns { get; private set; }
        public static IReadOnlyList<CharacterLook> Live => live;
        public SpriteRenderer Body => body;
        public SpriteRenderer Shadow => shadow;
        /// <summary>The walk frames in use (null: the plain sprite), and which of them have been shown.</summary>
        public int FrameCount => frames != null ? frames.Length : 0;
        public int FramesShown => framesShown.Count;
        public bool SpawningIn => spawnStart >= 0f;

        private void Awake()
        {
            motion = GetComponent<Rigidbody2D>();
            if (body == null)
                body = GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => live.Add(this);

        private void OnDisable()
        {
            live.Remove(this);
            if (started && body != null && body.transform != transform)
                body.transform.localPosition = bodyHome;
            EndSpawnIn();
        }

        // Start, not Awake: DamageFlash and HallucinationFlicker list this object's sprites in their Awake, and the shadow
        // isn't one of the body's (no white flash on the floor).
        private void Start()
        {
            if (body == null)
                return;
            bodyHome = body.transform.localPosition;
            baseFlip = body.flipX;
            started = true;
            lastPosition = Position;
            if (shadowSprite != null)
            {
                shadow = Child("Shadow", shadowSprite, shadowColor, shadowOrder);
                UpdateShadow();
            }
            if (spawnIn && body.transform != transform)
            {
                spawnStart = Time.time;
                SpawnIns++;
                if (ringSprite != null)
                    ring = Child("Spawn ring", ringSprite, Color.clear, shadowOrder);
                if (beamSprite != null)
                    beam = Child("Spawn beam", beamSprite, Color.clear, body.sortingOrder + 1);
                UpdateSpawnIn();
            }
        }

        private Vector2 Position => motion != null ? motion.position : (Vector2)transform.position;

        private SpriteRenderer Child(string name, Sprite sprite, Color colour, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = colour;
            r.sortingLayerID = body.sortingLayerID;
            r.sortingOrder = order;
            r.sharedMaterial = body.sharedMaterial;
            return r;
        }

        private void LateUpdate()
        {
            if (body == null || !started)
                return;
            Vector2 now = Position;
            float moved = (now - lastPosition).magnitude;
            lastPosition = now;
            float speed = Time.deltaTime > 0f ? moved / Time.deltaTime : 0f;
            bool walking = speed > walkSpeed && moved < 2f; // a teleport (a door, a room change) isn't a walk

            if (walkCycle)
                Animate(walking, moved);
            if (faceMovement && motion != null && Mathf.Abs(motion.linearVelocity.x) > 0.2f)
                facingLeft = motion.linearVelocity.x < 0f;
            if (faceMovement)
                body.flipX = baseFlip ^ facingLeft;
            if (shadow != null)
                UpdateShadow();
            if (spawnStart >= 0f)
                UpdateSpawnIn();
        }

        private void Animate(bool walking, float moved)
        {
            Sprite current = body.sprite;
            if (current != null && current != source && !WalkFrames.IsFrame(current))
            {
                source = current; // first time, or something gave it another sprite
                frames = WalkFrames.For(source);
            }
            if (frames == null || frames.Length < 5)
                return;
            int frame;
            if (walking)
            {
                phase += moved * stepsPerUnit * 2f; // two frames per step
                frame = (int)phase % 4;
            }
            else
            {
                phase = 0f;
                frame = Time.time % breathTime < breathTime * 0.5f ? WalkFrames.Stand : WalkFrames.Breath;
            }
            body.sprite = frames[frame];
            framesShown.Add(frame);
        }

        /// <summary>On the ground under the body's feet (where the body rests, not where a spawn-in drop has it).</summary>
        private void UpdateShadow()
        {
            Sprite s = source != null ? source : body.sprite;
            if (s == null)
                return;
            Transform b = body.transform;
            Vector3 scale = b.lossyScale;
            Vector3 home = b == transform ? transform.position : transform.TransformPoint(bodyHome);
            float feet = s.bounds.min.y * Mathf.Abs(scale.y);
            float width = s.bounds.size.x * Mathf.Abs(scale.x) * shadowWidth;
            shadow.transform.position = new Vector3(home.x, home.y + feet + width * shadowFlatness * 0.3f, home.z);
            Vector3 parent = transform.lossyScale;
            shadow.transform.localScale = new Vector3(width / Mathf.Max(0.0001f, Mathf.Abs(parent.x)),
                width * shadowFlatness / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
            shadow.enabled = body.enabled && body.gameObject.activeInHierarchy;
            shadow.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * body.color.a);
            shadow.sharedMaterial = body.sharedMaterial; // unlit with the player's sprites, lit with an enemy's
        }

        private void UpdateSpawnIn()
        {
            float k = Mathf.Clamp01((Time.time - spawnStart) / spawnTime);
            float ease = 1f - (1f - k) * (1f - k);
            body.transform.localPosition = bodyHome + Vector3.up * (dropHeight * (1f - ease));
            Color tint = body.color;
            Vector3 home = transform.TransformPoint(bodyHome);
            if (ring != null)
            {
                float s = Mathf.Lerp(0.3f, 1.8f, ease);
                ring.transform.position = home + Vector3.down * 0.4f;
                ring.transform.localScale = new Vector3(s, s * 0.45f, 1f);
                ring.color = new Color(tint.r, tint.g, tint.b, 0.8f * (1f - k));
            }
            if (beam != null)
            {
                float width = Mathf.Lerp(0.9f, 0.05f, k);
                beam.transform.position = home + Vector3.up * 0.8f;
                beam.transform.localScale = new Vector3(width, 2.6f, 1f);
                beam.color = new Color(Mathf.Lerp(tint.r, 1f, 0.5f), Mathf.Lerp(tint.g, 1f, 0.5f), Mathf.Lerp(tint.b, 1f, 0.5f), 0.55f * (1f - k));
            }
            if (k >= 1f)
                EndSpawnIn();
        }

        private void EndSpawnIn()
        {
            if (spawnStart < 0f)
                return;
            spawnStart = -1f;
            if (body != null && body.transform != transform)
                body.transform.localPosition = bodyHome;
            if (ring != null)
                Destroy(ring.gameObject);
            if (beam != null)
                Destroy(beam.gameObject);
        }
    }
}
