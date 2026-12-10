using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// Marks a combat room as an elite room (stretch #9). The FloorGenerator adds it to one combat room per room floor
    /// (never the first) and configures it from its own settings. Its door icon and minimap cell are gold; the wave
    /// spawner gives it Extra Waves, Enemy Multiplier times the enemies, and swaps each enemy for its elite version at
    /// Elite Chance; clearing it pays Bonus Credits and Bonus Picks extra upgrade picks.
    /// </summary>
    [DisallowMultipleComponent]
    public class EliteRoom : MonoBehaviour
    {
        [SerializeField, Min(0)] private int extraWaves = 1;
        [SerializeField, Min(1f)] private float enemyMultiplier = 1.5f;
        [SerializeField, Range(0f, 1f)] private float eliteChance = 0.4f;
        [SerializeField, Min(0)] private int bonusCredits = 30;
        [SerializeField, Min(0)] private int bonusPicks = 1;

        public int ExtraWaves => extraWaves;
        public float EnemyMultiplier => enemyMultiplier;
        public float EliteChance => eliteChance;
        public int BonusCredits => bonusCredits;
        public int BonusPicks => bonusPicks;

        public void Configure(int waves, float multiplier, float chance, int credits, int picks)
        {
            extraWaves = Mathf.Max(0, waves);
            enemyMultiplier = Mathf.Max(1f, multiplier);
            eliteChance = Mathf.Clamp01(chance);
            bonusCredits = Mathf.Max(0, credits);
            bonusPicks = Mathf.Max(0, picks);
        }

        /// <summary>True if the room (a Room's GameObject) is an elite room.</summary>
        public static bool Is(GameObject room) => room != null && room.TryGetComponent(out EliteRoom _);
    }
}
