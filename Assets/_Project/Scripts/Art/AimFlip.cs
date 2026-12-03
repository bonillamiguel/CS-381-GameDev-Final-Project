using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// For a held item drawn pointing right (+X) on a pivot that turns to aim (the player's gun, a ranged enemy's
    /// weapon): flips it vertically while it points left, so it never hangs upside down.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AimFlip : MonoBehaviour
    {
        private SpriteRenderer sprite;

        private void Awake() => sprite = GetComponent<SpriteRenderer>();

        private void LateUpdate()
        {
            if (sprite != null)
                sprite.flipY = transform.right.x < 0f;
        }
    }
}
