using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A red warning shape shown before an attack lands: a line (aim line, charge path) or an area (circle).
    /// Lives in world space (not parented), so whoever creates it must Destroy it; EnemyBase does that.
    ///
    ///   var t = Telegraph.Create("Aim", squareSprite, red, sortingOrder);
    ///   t.ShowLine(from, to, 0.15f);   ...   t.Hide();
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Telegraph : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float pulseSpeed = 14f;
        [SerializeField, Range(0f, 1f)] private float minAlphaFraction = 0.45f;

        private SpriteRenderer sprite;
        private Color baseColor;

        /// <summary>
        /// Material new telegraphs use (null = the sprite default). The level's lighting sets it to the unlit material so
        /// the red warnings never get darker with the lights (readability).
        /// </summary>
        public static Material DefaultMaterial { get; set; }

        /// <summary>0..1, set by the owner: the shape gets more opaque as the attack gets closer.</summary>
        public float Progress { get; set; }

        public static Telegraph Create(string name, Sprite sprite, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            if (DefaultMaterial != null)
                renderer.sharedMaterial = DefaultMaterial;
            var telegraph = go.AddComponent<Telegraph>();
            telegraph.baseColor = color;
            renderer.color = color;
            go.SetActive(false);
            return telegraph;
        }

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (baseColor == default)
                baseColor = sprite.color;
        }

        /// <summary>A bar from one point to another (needs a 1x1-unit square sprite).</summary>
        public void ShowLine(Vector2 from, Vector2 to, float width)
        {
            Vector2 delta = to - from;
            transform.position = (from + to) * 0.5f;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            transform.localScale = new Vector3(Mathf.Max(0.01f, delta.magnitude), width, 1f);
            Show();
        }

        /// <summary>A circle of the given radius (needs a 1-unit-wide circle or ring sprite).</summary>
        public void ShowArea(Vector2 center, float radius)
        {
            transform.position = center;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * radius * 2f;
            Show();
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void Show()
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        private void Update()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            float alpha = Mathf.Lerp(minAlphaFraction, 1f, Mathf.Max(pulse, Progress)) * baseColor.a;
            sprite.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        }
    }
}
