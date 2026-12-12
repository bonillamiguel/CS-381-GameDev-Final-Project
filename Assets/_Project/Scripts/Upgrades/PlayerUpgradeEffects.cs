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
    ///                                       chainDamageFraction of the damage (not through walls: LineOfSight).
    ///   BuildBleed (Creeks of Ketchup):     adds a bleed stack (BleedStatus): bleedDamagePerStack per second per
    ///                                       stack for Effect Duration s, up to Effect Value stacks.
    ///   HealOnCrit (Assassin's Crimson Spork): a critical hit heals Effect Value HP.
    /// Dash effects listen to the player's PlayerDash.Dashed:
    ///   DashSlowTime (Sandwichvistan):      time runs at Effect Value (0.5) for Effect Duration s of real time
    ///                                       (GamePause.SetNormalTimeScale). The player isn't slowed: player scripts
    ///                                       and the player's bullets run on PlayerClock.
    ///   DashHidden (Bloodhound's Shuffle):  enemies lose track of the player for Effect Duration s, plus Effect
    ///                                       Value s for each extra copy (PlayerLocator.HideFor); the player fades out.
    ///   S19 item 4, diminishing returns: each of the two keeps its own record of how many real seconds it was active in
    ///   the last dashEffectWindow s. Up to dashEffectFreeSeconds of that, a dash gets the full length; past it the
    ///   length shrinks in a straight line to nothing at dashEffectMaxSeconds (below dashEffectMinimum s: nothing). So
    ///   dashing every few seconds keeps the full effect, but chaining dashes (3 charges, a fast cooldown) can't keep the
    ///   world slowed or the player hidden for most of a fight (~40% at most).
    /// HUD: both dash effects go out on GameEvents.PlayerAbilityChanged (labels below) once owned: "active 1.2s"
    /// while running, otherwise "ready" when a dash charge is ready, or the seconds until the next dash charge.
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
        public float BleedDamagePerStack => bleedDamagePerStack;


        [Header("Hidden (Bloodhound's Shuffle)")]
        [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.35f;

        [Header("S19: diminishing returns (Sandwichvistan, Bloodhound's Shuffle)")]
        [Tooltip("Real seconds of history: how long each effect was active in this window decides the next one's length.")]
        [SerializeField, Min(1f)] private float dashEffectWindow = 12f;
        [Tooltip("Active seconds in the window before dashes get shorter effects.")]
        [SerializeField, Min(0f)] private float dashEffectFreeSeconds = 3f;
        [Tooltip("Active seconds in the window at which a dash gets no effect at all (shrinks in a line from the free seconds).")]
        [SerializeField, Min(0f)] private float dashEffectMaxSeconds = 5f;
        [Tooltip("A shortened effect below this many seconds isn't started.")]
        [SerializeField, Min(0f)] private float dashEffectMinimum = 0.15f;

        [Header("HUD labels")]
        [SerializeField] private string slowTimeLabel = "sandwichvistan";
        [SerializeField] private string hiddenLabel = "bloodhoundsShuffle";
        [SerializeField] private string dashKeyHint = "Space";

        [Header("Effects")]
        [Tooltip("Circle sprite for the chain flash.")]
        [SerializeField] private Sprite flashSprite;
        [SerializeField] private int flashSortingOrder = 20;

        private PlayerDash dash;
        private Health health;
        private SpriteRenderer[] sprites;
        private Coroutine slowMotion;
        private Coroutine hidden;
        private float slowMotionEnd, slowMotionLength;   // real time (Time.unscaledTime)
        private float hiddenEnd, hiddenLength;           // real time (Time.unscaledTime), like PlayerLocator.HideFor (S19)
        private readonly AbilityStatusSender slowTimeStatus = new AbilityStatusSender();
        private readonly AbilityStatusSender hiddenStatus = new AbilityStatusSender();
        private readonly DashEffectHistory slowHistory = new DashEffectHistory();
        private readonly DashEffectHistory hiddenHistory = new DashEffectHistory();

        /// <summary>S19 item 4, smoke test: the last dash's slow motion / hide, asked for and given (real seconds).</summary>
        public float LastSlowWanted { get; private set; }
        public float LastSlowGranted { get; private set; }
        public float LastHideWanted { get; private set; }
        public float LastHideGranted { get; private set; }

        /// <summary>S19 item 4, smoke test: forgets the recent slow motion and hides, so the next dash gets full effects.</summary>
        public void ForgetRecentDashEffects()
        {
            slowHistory.Clear();
            hiddenHistory.Clear();
        }

        /// <summary>
        /// S19 item 4: when one dash effect was active (real time), merged into spans. Grant says how long the next one
        /// may run, from the active seconds in the last window.
        /// </summary>
        private sealed class DashEffectHistory
        {
            private readonly List<Vector2> spans = new List<Vector2>(); // x = start, y = end (Time.unscaledTime)

            public void Clear() => spans.Clear();

            public float Grant(float wanted, float now, float window, float free, float max, float minimum)
            {
                float from = now - window;
                spans.RemoveAll(s => s.y <= from);
                float recent = 0f;
                foreach (Vector2 s in spans)
                    recent += Mathf.Max(0f, s.y - Mathf.Max(s.x, from)); // includes what's still to run of the current one
                float share = recent <= free ? 1f : Mathf.Clamp01((max - recent) / Mathf.Max(0.01f, max - free));
                float granted = wanted * share;
                if (granted < minimum)
                    return 0f;
                float end = now + granted;
                int last = spans.Count - 1;
                if (last >= 0 && spans[last].y >= now)
                    spans[last] = new Vector2(spans[last].x, Mathf.Max(spans[last].y, end));
                else
                    spans.Add(new Vector2(now, end));
                return granted;
            }

            /// <summary>Real time the effect runs until (0 = not running).</summary>
            public float EndsAt(float now) => spans.Count > 0 && spans[spans.Count - 1].y > now ? spans[spans.Count - 1].y : 0f;
        }

        private void Awake()
        {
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

        /// <summary>Bloodhound's Shuffle: the first copy's Effect Duration, + Effect Value per extra copy (0 = not owned).</summary>
        public static float HiddenSeconds()
        {
            float seconds = 0f;
            int copies = 0;
            foreach (UpgradeData u in RunStats.Current.Upgrades)
            {
                if (u == null || u.Effect != UpgradeEffect.DashHidden)
                    continue;
                seconds += copies == 0 ? u.EffectDuration : u.EffectValue;
                copies++;
            }
            return seconds;
        }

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
                if (!LineOfSight.CanReach(origin, col, from.transform))
                    continue; // behind a wall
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
                // S19 item 4: shorter the more of the recent window it was already running; never cuts a running one short.
                float now = Time.unscaledTime;
                LastSlowWanted = slowSeconds;
                LastSlowGranted = slowHistory.Grant(slowSeconds, now, dashEffectWindow, dashEffectFreeSeconds,
                                                    dashEffectMaxSeconds, dashEffectMinimum);
                if (LastSlowGranted > 0f)
                {
                    if (slowMotion != null)
                        StopCoroutine(slowMotion);
                    slowMotion = StartCoroutine(SlowMotion(strongest, slowHistory.EndsAt(now) - now));
                }
            }

            float hideSeconds = HiddenSeconds();
            if (hideSeconds > 0f)
            {
                float now = Time.unscaledTime;
                LastHideWanted = hideSeconds;
                LastHideGranted = hiddenHistory.Grant(hideSeconds, now, dashEffectWindow, dashEffectFreeSeconds,
                                                      dashEffectMaxSeconds, dashEffectMinimum);
                if (LastHideGranted > 0f)
                {
                    float seconds = hiddenHistory.EndsAt(now) - now;
                    PlayerLocator.HideFor(seconds);
                    if (hidden != null)
                        StopCoroutine(hidden);
                    hidden = StartCoroutine(Hidden(seconds));
                }
            }
        }

        private IEnumerator SlowMotion(float scale, float seconds)
        {
            EndSlowMotion();
            // The world slows down; the player doesn't (PlayerClock).
            GamePause.SetNormalTimeScale(scale);
            slowMotionLength = seconds;
            slowMotionEnd = Time.unscaledTime + seconds;
            yield return new WaitForSecondsRealtime(seconds);
            EndSlowMotion();
            slowMotion = null;
        }

        private void EndSlowMotion()
        {
            slowMotionEnd = 0f;
            if (GamePause.NormalTimeScale < 1f)
                GamePause.SetNormalTimeScale(1f);
        }

        private IEnumerator Hidden(float seconds)
        {
            hiddenLength = seconds;
            hiddenEnd = Time.unscaledTime + seconds;
            SetAlpha(hiddenAlpha);
            yield return new WaitForSecondsRealtime(seconds);
            SetAlpha(1f);
            hidden = null;
        }

        // ---------- HUD ----------

        private void Update()
        {
            SendDashEffect(slowTimeStatus, slowTimeLabel, UpgradeEffect.DashSlowTime,
                           slowMotion != null ? Mathf.Max(0f, slowMotionEnd - Time.unscaledTime) : 0f, slowMotionLength);
            SendDashEffect(hiddenStatus, hiddenLabel, UpgradeEffect.DashHidden,
                           hidden != null ? Mathf.Max(0f, hiddenEnd - Time.unscaledTime) : 0f, hiddenLength);
        }

        private void SendDashEffect(AbilityStatusSender sender, string label, UpgradeEffect effect, float activeLeft, float activeLength)
        {
            bool owned = Has(effect);
            bool active = owned && activeLeft > 0f;
            float wait = dash != null ? dash.SecondsUntilCharge : 0f;
            sender.Send(new PlayerAbilityStatus
            {
                Id = label,
                KeyHint = dashKeyHint,
                Visible = owned,
                Active = active,
                SecondsLeft = active ? activeLeft : wait,
                TotalSeconds = active ? activeLength : (dash != null ? dash.Cooldown : 0f),
            });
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
