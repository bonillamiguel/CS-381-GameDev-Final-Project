using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// One per level scene. Fills rooms with enemies in waves.
    /// On GameEvents.RoomEntered, only for an uncleared Combat or Boss room (Room.LocksOnEntry && !IsCleared):
    ///   Combat: minWaves..maxWaves waves picked from the floor's EnemyPool (or the room's RoomWaves numbers,
    ///           when the room has that component), placed on the Room's
    ///           enemy spawn points (a red circle warns where each one appears). The next wave starts when
    ///           the current one is dead; when the last wave is dead it raises GameEvents.RoomCleared.
    ///   Boss:   spawns FloorData.BossPrefab in the middle of the room. The boss raises RoomCleared itself
    ///           when it dies, so the spawner doesn't.
    /// The floor comes from GameEvents.FloorStarted (or the Floor field until then).
    /// Difficulty (#35): with an Enemy Mix (EnemyMixData, one per level scene), enemies are picked by its weights,
    /// first rooms and per-wave limits, its extra waves / enemies are added, and its health multiplier applied.
    /// Without one (or with an Enemy Pool Override), every pool enemy is equally likely, as before.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [Tooltip("Used until GameEvents.FloorStarted says which floor this is.")]
        [SerializeField] private FloorData floor;
        [Tooltip("If not empty, used instead of the floor's EnemyPool (for test scenes).")]
        [SerializeField] private List<GameObject> enemyPoolOverride = new List<GameObject>();
        [Tooltip("This level's difficulty curve (#35): enemy weights, first rooms, per-wave limits, extra enemies, HP.")]
        [SerializeField] private EnemyMixData mix;

        [Header("Waves per Combat room")]
        [SerializeField, Min(1)] private int minWaves = 1;
        [SerializeField, Min(1)] private int maxWaves = 2;
        [SerializeField, Min(1)] private int minEnemiesPerWave = 2;
        [SerializeField, Min(1)] private int maxEnemiesPerWave = 3;
        [Tooltip("Extra enemies added for each wave after the first.")]
        [SerializeField, Min(0)] private int extraEnemiesPerLaterWave = 1;
        [Tooltip("Extra enemies for every N combat rooms already cleared in this level (0 = off).")]
        [SerializeField, Min(0)] private int roomsPerExtraEnemy = 2;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float firstWaveDelay = 0.4f;
        [SerializeField, Min(0f)] private float timeBetweenWaves = 0.8f;
        [Tooltip("How long the red circle shows before an enemy appears there.")]
        [SerializeField, Min(0f)] private float spawnWarningTime = 0.8f;
        [SerializeField, Min(0f)] private float bossWarningTime = 1.5f;

        [Header("Placement")]
        [Tooltip("Random offset around a spawn point when several enemies share it.")]
        [SerializeField, Min(0f)] private float spawnJitter = 0.9f;

        [Header("Spawn warning look")]
        [SerializeField] private Sprite warningSprite;
        [SerializeField] private Color warningColor = new Color(1f, 0.15f, 0.15f, 0.5f);
        [SerializeField] private int warningSortingOrder = 3;
        [SerializeField, Min(0.1f)] private float warningRadius = 0.6f;

        private Room activeRoom;
        private Coroutine encounter;
        private int combatRoomsCleared;
        private int combatRoomsEntered;

        [Header("Heat (stretch #9)")]
        [Tooltip("The Heat modifiers chosen at the Hub desk: enemy HP and extra waves (Data/Meta/Heat).")]
        [SerializeField] private Game.Meta.HeatData heat;

        [Header("Elites (#36)")]
        [Tooltip("Tiers and elite chances. Elites come from the floor's Elite Enemy Pool (same order as the Enemy Pool).")]
        [SerializeField] private Game.Meta.SuspicionData suspicion;
        private readonly HashSet<GameObject> alive = new HashSet<GameObject>();
        private readonly List<Telegraph> warnings = new List<Telegraph>();

        public bool InEncounter => activeRoom != null;
        public Game.Meta.HeatData Heat => heat;
        /// <summary>The last combat encounter started: its waves, and whether it was an elite room (smoke test).</summary>
        public int LastWaves { get; private set; }
        public bool LastWasElite { get; private set; }
        /// <summary>Enemies the last combat encounter spawned so far, and how many of them were elite versions.</summary>
        public int LastSpawned { get; private set; }
        public int LastElitesSpawned { get; private set; }
        /// <summary>The HP multiplier of the last combat room's enemies (enemy mix times Heat), for the smoke test.</summary>
        public float LastHealthMultiplier { get; private set; } = 1f;
        /// <summary>S12: the last combat room's own waves after the mix's cap, and its enemies' damage multiplier.</summary>
        public int LastRoomWaves { get; private set; }
        public float LastDamageMultiplier { get; private set; } = 1f;

        public int AliveCount => alive.Count;
        public EnemyMixData Mix => mix;
        /// <summary>The mix is used unless a test scene overrides the pool.</summary>
        private bool UsesMix => mix != null && enemyPoolOverride.Count == 0;

        private void OnEnable()
        {
            GameEvents.RoomEntered += HandleRoomEntered;
            GameEvents.RoomCleared += HandleRoomCleared;
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.FloorStarted += HandleFloorStarted;
        }

        private void OnDisable()
        {
            GameEvents.RoomEntered -= HandleRoomEntered;
            GameEvents.RoomCleared -= HandleRoomCleared;
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.FloorStarted -= HandleFloorStarted;
        }

        private void OnDestroy()
        {
            foreach (Telegraph t in warnings)
                if (t != null)
                    Destroy(t.gameObject);
        }

        private void HandleFloorStarted(FloorData newFloor)
        {
            floor = newFloor;
            // Rooms are counted per level, not per floor: a level's second floor carries on from its first, so the enemy
            // mix's first rooms, the extra enemies and the elites' first room keep the level's curve.
            int before = newFloor != null ? newFloor.CombatRoomOffset : 0;
            combatRoomsCleared = before;
            combatRoomsEntered = before;
        }

        /// <summary>The level's combat rooms entered so far (this floor's, plus the earlier floors' offset).</summary>
        public int CombatRoomsEntered => combatRoomsEntered;

        private void HandleRoomEntered(GameObject roomObject)
        {
            Room room = roomObject != null ? roomObject.GetComponent<Room>() : null;
            if (room == null || room.IsCleared || !room.LocksOnEntry || room == activeRoom)
                return;

            if (encounter != null)
                StopCoroutine(encounter);
            activeRoom = room;
            alive.Clear();
            if (room.Type == RoomType.Combat)
                combatRoomsEntered++;

            if (room.Type == RoomType.Boss && floor != null && floor.BossPrefab != null)
                encounter = StartCoroutine(BossEncounter(room));
            else
                encounter = StartCoroutine(CombatEncounter(room));
        }

        private void HandleRoomCleared(GameObject roomObject)
        {
            if (activeRoom == null || roomObject != activeRoom.gameObject)
                return;
            if (activeRoom.Type == RoomType.Combat)
                combatRoomsCleared++;
            // Cleared by someone else (the boss, or F9 in the Editor): stop spawning.
            if (encounter != null)
                StopCoroutine(encounter);
            encounter = null;
            activeRoom = null;
            HideWarnings();
        }

        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => alive.Remove(enemy);

        // ---------- Encounters ----------

        private IEnumerator CombatEncounter(Room room)
        {
            IReadOnlyList<GameObject> pool = EnemyPool();
            if (pool.Count == 0)
            {
                Debug.LogWarning($"[WaveSpawner] No enemies to spawn in '{room.name}' (empty enemy pool). Clearing it.", this);
                Clear(room);
                yield break;
            }

            // The room's own wave config wins over the spawner's defaults.
            room.TryGetComponent(out RoomWaves config);
            int lowWaves = config != null ? config.MinWaves : minWaves;
            int highWaves = config != null ? config.MaxWaves : Mathf.Max(minWaves, maxWaves);
            int lowEnemies = config != null ? config.MinEnemiesPerWave : minEnemiesPerWave;
            int highEnemies = config != null ? config.MaxEnemiesPerWave : Mathf.Max(minEnemiesPerWave, maxEnemiesPerWave);
            int perLaterWave = config != null ? config.ExtraEnemiesPerLaterWave : extraEnemiesPerLaterWave;

            room.TryGetComponent(out EliteRoom elite);
            int roomWaves = Random.Range(lowWaves, highWaves + 1);
            if (UsesMix)
                roomWaves = mix.CapWaves(roomWaves); // S12: fewer waves on later levels
            int waves = roomWaves + (UsesMix ? mix.ExtraWaves : 0) +
                        (elite != null ? elite.ExtraWaves : 0) + (heat != null ? heat.ExtraWaves : 0);
            float healthMultiplier = (UsesMix ? mix.HealthMultiplier : 1f) * (heat != null ? heat.EnemyHealthMultiplier : 1f);
            float damageMultiplier = UsesMix ? mix.DamageMultiplier : 1f;
            LastWaves = waves;
            LastRoomWaves = roomWaves;
            LastHealthMultiplier = healthMultiplier;
            LastDamageMultiplier = damageMultiplier;
            LastWasElite = elite != null;
            LastSpawned = 0;
            LastElitesSpawned = 0;
            int bonus = (roomsPerExtraEnemy > 0 ? combatRoomsCleared / roomsPerExtraEnemy : 0) +
                        (UsesMix ? mix.ExtraEnemiesPerWave : 0);
            yield return new WaitForSeconds(firstWaveDelay);

            var countsThisWave = new Dictionary<GameObject, int>();
            for (int wave = 0; wave < waves; wave++)
            {
                if (wave > 0)
                    yield return new WaitForSeconds(timeBetweenWaves);

                int count = Random.Range(lowEnemies, highEnemies + 1) + wave * perLaterWave + bonus;
                if (UsesMix)
                    count = mix.ScaleCount(count); // S12: but each one more dangerous
                if (elite != null)
                    count = Mathf.CeilToInt(count * elite.EnemyMultiplier);
                List<Vector2> positions = PickPositions(room, count);
                ShowWarnings(positions);
                yield return new WaitForSeconds(spawnWarningTime);
                HideWarnings();

                countsThisWave.Clear();
                foreach (Vector2 position in positions)
                {
                    GameObject prefab = ChooseEnemy(pool, combatRoomsEntered, countsThisWave);
                    if (elite != null && Random.value < elite.EliteChance)
                    {
                        GameObject eliteVersion = EliteVersion(prefab);
                        if (eliteVersion != prefab)
                            LastElitesSpawned++;
                        prefab = eliteVersion;
                    }
                    GameObject enemy = Spawn(prefab, position, room);
                    LastSpawned++;
                    ScaleHealth(enemy, healthMultiplier);
                    if (enemy != null && enemy.TryGetComponent(out EnemyBase ai))
                        ai.SetDamageMultiplier(damageMultiplier);
                }

                // Wait for the wave to die. Destroyed enemies that never raised EnemyKilled are dropped too.
                // Before calling it done, pick up living enemies the spawner didn't place itself (summoned minions,
                // which outlive their summoner), so the room stays locked until they're dead too.
                while (true)
                {
                    alive.RemoveWhere(e => e == null);
                    if (alive.Count == 0 && AdoptOtherEnemies(room) == 0)
                        break;
                    yield return null;
                }
            }

            Clear(room);
        }

        private IEnumerator BossEncounter(Room room)
        {
            Vector2 center = room.transform.position;
            ShowWarnings(new List<Vector2> { center }, 2.5f);
            yield return new WaitForSeconds(bossWarningTime);
            HideWarnings();
            GameObject boss = Spawn(floor.BossPrefab, center, room);
            ScaleHealth(boss, heat != null ? heat.EnemyHealthMultiplier : 1f);
            encounter = null;
            // The boss raises RoomCleared when it dies (see HandleRoomCleared).
        }

        private void Clear(Room room)
        {
            encounter = null;
            GameEvents.RaiseRoomCleared(room.gameObject); // HandleRoomCleared resets activeRoom
        }

        // ---------- Helpers ----------

        /// <summary>Can elites replace normal enemies in the Nth combat room of this level (suspicion tier 2+, later rooms)?</summary>
        public bool ElitesAllowed(int combatRoomNumber)
        {
            if (suspicion == null || floor == null || floor.EliteEnemyPool.Count == 0)
                return false;
            int tier = suspicion.TierOf(Game.Meta.RunStats.Current.Suspicion);
            return tier >= 2 && suspicion.EliteChance(tier) > 0f && combatRoomNumber >= suspicion.EliteFromRoom;
        }

        /// <summary>
        /// An enemy for the Nth combat room: from the level's Enemy Mix when there is one (weights, first rooms, per-wave
        /// limits counted in countsThisWave, which this adds the pick to), else any pool enemy with equal chance.
        /// From suspicion tier 2 in later rooms, sometimes its elite version.
        /// </summary>
        public GameObject ChooseEnemy(IReadOnlyList<GameObject> pool, int combatRoomNumber, Dictionary<GameObject, int> countsThisWave = null)
        {
            GameObject chosen = UsesMix ? mix.Pick(combatRoomNumber, countsThisWave, () => Random.value) : null;
            if (chosen == null)
                chosen = pool[Random.Range(0, pool.Count)];
            if (countsThisWave != null)
                countsThisWave[chosen] = countsThisWave.TryGetValue(chosen, out int n) ? n + 1 : 1;
            if (!ElitesAllowed(combatRoomNumber))
                return chosen;
            int tier = suspicion.TierOf(Game.Meta.RunStats.Current.Suspicion);
            if (Random.value >= suspicion.EliteChance(tier))
                return chosen;
            return EliteVersion(chosen);
        }

        /// <summary>The floor's elite version of a pool enemy (same index in the Elite Enemy Pool), or the enemy itself.</summary>
        public GameObject EliteVersion(GameObject chosen)
        {
            if (floor == null || chosen == null)
                return chosen;
            int index = -1;
            for (int i = 0; i < floor.EnemyPool.Count; i++)
                if (floor.EnemyPool[i] == chosen)
                    index = i;
            GameObject elite = index >= 0 && index < floor.EliteEnemyPool.Count ? floor.EliteEnemyPool[index] : null;
            return elite != null ? elite : chosen;
        }

        private IReadOnlyList<GameObject> EnemyPool()
        {
            var list = new List<GameObject>();
            IEnumerable<GameObject> source = enemyPoolOverride.Count > 0
                ? enemyPoolOverride
                : (IEnumerable<GameObject>)(floor != null ? floor.EnemyPool : new List<GameObject>());
            foreach (GameObject prefab in source)
                if (prefab != null)
                    list.Add(prefab);
            return list;
        }

        private GameObject Spawn(GameObject prefab, Vector2 position, Room room)
        {
            GameObject enemy = Instantiate(prefab, position, Quaternion.identity, room.transform);
            if (enemy.TryGetComponent(out EnemyBase ai))
                ai.SetHomeRoom(room.gameObject);
            alive.Add(enemy);
            return enemy;
        }

        /// <summary>
        /// Adds every living enemy under the room (e.g. a summoner's minions, which are children of the room) to the
        /// alive set. Returns how many were added.
        /// </summary>
        private int AdoptOtherEnemies(Room room)
        {
            int added = 0;
            foreach (EnemyBase enemy in room.GetComponentsInChildren<EnemyBase>())
            {
                if (enemy == null || alive.Contains(enemy.gameObject) ||
                    (enemy.TryGetComponent(out Health health) && health.IsDead))
                    continue;
                alive.Add(enemy.gameObject);
                added++;
            }
            return added;
        }

        /// <summary>Scales a freshly spawned enemy's max HP (it starts at full health). 1 = unchanged.</summary>
        private static void ScaleHealth(GameObject enemy, float multiplier)
        {
            if (enemy == null || Mathf.Approximately(multiplier, 1f) || !enemy.TryGetComponent(out Health health))
                return;
            // Full health either way: more max HP heals by the difference, less clamps Current down to it.
            health.SetMaxHealth(health.Max * multiplier);
        }

        /// <summary>Spawn points in random order, reused with a small random offset if there are more enemies than points.</summary>
        private List<Vector2> PickPositions(Room room, int count)
        {
            var points = new List<Vector2>();
            foreach (Transform t in room.EnemySpawnPoints)
                if (t != null)
                    points.Add(t.position);
            if (points.Count == 0)
                points.Add(room.transform.position);

            for (int i = points.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (points[i], points[j]) = (points[j], points[i]);
            }

            var result = new List<Vector2>(count);
            for (int i = 0; i < count; i++)
            {
                Vector2 p = points[i % points.Count];
                if (i >= points.Count)
                    p += Random.insideUnitCircle * spawnJitter;
                result.Add(p);
            }
            return result;
        }

        private void ShowWarnings(List<Vector2> positions, float radiusMultiplier = 1f)
        {
            while (warnings.Count < positions.Count)
                warnings.Add(Telegraph.Create("SpawnWarning", warningSprite, warningColor, warningSortingOrder));
            for (int i = 0; i < positions.Count; i++)
                if (warnings[i] != null)
                    warnings[i].ShowArea(positions[i], warningRadius * radiusMultiplier);
        }

        private void HideWarnings()
        {
            foreach (Telegraph t in warnings)
                if (t != null)
                    t.Hide();
        }
    }
}
