using System.Collections;
using Game.Core;
using Game.Player;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// One per level scene. Owns the run:
    ///   - Start: a new run (RunStats.StartNew) when the scene is the first level, so upgrades and stats reset.
    ///   - PlayerSpawned: clears the player's stat modifiers and re-applies this run's upgrades
    ///     (none on a new run; all of them when a later level loads).
    ///   - Tracks level, time, kills, rooms cleared, damage taken, upgrades and suspicion in RunStats.Current.
    ///   - PlayerDied: controls off, then RunEnded(Died) after deathScreenDelay. The death screen offers
    ///     Restart (or set autoRestartDelay to restart by itself when there is no screen).
    ///   - BossDefeated on the last level of the run (Level 1 for the playtest): FloorCompleted, then
    ///     RunEnded(Won) after winDelay.
    /// When the run ends the game pauses (the end screens resume it when they load a scene).
    /// </summary>
    public class RunManager : MonoBehaviour
    {
        [Tooltip("Start a fresh run when this scene loads (true for the first level).")]
        [SerializeField] private bool startNewRun = true;
        [Tooltip("Beating the boss of this level ends the run as a win. 1 = temporary win after Level 1.")]
        [SerializeField, Min(1)] private int finalLevel = 1;
        [Tooltip("Seconds (real time) between dying and RunEnded(Died).")]
        [SerializeField, Min(0f)] private float deathScreenDelay = 1.2f;
        [Tooltip("Seconds (real time) between the boss dying and RunEnded(Won).")]
        [SerializeField, Min(0f)] private float winDelay = 2f;
        [Tooltip("If above 0, reload the level this many seconds after RunEnded (for scenes without end screens).")]
        [SerializeField, Min(0f)] private float autoRestartDelay = 0f;

        private FloorData currentFloor;
        private bool ending;

        public RunStats Stats => RunStats.Current;

        private void Awake()
        {
            GamePause.ResetAll();
            if (startNewRun)
                RunStats.StartNew();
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
        }

        private void Update()
        {
            if (!ending)
                Stats.Seconds += Time.deltaTime; // stops while paused
        }

        /// <summary>Restart button: reload the level for a fresh run.</summary>
        public void Restart() => SceneFlow.ReloadCurrent();

        // ---------- Events ----------

        private void HandlePlayerSpawned(GameObject player)
        {
            if (player == null || !player.TryGetComponent(out PlayerStatsHolder holder))
                return;
            holder.Stats.ClearModifiers();
            foreach (UpgradeData upgrade in Stats.Upgrades)
                holder.Stats.ApplyUpgrade(upgrade);
        }

        private void HandleFloorStarted(FloorData floor)
        {
            currentFloor = floor;
            if (floor == null)
                return;
            Stats.LevelReached = Mathf.Max(Stats.LevelReached, floor.LevelNumber);
            Stats.LevelName = floor.DisplayName;
        }

        private void HandlePlayerDamaged(DamageInfo info, float current, float max) => Stats.DamageTaken += info.Amount;
        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => Stats.EnemiesKilled++;
        private void HandleRoomCleared(GameObject room) => Stats.RoomsCleared++;
        private void HandleUpgradePicked(UpgradeData upgrade) => Stats.AddUpgrade(upgrade);

        private void HandleFragmentCollected(UpgradeData upgrade)
        {
            if (upgrade == null || upgrade.SuspicionCost <= 0)
                return;
            Stats.Suspicion += upgrade.SuspicionCost;
            GameEvents.RaiseSuspicionChanged(Stats.Suspicion);
        }

        private void HandlePlayerDied()
        {
            if (ending)
                return;
            GamePause.LockPlayerInput(this);
            StartCoroutine(EndRun(RunResult.Died, deathScreenDelay));
        }

        private void HandleBossDefeated(GameObject boss)
        {
            Stats.BossesDefeated++;
            if (currentFloor != null)
                GameEvents.RaiseFloorCompleted(currentFloor);
            int level = currentFloor != null ? currentFloor.LevelNumber : 1;
            if (level >= finalLevel && !ending)
                StartCoroutine(EndRun(RunResult.Won, winDelay));
            // Later: load currentFloor.NextFloor here (#37).
        }

        private IEnumerator EndRun(RunResult result, float delay)
        {
            ending = true;
            Stats.Result = result;
            yield return new WaitForSecondsRealtime(delay);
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
