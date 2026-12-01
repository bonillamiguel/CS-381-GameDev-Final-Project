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
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [Tooltip("Used until GameEvents.FloorStarted says which floor this is.")]
        [SerializeField] private FloorData floor;
        [Tooltip("If not empty, used instead of the floor's EnemyPool (for test scenes).")]
        [SerializeField] private List<GameObject> enemyPoolOverride = new List<GameObject>();

        [Header("Waves per Combat room")]
        [SerializeField, Min(1)] private int minWaves = 1;
        [SerializeField, Min(1)] private int maxWaves = 2;
        [SerializeField, Min(1)] private int minEnemiesPerWave = 2;
        [SerializeField, Min(1)] private int maxEnemiesPerWave = 3;
        [Tooltip("Extra enemies added for each wave after the first.")]
        [SerializeField, Min(0)] private int extraEnemiesPerLaterWave = 1;
        [Tooltip("Extra enemies for every N combat rooms already cleared on this floor (0 = off).")]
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

        [Header("Elites (#36)")]
        [Tooltip("Tiers and elite chances. Elites come from the floor's Elite Enemy Pool (same order as the Enemy Pool).")]
        [SerializeField] private Game.Meta.SuspicionData suspicion;
        private readonly HashSet<GameObject> alive = new HashSet<GameObject>();
        private readonly List<Telegraph> warnings = new List<Telegraph>();

        public bool InEncounter => activeRoom != null;
        public int AliveCount => alive.Count;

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
            combatRoomsCleared = 0;
            combatRoomsEntered = 0;
        }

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

            int waves = Random.Range(lowWaves, highWaves + 1);
            int bonus = roomsPerExtraEnemy > 0 ? combatRoomsCleared / roomsPerExtraEnemy : 0;
            yield return new WaitForSeconds(firstWaveDelay);

            for (int wave = 0; wave < waves; wave++)
            {
                if (wave > 0)
                    yield return new WaitForSeconds(timeBetweenWaves);

                int count = Random.Range(lowEnemies, highEnemies + 1) + wave * perLaterWave + bonus;
                List<Vector2> positions = PickPositions(room, count);
                ShowWarnings(positions);
                yield return new WaitForSeconds(spawnWarningTime);
                HideWarnings();

                foreach (Vector2 position in positions)
                    Spawn(ChooseEnemy(pool, combatRoomsEntered), position, room);

                // Wait for the wave to die. Destroyed enemies that never raised EnemyKilled are dropped too.
                while (true)
                {
                    alive.RemoveWhere(e => e == null);
                    if (alive.Count == 0)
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
            Spawn(floor.BossPrefab, center, room);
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

        /// <summary>A random enemy from the pool; from tier 2 in later rooms, sometimes its elite version.</summary>
        public GameObject ChooseEnemy(IReadOnlyList<GameObject> pool, int combatRoomNumber)
        {
            GameObject chosen = pool[Random.Range(0, pool.Count)];
            if (!ElitesAllowed(combatRoomNumber))
                return chosen;
            int tier = suspicion.TierOf(Game.Meta.RunStats.Current.Suspicion);
            if (Random.value >= suspicion.EliteChance(tier))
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
