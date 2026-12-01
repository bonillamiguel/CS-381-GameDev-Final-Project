using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Difficulty curve for one level (#35), Data/Enemies/Mix/EnemyMix_L*.asset. The level's WaveSpawner uses it to
    /// pick enemies and size waves, so a level is tuned here in the Inspector with no code changes.
    ///   Entries:  which enemies the level spawns, how often (Weight, relative to the others), from which combat room
    ///             (From Combat Room, 1 = the first), and at most how many per wave (Max Per Wave, 0 = no limit).
    ///   Waves:    Extra Waves / Extra Enemies Per Wave are added on top of the room's own wave numbers (RoomWaves).
    ///   Stats:    Health Multiplier scales every enemy the spawner places (not bosses, not summoned minions);
    ///             per-enemy stats stay on each EnemyData asset.
    /// Entries should be enemies from the floor's Enemy Pool, so elites (#36) can still swap in by pool index.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyMix", menuName = "Unprompted/Enemy Mix")]
    public class EnemyMixData : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            [SerializeField] private GameObject enemy;
            [Tooltip("How often this enemy is picked compared to the others (0 = never).")]
            [SerializeField, Min(0f)] private float weight = 1f;
            [Tooltip("First combat room of the level where it can appear (1 = the first combat room).")]
            [SerializeField, Min(1)] private int fromCombatRoom = 1;
            [Tooltip("At most this many in one wave (0 = no limit).")]
            [SerializeField, Min(0)] private int maxPerWave;

            public GameObject Enemy => enemy;
            public float Weight => weight;
            public int FromCombatRoom => fromCombatRoom;
            public int MaxPerWave => maxPerWave;

            public Entry() { }

            public Entry(GameObject enemy, float weight, int fromCombatRoom = 1, int maxPerWave = 0)
            {
                this.enemy = enemy;
                this.weight = weight;
                this.fromCombatRoom = fromCombatRoom;
                this.maxPerWave = maxPerWave;
            }

            /// <summary>Can it spawn in this combat room, given how many of it this wave already has?</summary>
            public bool Allowed(int combatRoomNumber, int alreadyInWave) =>
                enemy != null && weight > 0f && combatRoomNumber >= fromCombatRoom &&
                (maxPerWave <= 0 || alreadyInWave < maxPerWave);
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        [Header("Waves (added to the room's own numbers)")]
        [SerializeField, Min(0)] private int extraWaves;
        [SerializeField, Min(0)] private int extraEnemiesPerWave;

        [Header("Stats")]
        [Tooltip("Multiplies the max HP of every enemy the spawner places on this level.")]
        [SerializeField, Min(0.1f)] private float healthMultiplier = 1f;

        public IReadOnlyList<Entry> Entries => entries;
        public int ExtraWaves => extraWaves;
        public int ExtraEnemiesPerWave => extraEnemiesPerWave;
        public float HealthMultiplier => healthMultiplier;

        /// <summary>
        /// A weighted random enemy for this combat room, respecting From Combat Room and Max Per Wave.
        /// If every allowed enemy is at its wave limit, the limits are ignored; null if nothing can spawn in this room
        /// (the spawner then falls back to the floor's whole pool). random01 returns a value in [0, 1].
        /// </summary>
        public GameObject Pick(int combatRoomNumber, IReadOnlyDictionary<GameObject, int> countsThisWave, System.Func<float> random01)
        {
            GameObject picked = PickFrom(combatRoomNumber, countsThisWave, random01);
            return picked != null ? picked : PickFrom(combatRoomNumber, null, random01);
        }

        private GameObject PickFrom(int combatRoomNumber, IReadOnlyDictionary<GameObject, int> counts, System.Func<float> random01)
        {
            float total = 0f;
            foreach (Entry e in entries)
                if (e.Allowed(combatRoomNumber, CountOf(counts, e.Enemy)))
                    total += e.Weight;
            if (total <= 0f)
                return null;

            float roll = Mathf.Clamp01(random01()) * total;
            Entry last = null;
            foreach (Entry e in entries)
            {
                if (!e.Allowed(combatRoomNumber, CountOf(counts, e.Enemy)))
                    continue;
                last = e;
                if (roll < e.Weight)
                    return e.Enemy;
                roll -= e.Weight;
            }
            return last?.Enemy; // roll == total (random01 returned 1)
        }

        private static int CountOf(IReadOnlyDictionary<GameObject, int> counts, GameObject enemy) =>
            counts != null && enemy != null && counts.TryGetValue(enemy, out int n) ? n : 0;
    }
}
