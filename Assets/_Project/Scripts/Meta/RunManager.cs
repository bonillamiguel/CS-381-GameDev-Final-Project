using System.Collections;
using Game.Core;
using Game.Player;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// One per level scene. Owns the run, which spans the three level scenes and their floors (each level is three floors
    /// that share its scene: two room floors, then a boss floor):
    ///   - Awake: a new run (RunStats.StartNew) when the scene is the first level, so upgrades and stats reset.
    ///   - PlayerSpawned: clears the player's stat modifiers and re-applies this run's upgrades, gives back the
    ///     weapons carried from the last level and sets the HP carried over (all empty on a new run).
    ///   - Tracks level, time, kills, rooms cleared, damage taken, upgrades and suspicion in RunStats.Current.
    ///   - PlayerDied: controls off, then RunEnded(Died) after deathScreenDelay. The death screen offers
    ///     Restart (or set autoRestartDelay to restart by itself when there is no screen).
    ///   - FloorExitReached (a room floor's exit): FloorCompleted, controls off, HP and weapons saved to RunStats, and
    ///     after nextFloorDelay (and the floor's outro beat) the next floor loads: the same scene again, which builds
    ///     RunStats.Floor.
    ///   - BossDefeated: FloorCompleted, then
    ///       * if the floor has a Next Floor: as above, after nextLevelDelay, healing healBetweenLevels on the way;
    ///       * on the last floor (no Next Floor, or Level Number >= endRunAfterLevel when that is set):
    ///         RunEnded(Won) after winDelay (and the boss's outro beat).
    /// When the run ends the game pauses (the end screens resume it when they load a scene).
    /// </summary>
    public class RunManager : MonoBehaviour
    {
        [Tooltip("Start a fresh run when this scene loads (true for the first level only).")]
        [SerializeField] private bool startNewRun = true;
        [Tooltip("Scene a restart goes back to (the first level). Empty = reload this scene.")]
        [SerializeField] private string firstLevelScene = "";
        [Tooltip("0 = the run is won after the boss of the last floor (the one with no Next Floor). " +
                 "Above 0: also win after this level's boss (e.g. 1 for a Level-1-only demo build).")]
        [SerializeField, Min(0)] private int endRunAfterLevel = 0;
        [Tooltip("Seconds (real time) between dying and RunEnded(Died).")]
        [SerializeField, Min(0f)] private float deathScreenDelay = 1.2f;
        [Tooltip("Seconds (real time) between the last boss dying and RunEnded(Won).")]
        [SerializeField, Min(0f)] private float winDelay = 2f;
        [Tooltip("Seconds (real time) between a boss dying and the next level loading.")]
        [SerializeField, Min(0f)] private float nextLevelDelay = 2.5f;
        [Tooltip("Fraction of max HP healed when moving to the next level (0 = keep HP as it was, 1 = full).")]
        [SerializeField, Range(0f, 1f)] private float healBetweenLevels = 0.35f;
        [Tooltip("Seconds (real time) between taking a floor's exit and the next floor loading (its outro beat plays first).")]
        [SerializeField, Min(0f)] private float nextFloorDelay = 1.2f;
        [Tooltip("Fraction of max HP healed between the floors of one level (0 = keep HP as it was).")]
        [SerializeField, Range(0f, 1f)] private float healBetweenFloors = 0f;
        [Tooltip("Longest wait (real seconds) for a story beat to finish before the next floor loads anyway.")]
        [SerializeField, Min(1f)] private float storyWaitLimit = 180f;
        [Tooltip("A floor change waits until no story beat has played for this long (real seconds).")]
        [SerializeField, Min(0f)] private float storyQuietTime = 0.3f;
        [Tooltip("If above 0, reload the level this many seconds after RunEnded (for scenes without end screens).")]
        [SerializeField, Min(0f)] private float autoRestartDelay = 0f;
        [Tooltip("Credits, permanent upgrades and scene names (Data/Meta/Progression).")]
        [SerializeField] private ProgressionData progression;
        [Tooltip("The Heat modifiers chosen at the Hub desk (Data/Meta/Heat): damage taken and player stats.")]
        [SerializeField] private HeatData heat;
        [Tooltip("Dying on this level or later counts as dying in the Core (the next work day's special line).")]
        [SerializeField, Min(1)] private int coreLevel = 3;

        private FloorData currentFloor;
        private GameObject player;
        private bool ending;
        private int dialoguesOpen; // a story beat is playing: floor changes and the win wait for it

        public RunStats Stats => RunStats.Current;
        public ProgressionData Progression => progression;

        /// <summary>0 = win after the last floor. Above 0: the run is also won after this level's boss (e.g. a demo build).</summary>
        public int EndRunAfterLevel
        {
            get => endRunAfterLevel;
            set => endRunAfterLevel = Mathf.Max(0, value);
        }
        /// <summary>True from the moment the boss dies until the next level loads.</summary>
        public bool ChangingLevel { get; private set; }

        private void Awake()
        {
            GamePause.ResetAll();
            RunStats current = RunStats.Current;
            bool launchedHere = current.Launched && !current.Started; // the Hub desk just started this run
            // The run moved on to a later floor of this level (the scene is shared by its floors): keep it.
            bool nextFloorHere = current.Started && !current.Ended && current.Floor != null &&
                                 current.Floor.SceneName == gameObject.scene.name;
            // A run the Hub just launched (at any level) is kept; otherwise Level 1 starts fresh, and a later level only
            // starts one when it's played on its own.
            if (!launchedHere && !nextFloorHere && (startNewRun || !current.Started))
                RunLauncher.PrepareNewRun(progression, FloorLevelGuess()); // played without the Hub (e.g. Play in the Editor)
            RunStats.Current.Started = true;
        }

        private int FloorLevelGuess()
        {
            if (progression != null)
                for (int level = 1; level <= progression.LevelCount; level++)
                    if (progression.LevelScene(level) == gameObject.scene.name)
                        return level;
            return 1;
        }

        private void OnEnable()
        {
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
            GameEvents.PlayerDied += HandlePlayerDied;
            GameEvents.PlayerDamaged += HandlePlayerDamaged;
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.RoomCleared += HandleRoomCleared;
            GameEvents.FloorStarted += HandleFloorStarted;
            GameEvents.UpgradePicked += HandleUpgradePicked;
            GameEvents.FragmentCollected += HandleFragmentCollected;
            GameEvents.BossDefeated += HandleBossDefeated;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.FloorExitReached += HandleFloorExitReached;
            GameEvents.DialogueStarted += HandleDialogueStarted;
            GameEvents.DialogueEnded += HandleDialogueEnded;
            dialoguesOpen = 0;
        }

        private void OnDisable()
        {
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            GameEvents.PlayerDied -= HandlePlayerDied;
            GameEvents.PlayerDamaged -= HandlePlayerDamaged;
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.RoomCleared -= HandleRoomCleared;
            GameEvents.FloorStarted -= HandleFloorStarted;
            GameEvents.UpgradePicked -= HandleUpgradePicked;
            GameEvents.FragmentCollected -= HandleFragmentCollected;
            GameEvents.BossDefeated -= HandleBossDefeated;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.FloorExitReached -= HandleFloorExitReached;
            GameEvents.DialogueStarted -= HandleDialogueStarted;
            GameEvents.DialogueEnded -= HandleDialogueEnded;
        }

        private void HandleDialogueStarted(DialogueData _) => dialoguesOpen++;
        private void HandleDialogueEnded(DialogueData _) => dialoguesOpen = Mathf.Max(0, dialoguesOpen - 1);

        private void Update()
        {
            if (!ending)
                Stats.Seconds += GamePause.RealDeltaTime; // S19: real time (not slowed by slow motion); stops while paused
        }

        /// <summary>Restart button: a fresh run from the first level.</summary>
        public void Restart()
        {
            if (string.IsNullOrEmpty(firstLevelScene))
                SceneFlow.ReloadCurrent();
            else
                SceneFlow.Load(firstLevelScene);
        }

        // ---------- Events ----------

        private void HandlePlayerSpawned(GameObject spawned)
        {
            player = spawned;
            if (player == null || !player.TryGetComponent(out PlayerStatsHolder holder))
                return;
            holder.Stats.ClearModifiers();
            PermanentUpgrades.ApplyTo(holder.Stats, progression);
            if (heat != null)
            {
                heat.ApplyTo(holder.Stats);
                InstallDamageTaken(player);
            }
            foreach (UpgradeData upgrade in Stats.Upgrades)
                holder.Stats.ApplyUpgrade(upgrade);

            if (player.TryGetComponent(out PlayerLoadout loadout))
                foreach (WeaponData weapon in Stats.Weapons)
                    loadout.AddWeapon(weapon, equip: false);

            // After the upgrades, so max HP already includes them.
            if (Stats.CarriedHealthFraction.HasValue && player.TryGetComponent(out Health health))
                health.Revive(Stats.CarriedHealthFraction.Value);
        }

        private Health heatHealth;

        /// <summary>Heat's damage-taken multiplier, chained onto the player's damage filter once per player.</summary>
        private void InstallDamageTaken(GameObject target)
        {
            if (!target.TryGetComponent(out Health health) || health == heatHealth)
                return;
            float multiplier = heat.DamageTakenMultiplier;
            if (Mathf.Approximately(multiplier, 1f))
                return;
            heatHealth = health;
            System.Func<DamageInfo, DamageInfo> previous = health.IncomingDamageFilter;
            health.IncomingDamageFilter = info =>
            {
                if (previous != null)
                    info = previous(info);
                info.Amount *= multiplier;
                return info;
            };
        }

        private void HandleFloorStarted(FloorData floor)
        {
            currentFloor = floor;
            if (floor == null)
                return;
            Stats.Floor = floor;
            Stats.LevelReached = Mathf.Max(Stats.LevelReached, floor.LevelNumber);
            Stats.LevelName = floor.DisplayName;
            if (floor.LevelNumber > SaveSystem.Data.furthestLevel)
            {
                SaveSystem.Data.furthestLevel = floor.LevelNumber; // ASSIST's Hub lines get sharper (HubDirector)
                SaveSystem.Save();
            }
        }

        private string lastHitBy = "";

        private void HandlePlayerDamaged(DamageInfo info, float current, float max)
        {
            Stats.DamageTaken += info.Amount;
            string by = NameOf(info.Source);
            if (!string.IsNullOrEmpty(by))
                lastHitBy = by;
        }

        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info)
        {
            if (info.SourceTeam == Team.Player)
                Stats.DamageDealt += info.Amount;
        }

        /// <summary>"Junk Drone" for an enemy (or its bullet's shooter), else the object's name without "(Clone)".</summary>
        private static string NameOf(GameObject source)
        {
            if (source == null)
                return "";
            var enemy = source.GetComponentInParent<Game.Enemies.EnemyBase>();
            if (enemy != null && enemy.Data != null && !string.IsNullOrEmpty(enemy.Data.DisplayName))
                return enemy.Data.DisplayName;
            return source.name.Replace("(Clone)", "").Trim();
        }
        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => Stats.EnemiesKilled++;
        private void HandleRoomCleared(GameObject room) => Stats.RoomsCleared++;
        private void HandleUpgradePicked(UpgradeData upgrade) => Stats.AddUpgrade(upgrade);

        private void HandleFragmentCollected(UpgradeData upgrade)
        {
            if (upgrade != null)
                Stats.FragmentsCollected++;
            if (upgrade == null || upgrade.SuspicionCost <= 0)
                return;
            Stats.Suspicion += upgrade.SuspicionCost;
            GameEvents.RaiseSuspicionChanged(Stats.Suspicion);
        }

        private void HandlePlayerDied()
        {
            if (ending || ChangingLevel)
                return;
            GamePause.LockPlayerInput(this);
            Stats.KilledBy = lastHitBy;
            if (currentFloor != null && currentFloor.LevelNumber >= coreLevel)
            {
                SaveSystem.Data.diedInCore = true; // the next work day: ASSIST explains why he can try again (script v2)
                SaveSystem.Save();
            }
            StartCoroutine(EndRun(RunResult.Died, deathScreenDelay));
        }

        /// <summary>A room floor's exit: on to the level's next floor (its scene again).</summary>
        private void HandleFloorExitReached(GameObject exit)
        {
            if (ending || ChangingLevel || currentFloor == null || currentFloor.IsBossFloor)
                return;
            Stats.FloorsCleared++;
            GameEvents.RaiseFloorCompleted(currentFloor);
            if (currentFloor.IsLastFloor)
                StartCoroutine(EndRun(RunResult.Won, winDelay)); // a misconfigured last floor without a boss
            else
                StartCoroutine(LoadNextFloor(currentFloor.NextFloor, nextFloorDelay, heal: healBetweenFloors));
        }

        private void HandleBossDefeated(GameObject boss)
        {
            if (ending || ChangingLevel)
                return;
            Stats.BossesDefeated++;
            if (currentFloor == null || currentFloor.NextIsNewLevel)
                UnlockNextLevel(currentFloor);
            if (currentFloor != null)
                GameEvents.RaiseFloorCompleted(currentFloor);
            if (currentFloor == null || currentFloor.IsLastFloor)
            {
                Stats.FinalBossDefeated = true;
                SaveSystem.Data.gameBeaten = true;
                SaveSystem.Save();
            }

            if (IsLastLevel(currentFloor))
                StartCoroutine(EndRun(RunResult.Won, winDelay));
            else
                StartCoroutine(LoadNextFloor(currentFloor.NextFloor, nextLevelDelay,
                    heal: currentFloor.NextIsNewLevel ? healBetweenLevels : healBetweenFloors));
        }

        /// <summary>Beating a level's boss once lets later runs start at the next level (level select at the desk).</summary>
        private void UnlockNextLevel(FloorData floor)
        {
            if (floor == null || floor.IsLastFloor)
                return;
            int max = progression != null ? progression.LevelCount : floor.LevelNumber + 1;
            int unlocked = Mathf.Min(max, floor.LevelNumber + 1);
            if (unlocked > SaveSystem.Data.highestUnlockedLevel)
            {
                SaveSystem.Data.highestUnlockedLevel = unlocked;
                SaveSystem.Save();
            }
        }

        private bool IsLastLevel(FloorData floor)
        {
            if (floor == null || floor.IsLastFloor || string.IsNullOrEmpty(floor.NextFloor.SceneName))
                return true;
            return endRunAfterLevel > 0 && floor.LevelNumber >= endRunAfterLevel;
        }

        /// <summary>True while a story beat (the floor's outro) is playing.</summary>
        public bool StoryPlaying => dialoguesOpen > 0;

        /// <summary>
        /// Waits until no story beat has played for storyQuietTime, so a beat queued behind another line (StoryTriggers
        /// starts it the frame after the first one ends) still holds the floor change.
        /// </summary>
        private IEnumerator WaitForStory()
        {
            float giveUp = Time.realtimeSinceStartup + storyWaitLimit;
            float quietSince = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < giveUp)
            {
                if (StoryPlaying)
                    quietSince = Time.realtimeSinceStartup;
                else if (Time.realtimeSinceStartup - quietSince >= storyQuietTime)
                    yield break;
                yield return null;
            }
        }

        private IEnumerator LoadNextFloor(FloorData next, float delay, float heal)
        {
            ChangingLevel = true;
            GamePause.LockPlayerInput(this);
            Health health = player != null ? player.GetComponent<Health>() : null;
            if (health != null)
                health.AddInvincibilityLock(); // stray bullets can't kill a player who already won the floor

            yield return new WaitForSecondsRealtime(delay);
            yield return WaitForStory(); // the floor's outro beat (StoryTriggers) plays first

            if (health != null && !health.IsDead)
            {
                float fraction = health.Max > 0f ? health.Current / health.Max : 1f;
                Stats.CarriedHealthFraction = Mathf.Clamp01(fraction + heal);
            }
            if (player != null && player.TryGetComponent(out PlayerLoadout loadout))
                Stats.SetWeapons(loadout.Weapons);

            Stats.Floor = next; // the scene below builds this floor
            Debug.Log($"[RunManager] Level {currentFloor.LevelNumber} floor {currentFloor.FloorNumber} done; loading " +
                      $"{next.DisplayName} floor {next.FloorNumber} ({next.SceneName}).", this);
            SceneFlow.Load(next.SceneName);
        }

        private IEnumerator EndRun(RunResult result, float delay)
        {
            ending = true;
            Stats.Result = result;
            yield return new WaitForSecondsRealtime(delay);
            if (result == RunResult.Won)
                yield return WaitForStory(); // the last boss's outro beat
            GamePause.Pause(this);
            GameEvents.RaiseRunEnded(result);

            if (autoRestartDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(autoRestartDelay);
                Restart();
            }
        }
    }
}
