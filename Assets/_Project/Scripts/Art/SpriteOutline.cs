using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// A thin dark outline around a sprite (four offset copies drawn just behind it), so characters read on any floor,
    /// including the Core's white one. Copies follow the sprite, its flips, its visibility and its alpha every frame, so
    /// flips (PlayerAim), squashes (rushers), hit flashes and fades all keep the outline in step. The copies are created
    /// at runtime; the prefab only carries this component.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteOutline : MonoBehaviour
    {
        [SerializeField] private Color color = new Color(0.03f, 0.03f, 0.05f, 0.85f);
        [Tooltip("Outline width in sprite pixels.")]
        [SerializeField, Min(0.1f)] private float pixels = 1f;
        [Tooltip("Width in world pixels (1/16 unit) whatever the object's scale. On for small scaled-down sprites like " +
                 "projectiles, so the outline stays a full pixel.")]
        [SerializeField] private bool worldPixels;

        private static readonly Vector2[] Directions = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
        private SpriteRenderer source;
        private SpriteRenderer[] copies;

        private void Awake()
        {
            source = GetComponent<SpriteRenderer>();
            copies = new SpriteRenderer[Directions.Length];
            for (int i = 0; i < Directions.Length; i++)
            {
                var go = new GameObject("Outline");
                go.transform.SetParent(transform, false);
                copies[i] = go.AddComponent<SpriteRenderer>();
            }
            Sync();
        }

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (source == null || copies == null)
                return;
            Sprite sprite = source.sprite;
            float step = sprite != null ? pixels / sprite.pixelsPerUnit : 0f;
            Vector3 scale = transform.lossyScale;
            float sx = worldPixels && Mathf.Abs(scale.x) > 0.0001f ? 1f / Mathf.Abs(scale.x) : 1f;
            float sy = worldPixels && Mathf.Abs(scale.y) > 0.0001f ? 1f / Mathf.Abs(scale.y) : 1f;
            for (int i = 0; i < copies.Length; i++)
            {
                SpriteRenderer c = copies[i];
                if (c == null)
                    continue;
                c.enabled = source.enabled && sprite != null;
                c.sprite = sprite;
                c.flipX = source.flipX;
                c.flipY = source.flipY;
                c.drawMode = source.drawMode;
                c.size = source.size;
                c.color = new Color(color.r, color.g, color.b, color.a * source.color.a);
                c.sortingLayerID = source.sortingLayerID;
                c.sortingOrder = source.sortingOrder - 1;
                Vector2 d = Directions[i] * step;
                c.transform.localPosition = new Vector3(d.x * sx, d.y * sy, 0f);
            }
        }
    }
}
