using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// Optional wave config for one room. Put it next to the Room component; the WaveSpawner uses these numbers
    /// for this room instead of its own defaults. Rooms without it use the spawner's settings.
    /// (Rooms cleared earlier on the floor still add extra enemies through the spawner's Rooms Per Extra Enemy.)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Room))]
    public class RoomWaves : MonoBehaviour
    {
        [SerializeField, Min(1)] private int minWaves = 1;
        [SerializeField, Min(1)] private int maxWaves = 2;
        [SerializeField, Min(1)] private int minEnemiesPerWave = 2;
        [SerializeField, Min(1)] private int maxEnemiesPerWave = 3;
        [Tooltip("Extra enemies added for each wave after the first.")]
        [SerializeField, Min(0)] private int extraEnemiesPerLaterWave = 1;

        public int MinWaves => minWaves;
        public int MaxWaves => Mathf.Max(minWaves, maxWaves);
        public int MinEnemiesPerWave => minEnemiesPerWave;
        public int MaxEnemiesPerWave => Mathf.Max(minEnemiesPerWave, maxEnemiesPerWave);
        public int ExtraEnemiesPerLaterWave => extraEnemiesPerLaterWave;
    }
}
