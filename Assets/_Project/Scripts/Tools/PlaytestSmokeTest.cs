using System.Collections;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Meta;
using Game.Player;
using Game.UI;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// Automated check of a build, only active when the game is started with -smoketest, e.g.
    ///   Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log
    /// It plays a whole run by itself: loads Level 1, and on every level makes the player invincible, walks
    /// through a combat room (kills each wave), picks an upgrade on the upgrade screen, jumps to the boss,
    /// pushes it into phase 2 and kills it. After Levels 1 and 2 it waits for the next level to load (and
    /// checks the upgrades carried over); after Level 3 it waits for the win.
    /// Every step is logged with "[Smoke]"; it quits with exit code 0 if every step passed and no errors or
    /// exceptions were logged, else 1. Does nothing in normal play.
    /// </summary>
    public class PlaytestSmokeTest : MonoBehaviour
    {
        private const string Flag = "-smoketest";
        private const string FirstLevelScene = "Level1_Cyberjunk";
        private const int LevelCount = 3;

        private int errors;
        private int failures;
        private bool roomCleared;
        private bool upgradePicked;
        private int bossCopiedCount = -1;
        private float vitalsFirst = -1f, vitalsLast = -1f;
        private bool vitalsRunning;
        private FloorData startedFloor;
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
            GameEvents.BossDefeated += b => Log($"BossDefeated {b.name}");
            GameEvents.FloorStarted += f => { startedFloor = f; Log($"FloorStarted {f.LevelNumber} {f.DisplayName}"); };
            GameEvents.FloorCompleted += f => Log($"FloorCompleted {f.DisplayName}");
            GameEvents.RunEnded += r => { runResult = r; Log($"RunEnded {r}"); };
            GameEvents.VitalsTimerChanged += (left, total, running) =>
            {
                if (running && vitalsFirst < 0f)
                {
                    vitalsFirst = left;
                    Log($"VitalsTimer started at {left:0.0}/{total:0} s");
                }
                if (running)
                    vitalsLast = left;
                vitalsRunning = running;
            };
            GameEvents.BossCopiedUpgrades += (b, copied) => { bossCopiedCount = copied.Count; Log($"BossCopiedUpgrades {copied.Count}"); };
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
            SceneFlow.Load(FirstLevelScene);

            for (int level = 1; level <= LevelCount; level++)
            {
                // Wait for this level's floor (the previous level's boss loads it).
                float deadline = Time.realtimeSinceStartup + 15f;
                while ((startedFloor == null || startedFloor.LevelNumber != level) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Check(startedFloor != null && startedFloor.LevelNumber == level, $"level {level} started");
                if (startedFloor == null || startedFloor.LevelNumber != level)
                    break;
                yield return new WaitForSecondsRealtime(1.5f);

                bool ok = false;
                yield return PlayLevel(level, result => ok = result);
                if (!ok)
                    break;
            }

            float end = Time.realtimeSinceStartup + 10f;
            while (runResult == null && Time.realtimeSinceStartup < end)
                yield return null;
            Check(runResult == RunResult.Won, "run ended as a win after the last boss");
            Check(FindAnyObjectByType<RunEndScreen>() != null, "end screen present");
            Check(RunStats.Current.BossesDefeated == LevelCount, $"{LevelCount} bosses defeated ({RunStats.Current.BossesDefeated})");
            Finish();
        }

        private IEnumerator PlayLevel(int level, System.Action<bool> done)
        {
            string tag = $"L{level}";
            var generator = FindAnyObjectByType<FloorGenerator>();
            Check(generator != null && generator.Rooms.Count >= 6, $"{tag} floor generated ({generator?.Rooms.Count} rooms)");
            Check(PlayerLocator.Player != null, $"{tag} player spawned");
            if (generator == null || generator.Rooms.Count < 2 || PlayerLocator.Player == null)
            {
                done(false);
                yield break;
            }
            PlayerLocator.PlayerHealth.AddInvincibilityLock();

            if (level == 2)
                yield return PickUpNoonveil(tag);
            if (level == 3)
            {
                var loadout = PlayerLocator.Player.GetComponent<PlayerLoadout>();
                Check(loadout != null && HasWeapon(loadout, "Noonveil"), $"{tag} Noonveil carried over from Level 2");
            }

            if (level > 1)
            {
                var holder = PlayerLocator.Player.GetComponent<PlayerStatsHolder>();
                Check(holder != null && holder.Stats.Modifiers.Count > 0 && RunStats.Current.Upgrades.Count >= level - 1,
                    $"{tag} upgrades carried over ({RunStats.Current.Upgrades.Count} upgrades, {holder?.Stats.Modifiers.Count} modifiers)");
            }

            // A combat room: go in, kill every wave.
            roomCleared = false;
            upgradePicked = false;
            MovePlayerInto(generator.Rooms[1]);
            float deadline = Time.realtimeSinceStartup + 40f;
            while (!roomCleared && Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                int killed = KillAll<EnemyBase>();
                if (killed > 0)
                    Log($"{tag} killed {killed} enemies");
            }
            Check(roomCleared, $"{tag} combat room cleared");

            // Upgrade screen.
            yield return new WaitForSecondsRealtime(1.5f);
            var screen = FindAnyObjectByType<UpgradeScreen>();
            Check(screen != null && screen.IsOpen, $"{tag} upgrade screen opened");
            Check(Time.timeScale == 0f, $"{tag} game paused while choosing");
            if (screen != null && screen.IsOpen)
                screen.Pick(0);
            Check(upgradePicked, $"{tag} upgrade picked");
            Check(Time.timeScale == 1f, $"{tag} game resumed");

            // Boss.
            MovePlayerInto(generator.BossRoom);
            yield return new WaitForSecondsRealtime(4f);
            EnemyBase boss = FindBoss();
            Check(boss != null, $"{tag} boss spawned ({(boss != null ? boss.name : "none")})");
            if (boss == null)
            {
                done(false);
                yield break;
            }

            var health = boss.GetComponent<Health>();
            var phased = boss as IPhasedBoss;
            float threshold = phased != null ? phased.Phase2Threshold : 0.5f;
            health.TakeDamage(new DamageInfo(health.Max * (1f - threshold + 0.05f), Team.Player));
            yield return new WaitForSecondsRealtime(0.5f);
            Check(phased == null || phased.InPhase2, $"{tag} boss phase 2 below {threshold:P0} HP");
            if (boss is AssistBoss)
            {
                Check(bossCopiedCount >= 1, $"{tag} ASSIST copied the player's upgrades ({bossCopiedCount})");
                Check(vitalsRunning && vitalsFirst > 0f && vitalsLast < vitalsFirst,
                    $"{tag} vitals timer running and counting down ({vitalsFirst:0.0} -> {vitalsLast:0.0})");
            }
            yield return new WaitForSecondsRealtime(5f); // let it use phase-2 attacks
            health.Kill();
            if (boss is AssistBoss)
            {
                yield return null;
                Check(!vitalsRunning, $"{tag} vitals timer stopped when ASSIST died");
            }
            done(true);
        }

        /// <summary>Walks onto the Noonveil pickup in the Level 2 start room, then swings it and fires its wave.</summary>
        private IEnumerator PickUpNoonveil(string tag)
        {
            var pickup = FindAnyObjectByType<WeaponPickup>();
            Check(pickup != null, $"{tag} Noonveil pickup in the start room");
            if (pickup == null)
                yield break;
            GameObject player = PlayerLocator.Player;
            if (player.TryGetComponent(out Rigidbody2D body))
                body.position = pickup.transform.position;
            player.transform.position = pickup.transform.position;
            yield return new WaitForSecondsRealtime(0.5f);

            var loadout = player.GetComponent<PlayerLoadout>();
            Check(loadout != null && loadout.CurrentWeapon != null && loadout.CurrentWeapon.DisplayName == "Noonveil",
                $"{tag} Noonveil picked up and in hand ({loadout?.Weapons.Count} weapons)");
            var melee = player.GetComponent<PlayerMelee>();
            if (melee != null && melee.enabled)
                melee.Swing();
            var special = player.GetComponent<PlayerSpecial>();
            Check(special != null && special.TryUse(), $"{tag} Transient Noonlight fired");
            yield return new WaitForSecondsRealtime(0.5f);
            loadout?.Equip(0); // back to the Debugger
        }

        private static bool HasWeapon(PlayerLoadout loadout, string displayName)
        {
            foreach (WeaponData w in loadout.Weapons)
                if (w != null && w.DisplayName == displayName)
                    return true;
            return false;
        }

        private static EnemyBase FindBoss()
        {
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
                if (enemy.Data != null && enemy.Data.Role == EnemyRole.Boss && enemy.TryGetComponent(out Health h) && !h.IsDead)
                    return enemy;
            return null;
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
