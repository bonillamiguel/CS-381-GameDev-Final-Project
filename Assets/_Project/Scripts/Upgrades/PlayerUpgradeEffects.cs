using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Meta;
using Game.Player;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// On the player. Runs the upgrades whose Effect is more than stat changes. Which upgrades are active comes
    /// from RunStats.Current.Upgrades (taking the same Tech upgrade twice stacks: values add up), and the numbers
    /// come from each upgrade's Effect Value / Effect Duration, so tuning is data.
    ///
    /// On-hit effects listen to GameEvents.EnemyDamaged for hits whose Source is this player (bleed ticks and
    /// chain hits use another Source, so they never trigger more effects):
    ///   ChainHit   (Mono-Wi-Fi):            the hit jumps to Effect Value more enemies within chainRange, for
    ///                                       chainDamageFraction of the damage.
    ///   BuildBleed (Creeks of Ketchup):     adds a bleed stack (BleedStatus): bleedDamagePerStack per second per
    ///                                       stack for Effect Duration s, up to Effect Value stacks.
    ///   HealOnCrit (Assassin's Crimson Spork): a critical hit heals Effect Value HP.
    /// Dash effects listen to the player's PlayerDash.Dashed:
    ///   DashSlowTime (Sandwichvistan):      time runs at Effect Value (0.5) for Effect Duration s of real time,
    ///                                       while the player's own speed is raised to match (GamePause.NormalTimeScale).
    ///   DashHidden (Bloodhound's Shuffle):  enemies lose track of the player for Effect Duration s
    ///                                       (PlayerLocator.HideFor); the player fades out meanwhile.
    /// </summary>
    [RequireComponent(typeof(PlayerStatsHolder))]
    public class PlayerUpgradeEffects : MonoBehaviour
    {
        [Header("Chain hit (Mono-Wi-Fi)")]
        [SerializeField, Min(0f)] private float chainRange = 4f;
        [SerializeField, Range(0f, 1f)] private float chainDamageFraction = 0.5f;
        [SerializeField] private Color chainFlashColor = new Color(0.4f, 0.9f, 1f, 0.8f);

        [Header("Bleed (Creeks of Ketchup)")]
        [SerializeField, Min(0f)] private float bleedDamagePerStack = 4f;

        [Header("Hidden (Bloodhound's Shuffle)")]
        [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.35f;

        [Header("Effects")]
        [Tooltip("Circle sprite for the chain flash.")]
        [SerializeField] private Sprite flashSprite;
        [SerializeField] private int flashSortingOrder = 20;

        private PlayerStatsHolder statsHolder;
        private PlayerDash dash;
        private Health health;
        private SpriteRenderer[] sprites;
        private readonly object slowMotionSource = new object();
        private Coroutine slowMotion;
        private Coroutine hidden;

        private void Awake()
        {
            statsHolder = GetComponent<PlayerStatsHolder>();
            dash = GetComponent<PlayerDash>();
            health = GetComponent<Health>();
            sprites = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void OnEnable()
        {
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            if (dash != null)
                dash.Dashed += HandleDashed;
        }

        private void OnDisable()
        {
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            if (dash != null)
                dash.Dashed -= HandleDashed;
            EndSlowMotion();
            SetAlpha(1f);
        }

        // ---------- Which effects are active ----------

        /// <summary>Sum of Effect Value over every picked upgrade with this effect (0 = not active).</summary>
        public static float Total(UpgradeEffect effect, out float longestDuration)
        {
            float total = 0f;
            longestDuration = 0f;
            foreach (UpgradeData u in RunStats.Current.Upgrades)
            {
                if (u == null || u.Effect != effect)
                    continue;
                total += u.EffectValue;
                longestDuration = Mathf.Max(longestDuration, u.EffectDuration);
            }
            return total;
        }

        public static bool Has(UpgradeEffect effect) => Total(effect, out _) > 0f;

        // ---------- On hit ----------

        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info)
        {
            if (enemy == null || info.Source != gameObject || info.Amount <= 0f)
                return;

            float heal = Total(UpgradeEffect.HealOnCrit, out _);
            if (heal > 0f && info.IsCritical && health != null)
                health.Heal(heal);

            float maxStacks = Total(UpgradeEffect.BuildBleed, out float bleedSeconds);
            if (maxStacks > 0f && enemy.TryGetComponent(out Health enemyHealth) && !enemyHealth.IsDead)
            {
                BleedStatus bleed = enemy.GetComponent<BleedStatus>();
                if (bleed == null)
                    bleed = enemy.AddComponent<BleedStatus>();
                bleed.AddStack(bleedDamagePerStack, Mathf.RoundToInt(maxStacks), bleedSeconds > 0f ? bleedSeconds : 3f);
            }

            int chains = Mathf.RoundToInt(Total(UpgradeEffect.ChainHit, out _));
            if (chains > 0)
                Chain(enemy, info, chains);
        }

        private void Chain(GameObject from, DamageInfo info, int count)
        {
            Vector2 origin = from.transform.position;
            var candidates = new List<(Health health, float distance)>();
            foreach (Collider2D col in Physics2D.OverlapCircleAll(origin, chainRange))
            {
                var target = col.GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.Team == Team.Player || target.gameObject == from)
                    continue;
                if (candidates.Exists(c => c.health == target))
                    continue;
                candidates.Add((target, Vector2.Distance(origin, target.transform.position)));
            }
            candidates.Sort((a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < candidates.Count && i < count; i++)
            {
                Health target = candidates[i].health;
                Vector2 dir = ((Vector2)target.transform.position - origin).normalized;
                // Source = the enemy it jumped from, so the chain hit doesn't start more effects.
                target.TakeDamage(new DamageInfo(info.Amount * chainDamageFraction, Team.Player, from, dir, 0f, info.IsCritical));
                BlastEffect.Spawn(flashSprite, chainFlashColor, target.transform.position, 0.6f, 0.15f, flashSortingOrder);
            }
        }

        // ---------- On dash ----------

        private void HandleDashed(Vector2 direction)
        {
            float scale = Total(UpgradeEffect.DashSlowTime, out float slowSeconds);
            if (scale > 0f && slowSeconds > 0f)
            {
                // Several copies don't slow time further; take the strongest single one (lowest scale).
                float strongest = 1f;
                foreach (UpgradeData u in RunStats.Current.Upgrades)
                    if (u != null && u.Effect == UpgradeEffect.DashSlowTime)
                        strongest = Mathf.Min(strongest, u.EffectValue);
                if (slowMotion != null)
                    StopCoroutine(slowMotion);
                slowMotion = StartCoroutine(SlowMotion(strongest, slowSeconds));
            }

            Total(UpgradeEffect.DashHidden, out float hideSeconds);
            if (Has(UpgradeEffect.DashHidden) && hideSeconds > 0f)
            {
                PlayerLocator.HideFor(hideSeconds);
                if (hidden != null)
                    StopCoroutine(hidden);
                hidden = StartCoroutine(Hidden(hideSeconds));
            }
        }

        private IEnumerator SlowMotion(float scale, float seconds)
        {
            EndSlowMotion();
            GamePause.SetNormalTimeScale(scale);
            // The world slows down, the player doesn't: raise their speed by the same factor.
            float boost = 1f / Mathf.Max(0.05f, GamePause.NormalTimeScale) - 1f;
            statsHolder.Stats.AddModifier(new StatModifier(StatType.MoveSpeed, ModifierType.PercentMult, boost, slowMotionSource));
            yield return new WaitForSecondsRealtime(seconds);
            EndSlowMotion();
            slowMotion = null;
        }

        private void EndSlowMotion()
        {
            if (statsHolder != null)
                statsHolder.Stats.RemoveModifiersFromSource(slowMotionSource);
            if (GamePause.NormalTimeScale < 1f)
                GamePause.SetNormalTimeScale(1f);
        }

        private IEnumerator Hidden(float seconds)
        {
            SetAlpha(hiddenAlpha);
            yield return new WaitForSeconds(seconds);
            SetAlpha(1f);
            hidden = null;
        }

        private void SetAlpha(float alpha)
        {
            if (sprites == null)
                return;
            foreach (SpriteRenderer s in sprites)
                if (s != null && s.gameObject.activeInHierarchy)
                    s.color = new Color(s.color.r, s.color.g, s.color.b, alpha);
        }
    }
}
