using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A bar above a unit that shows its Health. Two child sprites: a background, and a fill that is
    /// scaled from the left edge. Hidden while at full health unless alwaysShow.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Health health;
        [Tooltip("The fill sprite's transform. Its X scale is set to the health fraction.")]
        [SerializeField] private Transform fill;
        [Tooltip("Width of the bar in local units (the fill's full X scale).")]
        [SerializeField, Min(0.01f)] private float width = 3f;
        [SerializeField] private bool alwaysShow = true;
        [Tooltip("Optional: shown/hidden together with the bar.")]
        [SerializeField] private GameObject barRoot;

        private void Awake()
        {
            if (health == null)
                health = GetComponentInParent<Health>();
        }

        private void OnEnable()
        {
            if (health != null)
                health.Changed += HandleChanged;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Changed -= HandleChanged;
        }

        private void Start()
        {
            if (health != null)
                HandleChanged(health.Current, health.Max);
        }

        private void LateUpdate()
        {
            transform.rotation = Quaternion.identity; // stay level even if the parent turns
        }

        private void HandleChanged(float current, float max)
        {
            float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (fill != null)
            {
                Vector3 s = fill.localScale;
                fill.localScale = new Vector3(width * fraction, s.y, s.z);
                fill.localPosition = new Vector3(-width * (1f - fraction) * 0.5f, fill.localPosition.y, fill.localPosition.z);
            }
            if (barRoot != null)
                barRoot.SetActive(fraction > 0f && (alwaysShow || fraction < 1f));
        }
    }
}
