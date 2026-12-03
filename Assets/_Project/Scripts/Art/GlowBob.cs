using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Makes a pickup or fragment read as "grab me": a halo (a bigger, translucent copy of the sprite drawn behind it)
    /// that pulses, and an optional bob up and down. Put it on the object with the SpriteRenderer. Turn Bob off when
    /// something else already moves the sprite (WeaponPickup bobs its own visual).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class GlowBob : MonoBehaviour
    {
        [Header("Bob")]
        [SerializeField] private bool bob = true;
        [SerializeField, Min(0f)] private float bobHeight = 0.12f;
        [SerializeField, Min(0f)] private float bobSpeed = 2.4f;

        [Header("Glow")]
        [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.45f, 0.5f);
        [Tooltip("Halo size relative to the sprite.")]
        [SerializeField, Min(1f)] private float glowScale = 1.6f;
        [Tooltip("How much the halo fades in and out (0 = steady).")]
        [SerializeField, Range(0f, 1f)] private float glowPulse = 0.6f;
        [SerializeField, Min(0f)] private float pulseSpeed = 3f;

        private SpriteRenderer source;
        private SpriteRenderer halo;
        private Vector3 basePosition;

        private void Awake()
        {
            source = GetComponent<SpriteRenderer>();
            basePosition = transform.localPosition;
            var go = new GameObject("Glow");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * glowScale;
            halo = go.AddComponent<SpriteRenderer>();
            halo.sortingLayerID = source.sortingLayerID;
            halo.sortingOrder = source.sortingOrder - 2; // behind the sprite and its outline
        }

        private void Update()
        {
            float t = Time.time;
            if (bob)
                transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
            if (halo == null)
                return;
            halo.sprite = source.sprite;
            halo.flipX = source.flipX;
            halo.flipY = source.flipY;
            halo.enabled = source.enabled;
            float pulse = 1f - glowPulse * 0.5f * (1f + Mathf.Sin(t * pulseSpeed));
            halo.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * pulse);
        }
    }
}
