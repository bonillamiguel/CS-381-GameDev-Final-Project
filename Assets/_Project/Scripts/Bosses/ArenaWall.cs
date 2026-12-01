using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// A temporary solid wall a boss puts up in its arena (ASSIST's partitions). Blocks the player, enemies and
    /// bullets (a solid collider with no Health stops projectiles). Fades out over its last fadeTime seconds, then
    /// destroys itself. When it appears on top of the player, it pushes them out to the nearer side.
    ///   ArenaWall.Create(from, to, thickness, sprite, color, sortingOrder, lifetime, player);
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class ArenaWall : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float fadeTime = 0.6f;
        [Tooltip("Extra distance the player is pushed past the wall's edge when it appears on them.")]
        [SerializeField, Min(0f)] private float pushMargin = 0.6f;

        private SpriteRenderer sprite;
        private Color color;
        private float lifetime;
        private float age;

        public static ArenaWall Create(Vector2 from, Vector2 to, float thickness, Sprite sprite, Color color,
                                       int sortingOrder, float lifetime, Transform player)
        {
            var go = new GameObject("ArenaWall");
            Vector2 delta = to - from;
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(Mathf.Max(0.1f, delta.magnitude), thickness, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            go.AddComponent<BoxCollider2D>().size = Vector2.one; // the square sprite is 1x1, scaled by the transform

            var wall = go.AddComponent<ArenaWall>();
            wall.lifetime = Mathf.Max(0.1f, lifetime);
            wall.PushOut(player);
            return wall;
        }

        private void Start()
        {
            sprite = GetComponent<SpriteRenderer>();
            color = sprite.color;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float left = lifetime - age;
            if (sprite != null && left < fadeTime)
                sprite.color = new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(left / Mathf.Max(0.01f, fadeTime)));
            if (left <= 0f)
                Destroy(gameObject);
        }

        /// <summary>If the target stands inside the wall, move it out sideways to the nearer side.</summary>
        public void PushOut(Transform target)
        {
            if (target == null)
                return;
            Vector2 local = transform.InverseTransformPoint(target.position); // wall is 1x1 in local space
            float halfLength = 0.5f, halfThickness = 0.5f;
            float thicknessWorld = transform.lossyScale.y;
            float lengthWorld = transform.lossyScale.x;
            float marginLocalY = (pushMargin) / Mathf.Max(0.01f, thicknessWorld);
            float marginLocalX = (pushMargin) / Mathf.Max(0.01f, lengthWorld);
            if (Mathf.Abs(local.x) > halfLength + marginLocalX || Mathf.Abs(local.y) > halfThickness + marginLocalY)
                return;

            float side = local.y >= 0f ? 1f : -1f;
            Vector2 pushedLocal = new Vector2(local.x, side * (halfThickness + marginLocalY));
            Vector2 world = transform.TransformPoint(pushedLocal);
            if (target.TryGetComponent(out Rigidbody2D body))
            {
                body.position = world;
                body.linearVelocity = Vector2.zero;
            }
            target.position = world;
        }
    }
}
