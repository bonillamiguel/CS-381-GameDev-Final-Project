using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Small idle motion on a decoration sprite (look pass 3): a word floating on the Data Lake bobs, a ring spreads out
    /// over the water and fades. Visual only: it moves, scales and fades its own sprite, never
    /// anything with a collider. Phase and timing are random per object, so rows of them don't move in step.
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
        }

        [SerializeField] private Kind kind = Kind.Bob;
        [Tooltip("Strength: 1 = the kind's normal amount.")]
        [SerializeField, Min(0f)] private float amount = 1f;
        [Tooltip("1 = the kind's normal speed.")]
        [SerializeField, Min(0.01f)] private float speed = 1f;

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

        private static readonly List<IdleMotion> live = new List<IdleMotion>();

        private SpriteRenderer sprite;
        private Vector3 basePosition, baseScale;
        private Color baseColor;
        private float phase, cycleStart, cycleLength;
        private bool captured;

        public Kind Motion => kind;
        /// <summary>Every IdleMotion that is on right now (smoke).</summary>
        public static IReadOnlyList<IdleMotion> Live => live;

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

        private void Awake() => Capture();

        private void Capture()
        {
            sprite = GetComponent<SpriteRenderer>();
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            baseColor = sprite != null ? sprite.color : Color.white;
            phase = Random.value * 100f;
            cycleStart = Time.time - Random.value * rippleTime; // rings already on the water at the start
            cycleLength = rippleTime + Random.Range(rippleGap.x, rippleGap.y);
            captured = true;
        }

        private void OnEnable() => live.Add(this);

        private void OnDisable()
        {
            live.Remove(this);
            if (!captured)
                return;
            transform.localPosition = basePosition;
            transform.localScale = baseScale;
            if (sprite != null)
                sprite.color = baseColor;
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
            }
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
    }
}
