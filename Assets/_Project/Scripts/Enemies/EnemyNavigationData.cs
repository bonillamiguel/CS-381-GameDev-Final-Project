using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Tuning for how enemies find their way to the player (EnemyNavigator, RoomFlowField). One asset,
    /// Data/Enemies/EnemyNavigation.asset, made by Tools > Playtest > Create Enemy Navigation Settings (and by Build
    /// Playable Scenes). See docs/enemies.md, "Pathing".
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemies/Enemy Navigation", fileName = "EnemyNavigation")]
    public class EnemyNavigationData : ScriptableObject
    {
        [Header("Flow field")]
        [Tooltip("Seconds between flow field updates toward the player's tile (only the room the player is in).")]
        [SerializeField, Min(0.02f)] private float refreshInterval = 0.2f;
        [Tooltip("Size of the free square (in tiles) a node needs. 2 = the room validator's 2x2 footprint, so enemies " +
                 "only route through gaps the player fits through.")]
        [SerializeField, Range(1, 4)] private int clearanceTiles = 2;
        [Tooltip("How many nodes out an enemy (or the player) pressed against a wall looks for the nearest walkable node.")]
        [SerializeField, Range(1, 8)] private int snapRings = 3;

        [Header("Line of sight")]
        [Tooltip("With a clear line to the player the enemy walks straight at them. On: also checks two lines along " +
                 "the edges of its body, so it doesn't walk into a corner the centre line just misses.")]
        [SerializeField] private bool bodyWidthLineOfSight = true;
        [Tooltip("Where the edge lines are, as a fraction of the body's radius.")]
        [SerializeField, Range(0f, 1.5f)] private float bodyWidthFraction = 0.9f;

        [Header("Separation")]
        [Tooltip("Enemies whose bodies are closer than this gap push apart a little (so groups don't stack or plug a doorway).")]
        [SerializeField, Min(0f)] private float separationGap = 0.5f;
        [Tooltip("Strongest push, as a fraction of the enemy's move speed. Keep it light.")]
        [SerializeField, Range(0f, 2f)] private float separationStrength = 0.5f;

        [Header("Stuck fallback")]
        [Tooltip("An enemy that is walking toward the player but moves less than Stuck Distance in this many seconds is stuck.")]
        [SerializeField, Min(0.1f)] private float stuckTime = 1f;
        [SerializeField, Min(0f)] private float stuckDistance = 0.3f;
        [Tooltip("Never counted as stuck this close to the player (beyond touching): pressing against the player is fine.")]
        [SerializeField, Min(0f)] private float stuckIgnoreNearPlayer = 1f;
        [Tooltip("A stuck enemy walks sideways for this long, then follows the field again.")]
        [SerializeField, Min(0.05f)] private float nudgeTime = 0.4f;
        [SerializeField, Range(0f, 2f)] private float nudgeSpeedFraction = 1f;

        public float RefreshInterval => refreshInterval;
        public int ClearanceTiles => clearanceTiles;
        public int SnapRings => snapRings;
        public bool BodyWidthLineOfSight => bodyWidthLineOfSight;
        public float BodyWidthFraction => bodyWidthFraction;
        public float SeparationGap => separationGap;
        public float SeparationStrength => separationStrength;
        public float StuckTime => stuckTime;
        public float StuckDistance => stuckDistance;
        public float StuckIgnoreNearPlayer => stuckIgnoreNearPlayer;
        public float NudgeTime => nudgeTime;
        public float NudgeSpeedFraction => nudgeSpeedFraction;
    }
}
