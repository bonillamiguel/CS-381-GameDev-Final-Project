using System.Collections;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Meta;
using Game.UI;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// Automated check of a build, only active when the game is started with -smoketest, e.g.
    ///   Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log
    /// It loads Level 1, makes the player invincible, walks through a combat room (kills each wave),
    /// picks an upgrade on the upgrade screen, jumps to the boss, pushes it into phase 2, kills it,
    /// and waits for the win. Every step is logged with "[Smoke]"; it quits with exit code 0 if every
    /// step passed and no errors or exceptions were logged, else 1. Does nothing in normal play.
    /// </summary>
    public class PlaytestSmokeTest : MonoBehaviour
    {
        private const string Flag = "-smoketest";
        private const string LevelScene = "Level1_Cyberjunk";

        private int errors;
        private int failures;
        private bool roomCleared;
        private bool upgradePicked;
        private RunResult? runResult;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == Flag))
                return;
            var go = new GameObject("[PlaytestSmokeTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytestSmokeTest>();
        }

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
            GameEvents.RoomEntered += r => Log($"RoomEntered {r.name}");
            GameEvents.RoomCleared += r => { roomCleared = true; Log($"RoomCleared {r.name}"); };
            GameEvents.UpgradePicked += u => { upgradePicked = true; Log($"UpgradePicked {u.DisplayName}"); };
            GameEvents.BossDefeated += b => Log("BossDefeated");
            GameEvents.FloorStarted += f => Log($"FloorStarted {f.DisplayName}");
            GameEvents.RunEnded += r => { runResult = r; Log($"RunEnded {r}"); };
        }

        private void OnDisable() => Application.logMessageReceived -= HandleLog;

        private void HandleLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors++;
        }

        private IEnumerator Start()
        {
            Log("start");
            yield return new WaitForSecondsRealtime(1f);
            SceneFlow.Load(LevelScene);
            yield return new WaitForSecondsRealtime(2f);

            var generator = FindAnyObjectByType<FloorGenerator>();
            Check(generator != null && generator.Rooms.Count >= 6, $"floor generated ({generator?.Rooms.Count} rooms)");
            Check(PlayerLocator.Player != null, "player spawned");
            if (generator == null || generator.Rooms.Count < 2 || PlayerLocator.Player == null)
            {
                Finish();
                yield break;
            }
            PlayerLocator.PlayerHealth.AddInvincibilityLock();

            // A combat room: go in, kill every wave.
            MovePlayerInto(generator.Rooms[1]);
            float deadline = Time.realtimeSinceStartup + 40f;
            while (!roomCleared && Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                int killed = KillAll<EnemyBase>();
                if (killed > 0)
                    Log($"killed {killed} enemies");
            }
            Check(roomCleared, "combat room cleared");

            // Upgrade screen.
            yield return new WaitForSecondsRealtime(1.5f);
            var screen = FindAnyObjectByType<UpgradeScreen>();
            Check(screen != null && screen.IsOpen, "upgrade screen opened");
            Check(Time.timeScale == 0f, "game paused while choosing");
            if (screen != null && screen.IsOpen)
                screen.Pick(0);
            Check(upgradePicked, "upgrade picked");
            Check(Time.timeScale == 1f, "game resumed");

            // Boss.
            Room bossRoom = generator.BossRoom;
            MovePlayerInto(bossRoom);
            yield return new WaitForSecondsRealtime(4f);
            var boss = FindAnyObjectByType<AdamSmashedBoss>();
            Check(boss != null, "boss spawned");
            if (boss != null)
            {
                var health = boss.GetComponent<Health>();
                health.TakeDamage(new DamageInfo(health.Max * 0.55f, Team.Player));
                yield return new WaitForSecondsRealtime(0.5f);
                Check(boss.InPhase2, "boss phase 2 at half HP");
                yield return new WaitForSecondsRealtime(4f); // let it use phase-2 attacks
                health.Kill();
            }
            deadline = Time.realtimeSinceStartup + 8f;
            while (runResult == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(runResult == RunResult.Won, "run ended as a win");
            Check(FindAnyObjectByType<RunEndScreen>() != null, "end screen present");
            Finish();
        }

        private void MovePlayerInto(Room room)
        {
            Vector2 target = room.transform.position;
            foreach (Door door in room.Doors)
                if (door != null && door.IsConnected)
                    target = door.EntryPoint.position;
            GameObject player = PlayerLocator.Player;
            if (player.TryGetComponent(out Rigidbody2D body))
                body.position = target;
            player.transform.position = target;
            Log($"moved player into {room.name}");
        }

        private static int KillAll<T>() where T : Component
        {
            int count = 0;
            foreach (T enemy in FindObjectsByType<T>())
            {
                if (enemy.TryGetComponent(out Health health) && !health.IsDead)
                {
                    health.Kill();
                    count++;
                }
            }
            return count;
        }

        private void Check(bool ok, string what)
        {
            if (!ok)
                failures++;
            Log($"{(ok ? "PASS" : "FAIL")} {what}");
        }

        private static void Log(string message) => Debug.Log($"[Smoke] {message}");

        private void Finish()
        {
            Log($"done: {failures} failed checks, {errors} errors/exceptions logged");
            Application.Quit(failures == 0 && errors == 0 ? 0 : 1);
        }
    }
}
