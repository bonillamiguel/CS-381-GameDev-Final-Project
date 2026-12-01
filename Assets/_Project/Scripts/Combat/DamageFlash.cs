using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Flashes sprites a solid colour for a moment whenever the Health takes damage.
    /// Uses unscaled time so it still ends during hit-stop. If something else recolours a sprite
    /// during the flash (e.g. a boss phase tint), that new colour is kept.
    /// </summary>
    public class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Health health;
        [Tooltip("Sprites to flash. Empty = every SpriteRenderer on this object and its children.")]
        [SerializeField] private List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField, Min(0.01f)] private float flashTime = 0.08f;

        private readonly List<Color> savedColors = new List<Color>();
        private float flashEnd;
        private bool flashing;

        private void Awake()
        {
            if (health == null)
                health = GetComponentInParent<Health>();
            if (renderers.Count == 0)
                renderers.AddRange(GetComponentsInChildren<SpriteRenderer>(true));
        }

        private void OnEnable()
        {
            if (health != null)
                health.Damaged += HandleDamaged;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Damaged -= HandleDamaged;
            Restore();
        }

        private void HandleDamaged(DamageInfo info)
        {
            if (!flashing)
            {
                savedColors.Clear();
                foreach (SpriteRenderer r in renderers)
                    savedColors.Add(r != null ? r.color : Color.white);
            }
            foreach (SpriteRenderer r in renderers)
                if (r != null)
                    r.color = new Color(flashColor.r, flashColor.g, flashColor.b, r.color.a);
            flashing = true;
            flashEnd = Time.unscaledTime + flashTime;
        }

        private void Update()
        {
            if (flashing && Time.unscaledTime >= flashEnd)
                Restore();
        }

        private void Restore()
        {
            if (!flashing)
                return;
            flashing = false;
            for (int i = 0; i < renderers.Count && i < savedColors.Count; i++)
            {
                SpriteRenderer r = renderers[i];
                if (r == null)
                    continue;
                bool stillFlashColor = Mathf.Approximately(r.color.r, flashColor.r) &&
                                       Mathf.Approximately(r.color.g, flashColor.g) &&
                                       Mathf.Approximately(r.color.b, flashColor.b);
                if (stillFlashColor) // otherwise someone recoloured it meanwhile; keep theirs
                    r.color = savedColors[i];
            }
        }
    }
}
