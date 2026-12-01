using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Tints a sprite per level when it's enabled (pooled projectiles are re-enabled for every shot): e.g. the player's
    /// bullets are pale lime on the dark levels and darker green on the Core's white floor. Level Tints[0] is Level 1;
    /// outside a level, or with no tint for it, the sprite keeps its prefab colour. Filled in by Apply Art Library.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlaceTint : MonoBehaviour
    {
        [SerializeField] private Color[] levelTints = new Color[0];

        private SpriteRenderer sprite;
        private Color prefabColor;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            prefabColor = sprite.color;
        }

        private void OnEnable()
        {
            int i = CurrentPlace.Level - 1;
            sprite.color = i >= 0 && i < levelTints.Length ? levelTints[i] : prefabColor;
        }
    }
}
