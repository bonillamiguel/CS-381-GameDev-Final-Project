using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Hangs back and spawns small enemies (Level 1: "Netstroller", spawning pop-up ads).
    /// Movement: backs off when closer than EnemyData.PreferredDistance minus a band, walks in when farther
    /// than AttackRange, otherwise drifts sideways.
    /// Attack (summon): when fewer than maxMinions of its minions are alive and the player is in AttackRange,
    /// red circles grow on the free spots around it for the telegraph time (the body pulses), then a minion
    /// appears on each, alternating melee (minionPrefab) and ranged (rangedMinionPrefab). Minions belong to its room (they're children of it). They keep fighting after the summoner
    /// dies, until the player kills them; the WaveSpawner counts every living enemy in the room, so the room stays
    /// locked until they're gone. Tick minionsDieWithSummoner to remove them when the summoner dies instead.
    /// </summary>
    public class SummonerEnemy : EnemyBase
    {
        [Header("Summoning")]
        [Tooltip("Melee minion. Minions alternate melee, ranged, melee, ... within each summon.")]
        [SerializeField] private GameObject minionPrefab;
        [Tooltip("Ranged minion, every second one summoned. Empty = all melee.")]
        [SerializeField] private GameObject rangedMinionPrefab;
        [SerializeField, Min(1)] private int minionsPerSummon = 2;
        [SerializeField, Min(1)] private int maxMinions = 4;
        [Tooltip("How far from the summoner the minions appear.")]
        [SerializeField] private Vector2 summonDistance = new Vector2(1.4f, 2.4f);
        [SerializeField, Min(0.1f)] private float summonCircleRadius = 0.6f;
        [Tooltip("Off: minions keep fighting after the summoner dies, until the player kills them.")]
        [SerializeField] private bool minionsDieWithSummoner; // replaces killMinionsOnDeath (was on)

        [Header("Movement")]
        [SerializeField, Min(0f)] private float distanceBand = 1.5f;
        [SerializeField, Range(0f, 1f)] private float driftSpeedFraction = 0.4f;
        [SerializeField, Min(0.1f)] private float driftSwitchTime = 1.8f;

        [Header("Look")]
        [Tooltip("Sprite that pulses while summoning. Empty = the first child sprite.")]
        [SerializeField] private Transform pulseVisual;
        [SerializeField, Min(0f)] private float pulseAmount = 0.25f;

        private readonly List<GameObject> minions = new List<GameObject>();
        private readonly List<Telegraph> circles = new List<Telegraph>();
        private readonly List<Vector2> spots = new List<Vector2>();
        private Vector3 visualBaseScale = Vector3.one;
        private float driftSign = 1f;
        private float driftTimer;
        private int summonedCount;
        private bool warnedNoRanged;

        /// <summary>The melee minion it summons (the smoke test spawns it on its own too).</summary>
        public GameObject MinionPrefab => minionPrefab;
        /// <summary>The ranged minion it summons every other time (can be empty).</summary>
        public GameObject RangedMinionPrefab => rangedMinionPrefab;

        public int AliveMinions
        {
            get
            {
                minions.RemoveAll(m => m == null || (m.TryGetComponent(out Health h) && h.IsDead));
                return minions.Count;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < minionsPerSummon; i++)
                circles.Add(CreateAreaTelegraph($"Summon {i}"));
            if (pulseVisual == null)
            {
                var sprite = GetComponentInChildren<SpriteRenderer>();
                pulseVisual = sprite != null && sprite.transform != transform ? sprite.transform : null;
            }
            if (pulseVisual != null)
                visualBaseScale = pulseVisual.localScale;
            driftSign = Random.value < 0.5f ? -1f : 1f;
        }

        protected override bool WantsToAttack(float distance) =>
            minionPrefab != null && distance <= data.AttackRange && AliveMinions < maxMinions;

        protected override Vector2 ChaseVelocity()
        {
            driftTimer -= Time.fixedDeltaTime;
            if (driftTimer <= 0f)
            {
                driftTimer = driftSwitchTime * Random.Range(0.7f, 1.3f);
                driftSign = -driftSign;
            }
            float distance = DistanceToTarget;
            float preferred = data.PreferredDistance > 0f ? data.PreferredDistance : data.AttackRange * 0.7f;
            Vector2 toTarget = DirectionToTarget;
            if (distance > data.AttackRange)
                return ChaseDirection * MoveSpeed; // around walls
            if (distance < preferred - distanceBand)
                return -toTarget * MoveSpeed;
            return new Vector2(-toTarget.y, toTarget.x) * driftSign * MoveSpeed * driftSpeedFraction;
        }

        protected override void OnTelegraphStart()
        {
            spots.Clear();
            int count = Mathf.Min(minionsPerSummon, maxMinions - AliveMinions);
            for (int i = 0; i < count; i++)
                spots.Add(FindSpot());
        }

        protected override void OnTelegraphUpdate(float progress)
        {
            for (int i = 0; i < spots.Count && i < circles.Count; i++)
            {
                circles[i].Progress = progress;
                circles[i].ShowArea(spots[i], summonCircleRadius * Mathf.Lerp(0.3f, 1f, progress));
            }
            if (pulseVisual != null)
                pulseVisual.localScale = visualBaseScale * (1f + pulseAmount * Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 3f)));
        }

        protected override void OnTelegraphEnd()
        {
            foreach (Telegraph t in circles)
                t.Hide();
            if (pulseVisual != null)
                pulseVisual.localScale = visualBaseScale;
        }

        protected override void OnAttackStart()
        {
            Transform parent = HomeRoom != null ? HomeRoom.transform : null;
            if (rangedMinionPrefab == null && !warnedNoRanged)
            {
                warnedNoRanged = true;
                Debug.LogWarning($"[SummonerEnemy] {name} has no Ranged Minion Prefab, so every minion is melee. " +
                                 "Run Tools > Playtest > Create Enemy Variants (Levels 2-3) to create and assign them.", this);
            }
            for (int i = 0; i < spots.Count; i++)
            {
                // One melee, one ranged, one melee, ... (counted across summons, so a 1-minion top-up alternates too)
                GameObject prefab = summonedCount++ % 2 == 1 && rangedMinionPrefab != null ? rangedMinionPrefab : minionPrefab;
                GameObject minion = Instantiate(prefab, spots[i], Quaternion.identity, parent);
                if (minion.TryGetComponent(out EnemyBase ai))
                {
                    ai.SetHomeRoom(HomeRoom);
                    ai.SetDamageMultiplier(DamageMultiplier); // S12: minions hit as hard as the level's other enemies
                }
                minions.Add(minion);
            }
            spots.Clear();
        }

        protected override void OnDeath(DamageInfo killingBlow)
        {
            if (!minionsDieWithSummoner)
            {
                minions.Clear(); // they live on as ordinary enemies of the room
                return;
            }
            foreach (GameObject minion in minions)
                if (minion != null && minion.TryGetComponent(out Health h))
                    h.Kill(gameObject);
            minions.Clear();
        }

        private Vector2 FindSpot()
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 spot = Position + Random.insideUnitCircle.normalized * Random.Range(summonDistance.x, summonDistance.y);
                if (IsFree(spot, 0.45f) && InsideHomeRoom(spot, 1.5f))
                    return spot;
            }
            return Position + Random.insideUnitCircle * 0.5f;
        }

        private bool InsideHomeRoom(Vector2 point, float margin)
        {
            Room room = HomeRoom != null ? HomeRoom.GetComponent<Room>() : null;
            if (room == null)
                return true;
            Bounds b = room.WorldBounds;
            b.Expand(-margin * 2f);
            return b.Contains(new Vector3(point.x, point.y, b.center.z));
        }

        private static bool IsFree(Vector2 point, float radius)
        {
            foreach (Collider2D col in Physics2D.OverlapCircleAll(point, radius))
                if (!col.isTrigger)
                    return false;
            return true;
        }
    }
}
