using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A short-lived flash in the world (explosions, slams, landings): a sprite that grows a little and fades
    /// out, then destroys itself. Not parented, so it outlives whatever spawned it.
    ///   BlastEffect.Spawn(circleSprite, color, position, radius, 0.25f, sortingOrder);
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BlastEffect : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.25f;
        [Tooltip("Scale at the end, as a multiple of the starting scale.")]
        [SerializeField, Min(0f)] private float endScale = 1.25f;

        private SpriteRenderer sprite;
        private Color color;
        private Vector3 startScale;
        private float age;

        public static BlastEffect Spawn(Sprite sprite, Color color, Vector2 position, float radius, float duration, int sortingOrder)
        {
            if (sprite == null)
                return null;
            var go = new GameObject("BlastEffect");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * radius * 2f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            var effect = go.AddComponent<BlastEffect>();
            effect.duration = Mathf.Max(0.01f, duration);
            return effect;
        }

        private void Start()
        {
            sprite = GetComponent<SpriteRenderer>();
            color = sprite.color;
            startScale = transform.localScale;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            transform.localScale = startScale * Mathf.Lerp(1f, endScale, t);
            sprite.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
            if (t >= 1f)
                Destroy(gameObject);
        }
    }
}
