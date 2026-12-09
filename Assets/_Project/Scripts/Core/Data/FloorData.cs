using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Everything that makes one floor different. Each level (area) is three floors, each its own FloorData, chained
    /// through Next Floor: two room floors (start, combat rooms, then an exit room) and a short boss floor (an
    /// antechamber, then the boss room). The floors of one area share its scene (Scene Name); the FloorGenerator builds
    /// whichever floor the run is on. Levels should need new FloorData assets plus art and room prefabs, never new scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "Floor_", menuName = "Unprompted/Floor")]
    public class FloorData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string displayName;          // "Cyberjunk 2177"
        [Tooltip("The level (area) this floor belongs to: 1 Cyberjunk 2177, 2 Elden Necklace, 3 the Core.")]
        [SerializeField, Min(1)] private int levelNumber = 1;
        [Tooltip("Which floor of its level, 1-3 (0 = an old single-floor level asset).")]
        [SerializeField, Min(0)] private int floorNumber = 0;
        [Tooltip("The floor's own name, e.g. \"the corpo plaza\" (the HUD shows it after the level's name).")]
        [SerializeField] private string floorName;
        [Tooltip("Exact scene name, as listed in Build Profiles.")]
        [SerializeField] private string sceneName;
        [SerializeField] private string levelCardText;        // "Welcome to Night-ish City"
        [SerializeField] private string currencyName = "Teddies";
        [SerializeField] private Sprite currencySprite;

        [Header("Rooms")]
        [SerializeField] private GameObject startRoom;
        [SerializeField] private List<GameObject> roomTemplates = new List<GameObject>();
        [SerializeField] private GameObject fragmentRoom;
        [Tooltip("Boss floors end in this room (the boss spawns there). Leave empty on room floors.")]
        [SerializeField] private GameObject bossRoom;
        [Tooltip("Room floors end in this room: walking onto its exit goes to the next floor. Leave empty on boss floors.")]
        [SerializeField] private GameObject exitRoom;
        [Tooltip("Combat rooms between the start room and the last room (0 = straight from the antechamber to the boss).")]
        [SerializeField, Min(0)] private int minRooms = 6;
        [SerializeField, Min(0)] private int maxRooms = 8;
        [Tooltip("Combat rooms of this level before this floor, so the enemy mix's \"From Combat Room\" and elites count " +
                 "from the level's first room, not the floor's.")]
        [SerializeField, Min(0)] private int combatRoomOffset = 0;

        [Header("Enemies")]
        [SerializeField] private List<GameObject> enemyPool = new List<GameObject>();
        [Tooltip("Only spawned when suspicion is high enough.")]
        [SerializeField] private List<GameObject> eliteEnemyPool = new List<GameObject>();
        [SerializeField] private GameObject bossPrefab;

        [Header("Upgrades")]
        [SerializeField] private List<UpgradeData> techUpgrades = new List<UpgradeData>();
        [Tooltip("Imagination upgrades this level's fragment rooms can offer.")]
        [SerializeField] private List<UpgradeData> fragmentUpgrades = new List<UpgradeData>();

        [Header("Audio")]
        [SerializeField] private AudioClip music;
        [SerializeField] private AudioClip bossMusic;

        [Header("Story (docs/story.md)")]
        [Tooltip("Plays when the floor starts (the level's opening beat on its first floor).")]
        [SerializeField] private DialogueData introDialogue;
        [Tooltip("Plays when the floor is done (exit taken, or boss dead), before the next floor loads.")]
        [SerializeField] private DialogueData outroDialogue;
        [Tooltip("Boss floors: plays the first time the player enters the boss room.")]
        [SerializeField] private DialogueData bossIntroDialogue;

        [Header("Progression")]
        [SerializeField] private FloorData nextFloor;         // null on the last floor of the last level

        public string DisplayName => displayName;
        public int LevelNumber => levelNumber;
        public int FloorNumber => floorNumber;
        public string FloorName => floorName;
        public string SceneName => sceneName;
        public string LevelCardText => levelCardText;
        public string CurrencyName => currencyName;
        public Sprite CurrencySprite => currencySprite;
        public GameObject StartRoom => startRoom;
        public IReadOnlyList<GameObject> RoomTemplates => roomTemplates;
        public GameObject FragmentRoom => fragmentRoom;
        public GameObject BossRoom => bossRoom;
        public GameObject ExitRoom => exitRoom;
        /// <summary>True when the floor ends in a boss room; false when it ends in an exit room.</summary>
        public bool IsBossFloor => exitRoom == null;
        /// <summary>The room the floor's chain ends in: the exit room on room floors, the boss room on boss floors.</summary>
        public GameObject EndRoom => exitRoom != null ? exitRoom : bossRoom;
        public int CombatRoomOffset => combatRoomOffset;
        public int MinRooms => minRooms;
        public int MaxRooms => Mathf.Max(minRooms, maxRooms);
        public IReadOnlyList<GameObject> EnemyPool => enemyPool;
        public IReadOnlyList<GameObject> EliteEnemyPool => eliteEnemyPool;
        public GameObject BossPrefab => bossPrefab;
        public IReadOnlyList<UpgradeData> TechUpgrades => techUpgrades;
        public IReadOnlyList<UpgradeData> FragmentUpgrades => fragmentUpgrades;
        public AudioClip Music => music;
        public AudioClip BossMusic => bossMusic;
        public DialogueData IntroDialogue => introDialogue;
        public DialogueData OutroDialogue => outroDialogue;
        public DialogueData BossIntroDialogue => bossIntroDialogue;
        public FloorData NextFloor => nextFloor;
        /// <summary>True when the next floor belongs to another level (or there is none): a boss was beaten.</summary>
        public bool NextIsNewLevel => nextFloor == null || nextFloor.LevelNumber != levelNumber;
        public bool IsLastFloor => nextFloor == null;
    }
}
