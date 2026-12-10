using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The Core's Hallucination: a flickering copy of an earlier area's enemy. It keeps that enemy's behaviour and
    /// cycles between solid (Visible Time) and faded (Faded Time, alpha Faded Alpha). While faded, hits only do Faded
    /// Damage Multiplier of their damage (it's barely there), so the moment to shoot it is when it's solid. While
    /// solid it still glitches now and then (quick blinks), so it never reads as a normal enemy. Uses
    /// Health.IncomingDamageFilter, chained after any filter already on it.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class HallucinationFlicker : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float visibleTime = 1.4f;
        [SerializeField, Min(0.05f)] private float fadedTime = 0.7f;
        [Tooltip("Random +/- fraction on each phase, so a group doesn't flicker in step.")]
        [SerializeField, Range(0f, 0.9f)] private float jitter = 0.3f;
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.18f;
        [SerializeField, Range(0f, 1f)] private float fadedDamageMultiplier = 0.25f;
        [Tooltip("Quick blinks while solid: average per second, and how long each lasts.")]
        [SerializeField, Min(0f)] private float glitchesPerSecond = 1.2f;
        [SerializeField, Min(0.01f)] private float glitchTime = 0.06f;

        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private Health health;
        private Func<DamageInfo, DamageInfo> previousFilter;
        private float phaseEnds;
        private float glitchEnds;

        /// <summary>Faded right now (hits do Faded Damage Multiplier).</summary>
        public bool Faded { get; private set; }
        /// <summary>How many times it has faded out (smoke test).</summary>
        public int Fades { get; private set; }
        public float FadedDamageMultiplier => fadedDamageMultiplier;

        private void Awake()
        {
            health = GetComponent<Health>();
            GetComponentsInChildren(true, renderers);
        }

        private void OnEnable()
        {
            previousFilter = health.IncomingDamageFilter;
            health.IncomingDamageFilter = Filter;
            Faded = false;
            phaseEnds = Time.time + Vary(visibleTime);
        }

        private void OnDisable()
        {
            if (health.IncomingDamageFilter == (Func<DamageInfo, DamageInfo>)Filter)
                health.IncomingDamageFilter = previousFilter;
            SetAlpha(1f);
        }

        private float Vary(float seconds) => seconds * UnityEngine.Random.Range(1f - jitter, 1f + jitter);

        private DamageInfo Filter(DamageInfo info)
        {
            if (previousFilter != null)
                info = previousFilter(info);
            if (Faded)
                info.Amount *= fadedDamageMultiplier;
            return info;
        }

        private void Update()
        {
            if (health.IsDead)
            {
                SetAlpha(1f);
                return;
            }
            if (Time.time >= phaseEnds)
            {
                Faded = !Faded;
                if (Faded)
                    Fades++;
                phaseEnds = Time.time + Vary(Faded ? fadedTime : visibleTime);
            }
            if (!Faded && glitchEnds < Time.time && UnityEngine.Random.value < glitchesPerSecond * Time.deltaTime)
                glitchEnds = Time.time + glitchTime;
        }

        private void LateUpdate()
        {
            // After DamageFlash and the other colour effects: only the alpha is ours.
            bool glitching = !Faded && Time.time < glitchEnds;
            SetAlpha(Faded || glitching ? fadedAlpha : 1f);
        }

        private void SetAlpha(float alpha)
        {
            foreach (SpriteRenderer r in renderers)
            {
                if (r == null)
                    continue;
                Color c = r.color;
                if (!Mathf.Approximately(c.a, alpha))
                {
                    c.a = alpha;
                    r.color = c;
                }
            }
        }
    }
}
