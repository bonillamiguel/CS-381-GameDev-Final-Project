using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Audio;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Meta;
using Game.Player;
using Game.UI;
using Game.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tools
{
    /// <summary>
    /// Automated check of a build, only active when the game is started with -smoketest, e.g.
    ///   Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log
    /// First, on the title screen, the Java checks (JavaSmokeChecks: hello world, compile error, timeout + kill; Three
    /// Sum from the scene's ProblemCatalog: a correct solution passes, a wrong one fails, compile error lines).
    /// Level 1 also checks the Java editor screen and the dialogue box (typewriter, skip, advance, events, pause).
    /// Then it plays a whole run by itself: loads Level 1, and on every level makes the player invincible, walks
    /// through a combat room (kills each wave), picks an upgrade on the upgrade screen, jumps to the boss,
    /// pushes it into phase 2 and kills it. After Levels 1 and 2 it waits for the next level to load (and
    /// checks the upgrades carried over); after Level 3 it waits for the win. In Level 1 it also takes every
    /// upgrade in the pool and checks the special effects (bleed, heal on crit, chain, slow motion, hiding,
    /// flask, homing); in Level 2 it picks up Noonveil and uses it; in Level 3 it checks ASSIST's copy and the
    /// vitals timer.
    /// Playtest fixes (Level 1): a melee swing doesn't hit through a wall (and does without it), hitting one tank's
    /// shield doesn't flash or hurt a second tank, the Debugger fires at the same real-time rate during
    /// Sandwichvistan's slow motion as normally (and its bullets keep full speed), and the HUD gets cooldown
    /// updates (PlayerAbilityChanged) for the special, reload, flask and dash upgrades.
    /// Every level: every room is walkable with the player's collider (RoomReachability: each door, entry point and
    /// spawn reachable from each door) and every HUD text has a dark backing. Level 1: stacking rules (no unique or
    /// maxed upgrade is offered or can be applied again, stackable ones keep stacking) and the cards' owned line.
    /// Build screen (Level 1): opens (paused) with the weapons, upgrades and stats, won't open over the upgrade screen,
    /// closes (resumed); the HUD lists the weapons carried. Upgrade pool (Level 3): with 2 upgrades left an offer shows
    /// 2 cards; with none left it shows the fallback card, which heals to full.
    /// With -smokeshots &lt;folder&gt; (and without -batchmode/-nographics, so there is a screen) it also saves screenshots
    /// of the screens it opens, for checking layouts by eye.
    /// Every step is logged with "[Smoke]"; it quits with exit code 0 if every step passed and no errors or
    /// exceptions were logged, else 1. Does nothing in normal play.
    /// </summary>
    public class PlaytestSmokeTest : MonoBehaviour
    {
        private const string Flag = "-smoketest";
        private const string ShotsFlag = "-smokeshots";
        private const string FirstLevelScene = "Level1_Cyberjunk";
        private const int LevelCount = 3;

        private int errors;
        private int failures;
        private bool roomCleared;
        private bool upgradePicked;
        // Difficulty stats (#35): enemies killed and their max HP since the player entered the level's combat room.
        private int roomKills;
        private float roomKillHp;
        private int bossCopiedCount = -1;
        private float vitalsFirst = -1f, vitalsLast = -1f;
        private bool vitalsRunning;
        private FloorData startedFloor;
        private RunResult? runResult;
        private readonly HashSet<string> abilitiesSeen = new HashSet<string>();
        private DialogueData dialogueStarted, dialogueEnded;
        private readonly List<string> dialoguesSeen = new List<string>();
        private readonly HashSet<AudioClip> clipsPlayed = new HashSet<AudioClip>();
        private AudioManager audioManager;
        /// <summary>Story dialogue (opening, hub lines, boss intros) is clicked through so the run never waits on it.</summary>
        private bool autoAdvanceDialogue = true;
        private MetaSmokeFlow meta;
        private FloorSmokeChecks floors;
        private HeatSmokeChecks heatChecks;
        private RoomVarietySmokeChecks roomChecks;
        private GamepadSmokeChecks gamepad;
        private ProblemSnapshot problemSnapshot;

        /// <summary>Every field of a CodingProblem as text, to prove nothing wrote into the asset during the run.</summary>
        private sealed class ProblemSnapshot
        {
            public string StarterCode;
            public string Fingerprint;

            public static ProblemSnapshot Of(Game.LeetGrind.CodingProblem p)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append(p.Id).Append('\u0001').Append(p.Title).Append('\u0001').Append(p.Description).Append('\u0001')
                  .Append(p.StarterCode).Append('\u0001').Append(p.Harness).Append('\u0001').Append(p.ReferenceSolution);
                foreach (Game.LeetGrind.ProblemTest t in p.ExampleTests)
                    sb.Append('\u0002').Append(t.name).Append('\u0001').Append(t.input).Append('\u0001').Append(t.expected);
                foreach (Game.LeetGrind.ProblemTest t in p.HiddenTests)
                    sb.Append('\u0003').Append(t.name).Append('\u0001').Append(t.input).Append('\u0001').Append(t.expected);
                return new ProblemSnapshot { StarterCode = p.StarterCode, Fingerprint = sb.ToString() };
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == Flag))
                return;
            // S8 build 2: the player setting is off (a minimized game pauses), but the smoke run must not stop when its
            // window is minimized or loses focus. Only with -smoketest; normal play keeps pausing in the background.
            Application.runInBackground = true;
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
            GameEvents.EnemyKilled += (enemy, data) =>
            {
                roomKills++;
                if (enemy != null && enemy.TryGetComponent(out Health h))
                    roomKillHp += h.Max;
            };
            GameEvents.FloorStarted += f =>
            {
                startedFloor = f;
                Log($"FloorStarted {f.LevelNumber} {f.DisplayName}");
                if (f != null && !f.IsBossFloor && !balanceFloors.Contains(f))
                    balanceFloors.Add(f); // S12 fix 6: the room floors the balance sim counts picks on
            };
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
            GameEvents.PlayerAbilityChanged += s => { if (s.Visible) abilitiesSeen.Add(s.Id); };
            GameEvents.DialogueStarted += d => { dialogueStarted = d; dialoguesSeen.Add(d != null ? d.Id : ""); Log($"DialogueStarted {d?.name}"); };
            GameEvents.DialogueEnded += d => { dialogueEnded = d; Log($"DialogueEnded {d?.name}"); };
        }

        private void OnDisable() => Application.logMessageReceived -= HandleLog;

        /// <summary>
        /// A dialogue (by id) that auto-advance leaves open, so a screenshot can be taken of it (S8: the 6:00 AM card and
        /// the epilogue morning pass before the scene has faded in). Cleared by whoever set it.
        /// </summary>
        public static string HoldDialogueId;

        private void Update()
        {
            if (!autoAdvanceDialogue)
                return;
            var runner = FindAnyObjectByType<Game.Story.DialogueRunner>();
            if (runner != null && runner.IsPlaying && (HoldDialogueId == null || runner.Current == null || runner.Current.Id != HoldDialogueId))
                runner.Advance();
        }

        private void HandleLog(string message, string stack, LogType type)
        {
            watchdog?.Saw(message); // S17: [Smoke] lines are progress
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors++;
        }

        private PauseWatchSmokeChecks pauseWatch;
        /// <summary>S17: fails and recovers (then ends the run) when no [Smoke] line comes for a minute (SmokeWatchdog).</summary>
        private SmokeWatchdog watchdog;
        /// <summary>S17: what the run is doing, for the watchdog's message.</summary>
        private string currentStep = "start";

        private IEnumerator Start()
        {
            Log("start");
            StorySmokeChecks.StartRecording(); // every line and card as it comes on screen (script v2 checks)
            pauseWatch = new PauseWatchSmokeChecks(Check, Log); // the game is never left paused with nothing on screen
            StartCoroutine(pauseWatch.Run());
            watchdog = new SmokeWatchdog(Check, () => currentStep, GiveUp); // S17: a stuck step fails instead of hanging the run
            StartCoroutine(watchdog.Run());
            Check(Application.runInBackground, "the smoke run keeps going when its window is minimized or unfocused (runInBackground)");
            Check(!LaunchFlags.UnlockAll || LaunchFlags.Has(LaunchFlags.UnlockAllFlag),
                $"{LaunchFlags.UnlockAllFlag} is only on when the build was started with it ({LaunchFlags.UnlockAll})");
            yield return new WaitForSecondsRealtime(1f);
            if (LaunchFlags.UnlockAll)
            {
                // -smoketest -unlockAll: only the unlock checks (the full flow expects locked levels).
                yield return new MetaSmokeFlow(Check, Log, dialoguesSeen).UnlockAll();
                Finish();
                yield break;
            }
            currentStep = "title screen: Java, Python, C++ and LeetGrind checks";
            yield return JavaSmokeChecks.Run(Check, Log); // on the title screen, before the run
            var catalog = FindAnyObjectByType<Game.LeetGrind.ProblemCatalog>();
            Game.LeetGrind.CodingProblem threeSum = catalog != null ? catalog.Find(JavaSmokeChecks.ThreeSumId) : null;
            if (threeSum != null)
                problemSnapshot = ProblemSnapshot.Of(threeSum); // compared at the end: nothing may write into the asset
            yield return JavaSmokeChecks.RunThreeSum(threeSum, Check, Log);
            yield return PythonSmokeChecks.Run(catalog != null ? catalog.Find("two-sum") : null, Check, Log); // stretch #8
            yield return CppSmokeChecks.Run(catalog != null ? catalog.Find("two-sum") : null, Check, Log); // stretch #11
            yield return new LeetGrindSmokeChecks(Check, Log).Catalog(catalog); // stretch #7/#8: every problem, every language
            gamepad = new GamepadSmokeChecks(Check, Log);
            yield return gamepad.Title(); // stretch #10: a virtual gamepad on the title screen

            heatChecks = new HeatSmokeChecks(Check, Log);
            roomChecks = new RoomVarietySmokeChecks(Check, Log);

            // Meta flow: new game -> every opening branch -> first morning at work -> first evening (Hub) -> a run that dies
            // -> work day -> Hub (credits kept) -> shop -> a quit run -> work day (Core line) -> a skipped work day.
            currentStep = "meta flow: new game, opening, death run, shop, quit run, Hub";
            meta = new MetaSmokeFlow(Check, Log, dialoguesSeen);
            yield return meta.NewGameAndOpening();
            yield return meta.DeathRun(ClearOneRoom, gamepad); // S22: the first-run controls card, with the gamepad too
            yield return meta.BuyUpgrade();
            yield return gamepad.CheckDeskHint(MetaSmokeFlow.DeskHint); // S22: the Hub's desk line reads [Y] / [E]
            yield return meta.QuitToHubRun();
            meta.CheckDeskHint("hub, after the desk was opened", expectShown: false); // S22
            yield return heatChecks.Hub(meta.Hub); // stretch #9: two Heat modifiers on for Level 1's first floor
            yield return gamepad.Hub(meta.Hub); // stretch #10: the desk, archive.index and the code editor with a gamepad

            // The full run, from the desk.
            startedFloor = null;
            runResult = null;
            var hub = meta.Hub;
            Check(hub != null, "hub: start the full run from the desk");
            if (hub != null)
                hub.UseDesk();

            floors = new FloorSmokeChecks(Check, Log, dialoguesSeen);
            for (int level = 1; level <= LevelCount; level++)
            {
                // Each level is three floors: two room floors (left through their exit), then the boss floor.
                // Floor 1: wait for it (the previous level's boss loads it), then the full set of checks, ending at the exit.
                bool ok = false;
                currentStep = $"L{level}-1: waiting for the floor";
                yield return WaitForFloor(level, 1, result => ok = result);
                if (!ok)
                    break;
                yield return new WaitForSecondsRealtime(1.5f);
                currentStep = $"L{level}-1: floor checks";
                yield return PlayLevel(level, result => ok = result);
                if (!ok)
                    break;

                // Floor 2: the run carries on in the same scene, the room count carries on from floor 1.
                currentStep = $"L{level}-2: second floor";
                yield return WaitForFloor(level, 2, result => ok = result);
                if (!ok)
                    break;
                yield return new WaitForSecondsRealtime(1.5f);
                yield return new LookSmokeChecks(Check, Log).Dressing($"L{level}-2", level, 2, FindAnyObjectByType<FloorGenerator>()); // S8 item 9
                var elden2 = new EldenSmokeChecks(Check, Log, dialoguesSeen); // S8 item 4
                if (level == 2)
                    yield return elden2.MelindaFloorLine("L2-2", 2);
                yield return new StorySmokeChecks(Check, Log).ReadNote($"L{level}-2", FindAnyObjectByType<FloorGenerator>());
                if (level == 2)
                    yield return elden2.FixedMessagesCastle("L2-2", FindAnyObjectByType<FloorGenerator>());
                var second = FindAnyObjectByType<FloorGenerator>();
                yield return floors.SecondFloor($"L{level}-2", second, MovePlayerInto, result => ok = result);
                if (level == 2)
                    elden2.ItWasRight("L2-2", second);
                if (!ok)
                    break;

                // Floor 3: the antechamber, then the boss.
                currentStep = $"L{level}-3: boss floor";
                yield return WaitForFloor(level, 3, result => ok = result);
                if (!ok)
                    break;
                yield return new WaitForSecondsRealtime(1.5f);
                yield return PlayBossFloor(level, result => ok = result);
                if (!ok)
                    break;
            }

            currentStep = "after the run: victory screen, summaries, ending, level select";
            float end = Time.realtimeSinceStartup + 10f;
            while (runResult == null && Time.realtimeSinceStartup < end)
                yield return null;
            Check(runResult == RunResult.Won, "run ended as a win after the last boss");
            new LookSmokeChecks(Check, Log).Feel("full run"); // S8 item 11
            new LookSmokeChecks(Check, Log).Rewards("full run"); // look pass 3 item 8
            new LookSmokeChecks(Check, Log).SpeakerColors("full run"); // S8 item 12
            var endScreen = FindAnyObjectByType<RunEndScreen>();
            Check(endScreen != null && endScreen.IsShown, "end screen present");
            string winStats = endScreen != null ? endScreen.ShownStats : "";
            Check(winStats.Contains("tier"), "victory screen shows the suspicion tier");
            CheckStatsFit(endScreen, winStats);
            Check(RunStats.Current.DamageDealt > 0f && winStats.Contains("damage_dealt") && winStats.Contains("credits_earned") &&
                  !winStats.Contains("killed_by"), $"victory screen stats (damage dealt {RunStats.Current.DamageDealt:0}, no killed_by)");
            Check(RunStats.Current.BossesDefeated == LevelCount, $"{LevelCount} bosses defeated ({RunStats.Current.BossesDefeated})");
            CheckDifficultyCurve();
            CheckStandingStill();
            CheckStackLimits();
            foreach (string row in balanceRows)
                Log($"BALANCE summary {row}");
            Check(RunStats.Current.FloorsCleared == LevelCount * 2,
                $"{LevelCount * 2} room floors left through their exit ({RunStats.Current.FloorsCleared})");
            yield return MetaSmokeFlow.WaitFor(() => dialoguesSeen.Contains("floor-3-3-outro"), 5f);
            Check(dialoguesSeen.Contains("floor-3-3-outro"), "the beat after ASSIST plays before the victory screen");
            var core = FindAnyObjectByType<Game.Story.CoreSequence>();
            yield return MetaSmokeFlow.WaitFor(() => core != null && core.UploadDone, 6f);
            Check(core != null && core.HumStopped && core.UploadShown && core.UploadDone,
                $"after ASSIST: the hum stops, the debug port opens and his frog game uploads (hum stopped {core?.HumStopped}, " +
                $"upload {core?.UploadShown}/{core?.UploadDone})");
            yield return Screenshot("core_debug_port");
            CheckProblemAfterRun();
            new StorySmokeChecks(Check, Log).NoRealNames("run");
            new BestiarySmokeChecks(Check, Log).AfterRun();
            yield return CheckDraftsClearOnNewGame();

            // Ending: the victory screen continues to it, then the Title.
            yield return meta.Ending();

            // Level select: the bosses beaten unlocked Levels 2 and 3.
            yield return meta.LevelSelect();
            Finish();
        }

        /// <summary>
        /// The forced Core's first floor: the hijack (the screen tore and the music cut out until the card), "logout
        /// disabled", the music back, and quit_to_hub() disabled.
        /// </summary>
        private IEnumerator CoreHijack(string tag)
        {
            var core = FindAnyObjectByType<Game.Story.CoreSequence>();
            yield return MetaSmokeFlow.WaitFor(() => dialoguesSeen.Contains("level-3-intro") && core != null && !core.Tearing, 10f);
            bool logout = Game.Tools.StorySmokeChecks.Shown.Exists(l => l.Id == "level-3-intro" && l.System && l.Text == "logout disabled.");
            bool redirected = Game.Tools.StorySmokeChecks.Shown.Exists(l => l.Id == "level-3-intro" && l.System && l.Text.Contains("/core"));
            Check(core != null && core.TearShown && core.MusicCut && !core.Tearing && logout && redirected,
                $"{tag} the hijack: the screen tore and the music cut out, session redirected to /core, logout disabled " +
                $"(tear {core?.TearShown}, cut {core?.MusicCut})");
            var audio = FindAnyObjectByType<AudioManager>();
            Check(audio != null && audio.MusicPlaying, $"{tag} after the hijack's card the Core's hum is back");
            yield return meta.CoreLogoutDisabled(tag);
        }

        /// <summary>Waits for the given floor of the given level to start (the previous floor's exit or boss loads it).</summary>
        private IEnumerator WaitForFloor(int level, int floorNumber, System.Action<bool> done)
        {
            float deadline = Time.realtimeSinceStartup + 30f; // the outro beat plays first
            while ((startedFloor == null || startedFloor.LevelNumber != level || startedFloor.FloorNumber != floorNumber) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            bool ok = startedFloor != null && startedFloor.LevelNumber == level && startedFloor.FloorNumber == floorNumber;
            Check(ok, $"level {level} floor {floorNumber} started ({startedFloor?.DisplayName} {startedFloor?.FloorNumber} {startedFloor?.FloorName})");
            done(ok);
        }

        private IEnumerator PlayLevel(int level, System.Action<bool> done)
        {
            string tag = $"L{level}";
            var generator = FindAnyObjectByType<FloorGenerator>();
            Check(generator != null && generator.Rooms.Count >= 4, $"{tag} floor generated ({generator?.Rooms.Count} rooms)");
            Check(PlayerLocator.Player != null, $"{tag} player spawned");
            if (generator == null || generator.Rooms.Count < 2 || PlayerLocator.Player == null)
            {
                done(false);
                yield break;
            }
            PlayerLocator.PlayerHealth.AddInvincibilityLock();
            StartAudioChecks(tag, generator);
            if (level == 1)
            {
                meta?.CheckPermanentUpgradeApplied();
                meta?.CheckNoTutorial();
            }
            floors.FirstFloor(tag, generator);
            new LookSmokeChecks(Check, Log).Lighting(tag, level, generator); // S8 item 8
            if (level == 1)
                heatChecks.PlayerFilter(tag);
            var story = new StorySmokeChecks(Check, Log);
            story.AreaStory(tag, generator.Floor);
            if (level == 1)
            {
                yield return MetaSmokeFlow.WaitFor(() => StorySmokeChecks.Shown.Exists(l => l.Id == "floor-1-1-intro" && !l.Card), 8f);
                story.Cards(tag);
            }
            else if (level == 2)
            {
                story.SystemText("L1-3");
            }
            if (level == 3)
                yield return CoreHijack(tag);
            yield return story.GroundMessagesOnFloor(tag, generator); // Level 2: read one with E
            if (level == 2)
            {
                var elden = new EldenSmokeChecks(Check, Log, dialoguesSeen); // S8 item 4
                yield return elden.FirstMessage(tag);
                yield return elden.Melinda(tag, generator);
            }
            yield return story.ReadNote(tag, generator);
            new BestiarySmokeChecks(Check, Log).LevelCovered(tag, generator.Floor); // stretch #6
            CheckRoomsWalkable(tag, generator);
            yield return new LookSmokeChecks(Check, Log).Dressing($"{tag}-1", level, 1, generator); // S8 item 9
            CheckDoorIconsAndMinimap(tag, generator, before: level == 1); // later levels: the map taken in Level 1 carries over
            CheckLevelArt(tag, generator);
            if (level == 1)
                yield return TestMinimapFade(tag);
            if (level <= 2)
                yield return TestFragmentRoom(tag, generator, pick: level == 1); // Level 2: the empty-pool fallback
            CheckHudBacking(tag);
            CheckEnemyMix(tag);
            yield return new EnemyRosterSmokeChecks(Check, Log).Run(tag, generator.Floor); // stretch #5: each area's own enemies
            // #129: every enemy type reaches the player from behind walls in every room template of the level.
            yield return new PathingSmokeChecks(Check, Log).Run(tag, generator.Floor);
            if (level == 1)
            {
                yield return TestJavaEditor(tag);
                yield return TestDialogue(tag);
                yield return gamepad.Play(tag); // stretch #10
            }

            if (level > 1)
            {
                string intro = $"level-{level}-intro";
                yield return MetaSmokeFlow.WaitFor(() => dialoguesSeen.Contains(intro), 5f);
                Check(dialoguesSeen.Contains(intro), $"{tag} ASSIST's level intro `{intro}` played");
            }
            if (level == 2)
            {
                yield return PickUpNoonveil(tag);
                yield return TestHeldWeapons(tag);
            }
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

            if (level == 1)
            {
                yield return TestMeleeThroughWall(tag, generator.Rooms[0]);
                yield return TestTankShields(tag, generator.Rooms[0]);
            }

            if (level == 1)
                yield return roomChecks.Shop(tag, generator, MovePlayerInto, gamepad); // stretch #9, before the upgrades run out

            // A combat room: go in, kill every wave.
            roomCleared = false;
            upgradePicked = false;
            roomKills = 0;
            roomKillHp = 0f;
            MovePlayerInto(generator.Rooms[1]);
            if (level == 1)
            {
                yield return TestUpgradeEffects(tag);
                CheckDoorIconsAndMinimap(tag, generator, before: false);
            }
            yield return MetaSmokeFlow.WaitFor(() => LiveEnemies().Count >= 2, 6f);
            yield return new WaitForSecondsRealtime(0.8f); // let a telegraph or two start
            CheckEnemyArt(tag);
            yield return new LookSmokeChecks(Check, Log).Characters(tag); // look pass 3 item 5
            if (level == 1)
                heatChecks.EnemyHealth(tag);
            yield return MeasurePressure($"{tag} combat room 1, first wave", damage => liveStandingStill[level] = damage);
            CheckMixApplied(tag, level);
            yield return FireAndCheckShots(tag);
            yield return Screenshot($"level{level}_combat");
            float deadline = Time.realtimeSinceStartup + 40f;
            int coinBursts = Game.Art.RewardEffects.CoinBursts;
            while (!roomCleared && Time.realtimeSinceStartup < deadline)
            {
                yield return MetaSmokeFlow.WaitFor(() => roomCleared, 1.5f); // back as soon as it clears (the coins fly)
                if (roomCleared)
                    break;
                int killed = KillAll<EnemyBase>();
                if (killed > 0)
                    Log($"{tag} killed {killed} enemies");
            }
            Check(roomCleared, $"{tag} combat room cleared");
            if (roomCleared)
            {
                // Look pass 3 item 8: the credits for the room fly in as coins, "+N" over his head. The shot is taken before
                // the upgrade screen opens over it (0.6 s after the clear).
                yield return new WaitForSecondsRealtime(0.35f);
                Check(Game.Art.RewardEffects.CoinBursts > coinBursts && Game.Art.RewardEffects.LastPopup > 0,
                    $"{tag} rewards: credits burst out as coins with a +{Game.Art.RewardEffects.LastPopup} popup");
                if (level == 1)
                    yield return Screenshot($"level{level}_credits");
            }
            if (level == 1)
                heatChecks.Paid(tag);
            Log($"DIFFICULTY {tag} combat room 1, all waves: {roomKills} enemies, {roomKillHp:0} HP in total");

            // Upgrade screen. S10: its cards pop in on unscaled time (the screen pauses the game); a second after it opens
            // they must be at full size and take a click.
            UpgradeScreen screen = null;
            yield return MetaSmokeFlow.WaitFor(() => (screen = FindAnyObjectByType<UpgradeScreen>()) != null && screen.IsOpen, 3f);
            if (screen != null && screen.IsOpen)
            {
                yield return new WaitForSecondsRealtime(1f);
                new LookSmokeChecks(Check, Log).UpgradeCards(tag, screen);
                if (level == 1)
                    yield return Screenshot($"level{level}_upgrades");
            }
            Check(screen != null && screen.IsOpen, $"{tag} upgrade screen opened");
            Check(Time.timeScale == 0f, $"{tag} game paused while choosing");
            if (level == 1 && screen != null && screen.IsOpen)
            {
                CheckOwnedOnCards(tag);
                var build = FindAnyObjectByType<BuildScreen>();
                Check(build != null && !build.Open() && !build.IsOpen, $"{tag} build screen doesn't open over the upgrade screen");
            }
            if (level == 1 && screen != null && screen.IsOpen)
            {
                // Stretch #10: the card picked with a gamepad (the first card is selected; A submits it).
                gamepad.Plug();
                yield return gamepad.Submit();
                gamepad.Unplug();
                gamepad.UiCheck(upgradePicked && !screen.IsOpen, $"{tag} gamepad: A picks the selected upgrade card");
            }
            if (screen != null && screen.IsOpen)
                screen.Pick(0);
            Check(upgradePicked, $"{tag} upgrade picked");
            Check(Time.timeScale == 1f, $"{tag} game resumed");
            yield return ReferencePressure(tag, level, generator.Rooms[1]); // S13: room 1 is clear now
            if (level == 1)
            {
                yield return CheckBuildScreen(tag);
                yield return meta.PauseMenuChecks();
            }
            if (level == 3)
                yield return TestPoolRunsOut(tag);
            if (level == 2)
                TestElites(tag);
            if (level == 1)
            {
                yield return TestSlowMotionFireRate(tag);
                foreach (string id in new[] { PlayerAbilityStatus.SpecialId, PlayerAbilityStatus.ReloadId, "flask",
                                              "sandwichvistan", "bloodhoundsShuffle" })
                    Check(abilitiesSeen.Contains(id), $"{tag} HUD got cooldown updates for '{id}'");
            }

            if (level == 1)
            {
                yield return roomChecks.Elite(tag, generator, MovePlayerInto, () => KillAll<EnemyBase>()); // stretch #9
                heatChecks.AllOff(tag);
            }

            // Floor 1 ends at its exit: the next floor of this level loads.
            bool exited = false;
            new BestiarySmokeChecks(Check, Log).UnlockedAfterLevel(tag, level);
            yield return floors.TakeExit(tag, generator, MovePlayerInto, result => exited = result);
            done(exited);
        }

        /// <summary>The level's boss floor: the antechamber, then the boss (phase 2, then dead), then its outro beat.</summary>
        private IEnumerator PlayBossFloor(int level, System.Action<bool> done)
        {
            string tag = $"L{level}";
            var generator = FindAnyObjectByType<FloorGenerator>();
            if (generator == null || PlayerLocator.Player == null)
            {
                Check(false, $"{tag} boss floor generated with a player");
                done(false);
                yield break;
            }
            PlayerLocator.PlayerHealth.AddInvincibilityLock();
            // The scene reloaded for this floor: listen to its AudioManager too (what floor 1 played still counts).
            audioManager = FindAnyObjectByType<AudioManager>();
            if (audioManager != null)
                audioManager.Played += clip => clipsPlayed.Add(clip);
            floors.BossFloor(tag, generator);
            var elden = new EldenSmokeChecks(Check, Log, dialoguesSeen); // S8 item 4
            if (level == 2)
            {
                yield return elden.MelindaFloorLine($"{tag}-3", 3);
                elden.BossDoorMessage($"{tag}-3", generator);
            }
            yield return new StorySmokeChecks(Check, Log).ReadNote($"{tag}-3", generator);
            yield return new LookSmokeChecks(Check, Log).Dressing($"{tag}-3", level, 3, generator); // S8 item 9
            if (generator.BossRoom == null)
            {
                done(false);
                yield break;
            }

            // Boss.
            MovePlayerInto(generator.BossRoom);
            yield return new WaitForSecondsRealtime(4f);
            EnemyBase boss = FindBoss();
            Check(boss != null, $"{tag} boss spawned ({(boss != null ? boss.name : "none")})");
            string bossIntro = level == 1 ? "boss-adam" : level == 2 ? "boss-godrick" : "boss-assist";
            Check(dialoguesSeen.Contains(bossIntro), $"{tag} ASSIST's boss intro `{bossIntro}` played on entering the boss room");
            if (boss == null)
            {
                done(false);
                yield break;
            }
            CheckEnemyArt(tag);
            new LookSmokeChecks(Check, Log).Boss(tag, boss.gameObject, 1); // look pass 3 item 6
            yield return BossScreenshot(tag, $"level{level}_boss", boss);
            // S21: his hit damage as the build left it (confirms migrations such as Godrick 20 -> 23).
            Log($"{tag} boss hit damage: {boss.Data.DisplayName} {boss.Data.AttackDamage:0.#} per hit (data asset), " +
                $"damage multiplier x{boss.DamageMultiplier:0.##}");
            float phase1Damage = 0f;
            yield return MeasureBossPressure($"{tag} boss phase 1", d => phase1Damage = d);
            CheckBossThreat(tag, level, 1, phase1Damage, boss);
            yield return CheckLoseTrack(tag, boss);
            RunBalanceSim(tag, level, boss);

            var health = boss.GetComponent<Health>();
            var phased = boss as IPhasedBoss;
            // The Core: a fragment was taken in Level 1, so ASSIST's copy of it won't run.
            string phase2Line = level == 1 ? "boss-adam-phase2" : level == 2 ? "boss-godrick-phase2" :
                RunStats.Current.FragmentsCollected > 0 ? "boss-assist-phase2-fragment" : "boss-assist-phase2";
            yield return PhaseGateChecks(tag, health, phased, phase2Line);
            if (boss is AssistBoss assistBoss)
                Check(SuspicionTracker.CurrentTier >= 1 && assistBoss.ExtraPatterns == SuspicionTracker.CurrentTier,
                    $"{tag} ASSIST has one extra attack pattern per suspicion tier ({assistBoss.ExtraPatterns} at tier {SuspicionTracker.CurrentTier})");
            if (boss is AssistBoss)
            {
                Check(bossCopiedCount >= 1, $"{tag} ASSIST copied the player's upgrades ({bossCopiedCount})");
                Check(vitalsRunning && vitalsFirst > 0f && vitalsLast < vitalsFirst,
                    $"{tag} vitals timer running and counting down ({vitalsFirst:0.0} -> {vitalsLast:0.0})");
                yield return CheckVitalsRealTime(tag);
                CheckAssistCopies(tag, (AssistBoss)boss, health);
            }
            int beatsBefore = audioManager != null ? audioManager.HeartbeatsPlayed : 0;
            yield return new WaitForSecondsRealtime(0.8f); // the phase-2 piece has popped on
            new LookSmokeChecks(Check, Log).Boss(tag, boss.gameObject, 2);
            yield return BossScreenshot(tag, $"level{level}_boss_phase2", boss);
            yield return new WaitForSecondsRealtime(4.2f); // let it use phase-2 attacks
            new LookSmokeChecks(Check, Log).Boss(tag, boss.gameObject, 3);
            if (boss is AssistBoss && audioManager != null)
                CheckHeartbeat(tag, audioManager.HeartbeatsPlayed - beatsBefore);
            float phase2Damage = 0f;
            yield return MeasureBossPressure($"{tag} boss phase 2", d => phase2Damage = d);
            CheckBossThreat(tag, level, 2, phase2Damage, boss);
            if (boss is AssistBoss copier)
            {
                yield return CheckAssistIgnoresSlow(tag, copier);
                yield return AssistBehaviourChecks(tag, copier);
                CoreShotOutlines(tag);
            }
            health.Kill();
            if (boss is AssistBoss)
            {
                yield return null;
                Check(!vitalsRunning, $"{tag} vitals timer stopped when ASSIST died");
                Check(audioManager == null || !audioManager.HeartbeatActive, $"{tag} the heartbeat stopped when ASSIST died");
            }
            yield return null;
            CheckAudioPlayed(tag, level);
            // Godrick's outro has Melinda's line when he allowed her this run (the smoke test does).
            string outro = $"floor-{level}-3-outro" + (level == 2 ? "-melinda" : "");
            if (level < LevelCount)
            {
                yield return MetaSmokeFlow.WaitFor(() => dialoguesSeen.Contains(outro), 8f);
                Check(dialoguesSeen.Contains(outro), $"{tag} the beat after the boss (`{outro}`) plays before the next level");
            }
            done(true);
        }

        /// <summary>S20: world units kept clear around the boss and the player in a boss screenshot (the HUD's bars too).</summary>
        private const float BossShotMargin = 2f;

        /// <summary>
        /// S20 (S19's phase-2 shots cut Godrick off at the right edge and ASSIST at the top): a boss screenshot frames the
        /// boss and the player together. The camera stops following and centres on both; only if they don't fit in the
        /// pixel-perfect view does it zoom out (pixel-perfect off for that one shot). Checks both are fully in view, then
        /// puts the camera back on the player.
        /// </summary>
        private IEnumerator BossScreenshot(string tag, string name, EnemyBase boss)
        {
            Camera cam = Camera.main;
            GameObject player = PlayerLocator.Player;
            if (cam == null || boss == null || player == null)
            {
                yield return Screenshot(name);
                yield break;
            }
            var follow = cam.GetComponent<CameraFollow>();
            var ppc = cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
            bool followOn = follow != null && follow.enabled, ppcOn = ppc != null && ppc.enabled;
            if (follow != null)
                follow.enabled = false;
            Bounds both = SpriteExtent(player);
            both.Encapsulate(SpriteExtent(boss.gameObject));
            cam.transform.position = new Vector3(both.center.x, both.center.y, cam.transform.position.z);
            yield return null;
            float size = cam.orthographicSize;
            float need = Mathf.Max(both.extents.y, both.extents.x / Mathf.Max(0.1f, cam.aspect)) + BossShotMargin;
            bool zoomed = need > size;
            if (zoomed)
            {
                if (ppc != null)
                    ppc.enabled = false;
                cam.orthographicSize = need;
            }
            yield return null;
            Bounds bossNow = SpriteExtent(boss.gameObject), playerNow = SpriteExtent(player);
            Check(InView(cam, bossNow) && InView(cam, playerNow),
                $"{tag} {name} frames the boss and the player (camera size {cam.orthographicSize:0.0}{(zoomed ? $", zoomed out from {size:0.0}" : "")}; " +
                $"boss {(InView(cam, bossNow) ? "in view" : "cut off")}, player {(InView(cam, playerNow) ? "in view" : "cut off")})");
            yield return Screenshot(name);
            if (zoomed)
            {
                cam.orthographicSize = size;
                if (ppc != null)
                    ppc.enabled = ppcOn;
            }
            if (follow != null)
            {
                follow.enabled = followOn;
                follow.SnapToTarget();
            }
        }

        /// <summary>The visible sprites of an object and its children (nothing over 10 units: no stray giant overlays).</summary>
        private static Bounds SpriteExtent(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.one);
            foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>())
                if (sr.enabled && sr.sprite != null && sr.color.a > 0.01f && sr.bounds.size.x < 10f && sr.bounds.size.y < 10f)
                    bounds.Encapsulate(sr.bounds);
            return bounds;
        }

        /// <summary>The bounds lie inside the camera's view, with a little room at the top for the HUD's boss bar.</summary>
        private static bool InView(Camera cam, Bounds b)
        {
            Vector3 min = cam.WorldToViewportPoint(b.min), max = cam.WorldToViewportPoint(b.max);
            return min.x >= 0f && min.y >= 0f && max.x <= 1f && max.y <= 0.92f;
        }

        /// <summary>
        /// S19 item 2: standing still against a boss should cost at least this times its level's reference wave. S21: 1.1x /
        /// 1.3x (were 1.2x / 1.5x). Final: a reported target, not a check (a BALANCE WARN below it), because the bosses pick
        /// attacks at random and even the median of 3 samples swings by ~30% (Godrick phase 1: 1.32x in S21, 0.99x in Final).
        /// </summary>
        private const float BossPhase1Threat = 1.1f, BossPhase2Threat = 1.3f;
        /// <summary>S20: at least this share of a boss's aimed strikes land on the player, who never moves in the fight.</summary>
        private const float AimedStrikeShare = 0.5f;

        /// <summary>
        /// S19 item 2: each boss is the most dangerous thing on its floor. Reports (BALANCE, not pass/fail since Final) what
        /// standing still for PressureSeconds costs against the level's reference first wave (ReferencePressure), with
        /// BossPhase1Threat / BossPhase2Threat as the target and a BALANCE WARN under it, and what its S19 patterns did
        /// meanwhile. The aimed-strike check after it stays a real check.
        /// </summary>
        private void CheckBossThreat(string tag, int level, int phase, float damage, EnemyBase boss)
        {
            float ratio = phase == 1 ? BossPhase1Threat : BossPhase2Threat;
            bool measured = standingStill.TryGetValue(level, out float reference) && reference > 0f;
            Game.Bosses.StrikeField strikes = boss is AssistBoss a ? a.Cursor : boss is Game.Bosses.GodrickBoss g ? g.Blobs
                : boss is Game.Bosses.AdamSmashedBoss adam ? adam.Shells : null;
            // S20: Hits only counts damage that went through, and the smoke player never takes any (invulnerable, or the
            // standing-still filter zeroes it), so it read 0 every time. AimedCaught is whether he was inside the circle.
            string patterns = strikes != null ? $"; its strikes so far: {strikes.Landed} landed ({strikes.AimedLanded} aimed, " +
                $"{strikes.AimedCaught} of them on the player)" : "";
            Log($"BALANCE {tag} boss threat, phase {phase}: standing still {PressureSeconds:0} s costs {damage:0} (median of {BossSamples}), " +
                (measured ? $"x{damage / reference:0.00} the level's reference wave ({reference:0}; target {ratio:0.0}x = {reference * ratio:0})"
                    : "the level's reference wave wasn't measured") + patterns);
            if (measured && damage < reference * ratio)
                Log($"BALANCE WARN {tag} boss threat, phase {phase}: x{damage / reference:0.00} is under the {ratio:0.0}x target " +
                    "(a report: bosses pick attacks at random, so one run's median swings by ~30%)");
            CheckAimedStrikes(tag, phase, strikes);
        }

        /// <summary>
        /// S20: a strike that follows the player and locks before landing always lands on a player who doesn't move. The
        /// smoke player stands still the whole fight, so at least AimedStrikeShare of the aimed strikes so far must have
        /// landed with him inside the circle. Phase 1 may have none yet (Adam aims his mortar only at range); by phase 2
        /// every boss must have landed some.
        /// </summary>
        private void CheckAimedStrikes(string tag, int phase, Game.Bosses.StrikeField strikes)
        {
            if (strikes == null)
            {
                Check(false, $"{tag} phase {phase}: the boss has strikes to check");
                return;
            }
            int landed = strikes.AimedLanded, caught = strikes.AimedCaught;
            if (landed == 0 && phase == 1)
            {
                Log($"{tag} aimed strikes, phase 1: none landed yet (checked again in phase 2)");
                return;
            }
            Check(landed > 0 && caught >= landed * AimedStrikeShare,
                $"{tag} aimed strikes land on a player who stands still, phase {phase}: {caught} of {landed} " +
                $"(want at least {AimedStrikeShare:P0}; scattered strikes not counted: {strikes.Landed - landed})");
        }

        /// <summary>
        /// S19 item 3: Bloodhound's Shuffle against a boss. Hidden for 1 s: Adam and Godrick lose track at once and find the
        /// player again after their loseTrackSeconds (0.3 s), while still hidden; ASSIST (in the implant) never loses track.
        /// </summary>
        private IEnumerator CheckLoseTrack(string tag, EnemyBase boss)
        {
            yield return MetaSmokeFlow.WaitFor(() => boss == null || boss.TracksPlayer, 3f);
            if (boss == null)
                yield break;
            bool before = boss.TracksPlayer;
            PlayerLocator.HideFor(1f);
            yield return new WaitForSecondsRealtime(0.1f);
            bool atFirst = boss != null && boss.TracksPlayer;
            yield return new WaitForSecondsRealtime(0.4f);
            bool hidden = PlayerLocator.PlayerHidden;
            bool after = boss != null && boss.TracksPlayer;
            if (boss is AssistBoss)
                Check(before && atFirst && after,
                    $"{tag} ASSIST never loses track of a hidden player (Bloodhound's Shuffle): tracking before {before}, " +
                    $"0.1 s in {atFirst}, 0.5 s in {after}");
            else
                Check(before && !atFirst && after && hidden,
                    $"{tag} the boss loses track of a hidden player only briefly (Bloodhound's Shuffle, 1 s hide): tracking before " +
                    $"{before}, 0.1 s in {atFirst} (want False), 0.5 s in {after} (want True, still hidden: {hidden})");
            yield return MetaSmokeFlow.WaitFor(() => !PlayerLocator.PlayerHidden, 2f);
        }

        /// <summary>
        /// S19 item 3: ASSIST copying Sandwichvistan ignores the slow: in slow motion (x0.5) its clock still runs about one
        /// second per real second (game time runs half that).
        /// </summary>
        private IEnumerator CheckAssistIgnoresSlow(string tag, AssistBoss assist)
        {
            UpgradeData sandwich = Resources.FindObjectsOfTypeAll<UpgradeData>().FirstOrDefault(u => u.Effect == UpgradeEffect.DashSlowTime);
            if (sandwich == null)
            {
                Check(false, $"{tag} a Sandwichvistan upgrade for ASSIST to copy");
                yield break;
            }
            assist.CopyFrom(new[] { sandwich });
            float clockBefore = assist.ClockTime, gameBefore = Time.time, unpaused = 0f;
            GamePause.SetNormalTimeScale(0.5f);
            float until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                unpaused += GamePause.RealDeltaTime;
            }
            GamePause.SetNormalTimeScale(1f);
            if (assist == null)
                yield break;
            float ran = assist.ClockTime - clockBefore, game = Time.time - gameBefore;
            Check(assist.IgnoresSlowMotion && unpaused > 0.5f && ran >= unpaused * 0.8f && ran > game * 1.5f,
                $"{tag} ASSIST copying Sandwichvistan ignores the slow: its clock ran {ran:0.00} s in {unpaused:0.00} real s " +
                $"(game time {game:0.00} s at x0.5; ignores slow motion: {assist.IgnoresSlowMotion})");
        }

        /// <summary>
        /// S19 item 1: the vitals timer is his real heartbeat. In slow motion (time x0.5, as Sandwichvistan does) it and the
        /// run clock still count real seconds (only the time the game isn't paused: a line can pause it meanwhile).
        /// </summary>
        private IEnumerator CheckVitalsRealTime(string tag)
        {
            var vitals = FindAnyObjectByType<Game.Bosses.VitalsTimer>();
            if (vitals == null || !vitals.Running)
            {
                Check(false, $"{tag} a running vitals timer to check in slow motion");
                yield break;
            }
            float vitalsBefore = vitals.SecondsLeft, runBefore = RunStats.Current.Seconds, unpaused = 0f;
            GamePause.SetNormalTimeScale(0.5f);
            float until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                unpaused += GamePause.RealDeltaTime;
            }
            GamePause.SetNormalTimeScale(1f);
            float used = vitalsBefore - vitals.SecondsLeft, run = RunStats.Current.Seconds - runBefore;
            Check(unpaused > 0.5f && Mathf.Abs(used - unpaused) < 0.3f && Mathf.Abs(run - unpaused) < 0.3f,
                $"{tag} in slow motion (time x0.5) the vitals timer and the run clock count real time: {used:0.00} s of vitals " +
                $"and {run:0.00} s of run time in {unpaused:0.00} real s (game time would be {unpaused * 0.5f:0.00})");
        }

        /// <summary>
        /// S12 fix 1: phase 2 can't be skipped. One burst of 150% of max HP stops exactly at the threshold; phase 2 starts,
        /// its line plays, the boss takes no damage until the line and the transition are over, then it does again.
        /// </summary>
        private IEnumerator PhaseGateChecks(string tag, Health health, IPhasedBoss phased, string phase2Line)
        {
            if (phased == null || phased.Gate == null)
            {
                Check(false, $"{tag} the boss has a phase gate (IPhasedBoss.Gate)");
                yield break;
            }
            float threshold = phased.Phase2Threshold;
            float floorHp = health.Max * threshold;
            // S13: phase 2 starts inside this hit, and ASSIST copying a heal upgrade (a flask, max HP) heals it at once:
            // the burst must land exactly on the floor, so HP afterwards is the floor plus what phase 2 healed.
            float healed = 0f;
            System.Action<float> countHeal = h => healed += h;
            health.Healed += countHeal;
            health.TakeDamage(new DamageInfo(health.Max * 1.5f, Team.Player));
            health.Healed -= countHeal;
            float landed = health.Current - healed;
            string healNote = healed > 0f ? $"; then phase 2's copied heal: +{healed:0}, now {health.Current:0}" : "";
            Check(!health.IsDead && Mathf.Abs(landed - floorHp) < 1f && phased.Gate.Clamped >= 1,
                $"{tag} a burst of 150% max HP stops at the {threshold:P0} threshold ({landed:0}/{health.Max:0} HP, floor {floorHp:0}{healNote})");
            Check(phased.InPhase2, $"{tag} boss phase 2 at {threshold:P0} HP");
            bool lockedAtOnce = phased.Gate.Locked;
            float before = health.Current;
            bool hitDuring = health.TakeDamage(new DamageInfo(500f, Team.Player));
            Check(lockedAtOnce && !hitDuring && Mathf.Approximately(health.Current, before),
                $"{tag} invulnerable as phase 2 starts (locked {lockedAtOnce}, a 500 hit landed {hitDuring})");

            yield return MetaSmokeFlow.WaitFor(() => dialoguesSeen.Contains(phase2Line), 3f);
            Check(dialoguesSeen.Contains(phase2Line), $"{tag} the boss's phase-2 line `{phase2Line}` plays when phase 2 starts");
            bool stillLocked = phased.Gate.Locked && !health.TakeDamage(new DamageInfo(500f, Team.Player));
            Check(stillLocked, $"{tag} still invulnerable once the phase-2 line has played (the transition)");

            float started = Time.realtimeSinceStartup;
            yield return MetaSmokeFlow.WaitFor(() => !phased.Gate.Locked, 8f);
            float waited = Time.realtimeSinceStartup - started;
            before = health.Current;
            bool hitAfter = health.TakeDamage(new DamageInfo(1f, Team.Player));
            Check(!phased.Gate.Locked && hitAfter && health.Current < before,
                $"{tag} takes damage again after the transition ({waited:0.0} s, transition {phased.PhaseTransitionSeconds:0.0} s)");
            Log($"BALANCE {tag} phase gate: clamped at {floorHp:0} HP, invulnerable {waited:0.0} s after the line played");
        }

        /// <summary>
        /// S12 fix 2: ASSIST copies the build. Its HP and damage scaled with the build when the fight started, the copies
        /// are Tech upgrades only, a fragment it tried failed (when he holds one), and its attack changes match what it
        /// copied.
        /// </summary>
        private void CheckAssistCopies(string tag, AssistBoss assist, Health health)
        {
            int held = Game.Upgrades.BuildPower.Count(RunStats.Current.Upgrades);
            Check(held == 0 || (assist.HealthScale > 1f && assist.DamageScale > 1f),
                $"{tag} ASSIST scaled with the build ({held} upgrades): HP x{assist.HealthScale:0.00} ({health.Max:0}), damage x{assist.DamageScale:0.00}");
            Check(assist.Data == null || health.Max >= assist.Data.MaxHealth * assist.HealthScale - 1f,
                $"{tag} ASSIST's max HP includes the build scale ({health.Max:0} >= {(assist.Data != null ? assist.Data.MaxHealth : 0f) * assist.HealthScale:0})");
            bool tech = true;
            var expected = AssistBoss.Behaviour.None;
            foreach (UpgradeData u in assist.CopiedUpgrades)
            {
                tech &= u.Pool == UpgradePool.Tech;
                expected |= AssistBoss.BehavioursOf(u);
            }
            Check(tech, $"{tag} ASSIST copies only Tech upgrades ({string.Join(", ", assist.CopiedUpgrades.Select(u => u.DisplayName))})");
            Check(assist.Behaviours == expected, $"{tag} ASSIST's attacks change with what it copied ({assist.Behaviours}, expected {expected})");
            bool hasFragment = RunStats.Current.FragmentsCollected > 0;
            Check(!hasFragment || (assist.FailedFragment != null && !assist.CopiedUpgrades.Contains(assist.FailedFragment)),
                $"{tag} the fragment ASSIST tried doesn't run for it ({(assist.FailedFragment != null ? assist.FailedFragment.DisplayName : "none")})");

            // Every kind of copy maps to an attack change (the real upgrade assets).
            var all = Resources.FindObjectsOfTypeAll<UpgradeData>();
            (string name, AssistBoss.Behaviour behaviour)[] kinds =
            {
                ("Overstretched Tendons", AssistBoss.Behaviour.Dash), ("Sandwichvistan", AssistBoss.Behaviour.Dash),
                ("Smart-ish Link", AssistBoss.Behaviour.Homing), ("Overclocked Trigger Finger", AssistBoss.Behaviour.Multishot),
                ("Mono-Wi-Fi", AssistBoss.Behaviour.Multishot), ("Gorilla Grip Arms", AssistBoss.Behaviour.Slam),
            };
            foreach ((string name, AssistBoss.Behaviour behaviour) in kinds)
            {
                UpgradeData u = all.FirstOrDefault(x => x.DisplayName == name);
                Check(u != null && (AssistBoss.BehavioursOf(u) & behaviour) != 0, $"{tag} ASSIST copying {name} gives it {behaviour}");
            }
            UpgradeData fragment = all.FirstOrDefault(x => x.Pool == UpgradePool.Imagination);
            Check(fragment == null || AssistBoss.BehavioursOf(fragment) == AssistBoss.Behaviour.None,
                $"{tag} a fragment gives ASSIST nothing ({(fragment != null ? fragment.DisplayName : "none loaded")})");
        }

        /// <summary>S12 fix 2: made to copy a dash, homing and attack speed, it dashes, and its bullets home and come in threes.</summary>
        private IEnumerator AssistBehaviourChecks(string tag, AssistBoss assist)
        {
            var all = Resources.FindObjectsOfTypeAll<UpgradeData>();
            var copies = new List<UpgradeData>();
            foreach (string name in new[] { "Overstretched Tendons", "Smart-ish Link", "Overclocked Trigger Finger" })
            {
                UpgradeData u = all.FirstOrDefault(x => x.DisplayName == name);
                if (u != null)
                    copies.Add(u);
            }
            assist.CopyFrom(copies);
            int dashes = assist.Dashes, homing = assist.HomingShots, sides = assist.SideShots;
            // S19: 25 s (was 14): its phase 2 has more attacks to pick from now (gridlock, relocate), so a dash comes up less often.
            yield return MetaSmokeFlow.WaitFor(() => assist == null || (assist.Dashes > dashes && assist.HomingShots > homing && assist.SideShots > sides), 25f);
            if (assist == null)
                yield break;
            Check(assist.Dashes > dashes, $"{tag} ASSIST dashes after copying a dash upgrade ({assist.Dashes - dashes})");
            Check(assist.HomingShots > homing, $"{tag} ASSIST's bullets home after copying Smart-ish Link ({assist.HomingShots - homing})");
            Check(assist.SideShots > sides, $"{tag} ASSIST fires side bullets after copying attack speed ({assist.SideShots - sides})");
        }

        /// <summary>
        /// S12 item 7 (S11 playtest): in the Core every enemy bullet has a solid dark outline all the way round (the
        /// prefabs' thin one vanished on the white floor). ASSIST has just fired homing and side shots.
        /// </summary>
        private void CoreShotOutlines(string tag)
        {
            var lighting = FindAnyObjectByType<Game.Art.LevelLighting>();
            Game.Art.LevelLookData look = lighting != null ? lighting.Look : null;
            Check(look != null && look.enemyShotOutline.a >= 0.95f && look.enemyShotOutlinePixels >= 2f,
                $"{tag} the Core's look outlines enemy shots ({(look != null ? $"{look.enemyShotOutline}, {look.enemyShotOutlinePixels} px" : "no look")})");
            if (look == null)
                return;
            int enemyShots = 0, ringed = 0;
            foreach (Projectile p in FindObjectsByType<Projectile>())
            {
                if (!p.isActiveAndEnabled || p.Team == Team.Player)
                    continue;
                enemyShots++;
                if (p.TryGetComponent(out Game.Art.SpriteOutline o) && o.AllAround && o.Pixels >= look.enemyShotOutlinePixels &&
                    o.Color == look.enemyShotOutline)
                    ringed++;
            }
            Check(lighting.ShotsOutlined > 0 && ringed == enemyShots,
                $"{tag} enemy bullets in the Core have a dark outline all round ({ringed}/{enemyShots} on screen, {lighting.ShotsOutlined} restyled)");
        }

        // S12 fix 6: the balance sim.
        private readonly List<FloorData> balanceFloors = new List<FloorData>();
        private readonly List<string> balanceRows = new List<string>();
        private const float BalanceMinimumSeconds = 30f;
        /// <summary>S13: the vitals a low build should have left when ASSIST dies (no Heat): below it, a warning.</summary>
        private const float LowBuildVitalsMargin = 20f;

        /// <summary>
        /// S12 fix 6: time to kill this boss for a low, mid and high upgrade build, with no Heat and with all five on
        /// (BalanceSim). Fails if a mid build kills it in under 30 s. (Skipping the phase-2 line fails in PhaseGateChecks.)
        /// The S12 targets for a mid build with no Heat are logged next to each result.
        /// </summary>
        /// <summary>
        /// The balance sim's inputs about the player and the run (no boss): the room floors played (levels up to
        /// lastLevel), the player's base stats and weapons, the generator's elite picks and fragment rooms. False if the
        /// player, loadout, generator or upgrade manager is missing.
        /// </summary>
        private bool PlayerSimInputs(int lastLevel, out BalanceSim.Inputs inputs)
        {
            inputs = default;
            GameObject player = PlayerLocator.Player;
            var holder = player != null ? player.GetComponent<PlayerStatsHolder>() : null;
            var loadout = player != null ? player.GetComponent<PlayerLoadout>() : null;
            var generator = FindAnyObjectByType<FloorGenerator>();
            var upgrades = FindAnyObjectByType<UpgradeManager>();
            if (holder == null || loadout == null || generator == null || upgrades == null)
                return false;
            var baseStats = new PlayerStats();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(holder.Stats), baseStats);
            inputs = new BalanceSim.Inputs
            {
                RoomFloors = balanceFloors.Where(f => f.LevelNumber <= lastLevel).ToList(),
                Level = lastLevel,
                BaseStats = baseStats,
                Weapons = loadout.Weapons.Where(w => w != null).ToList(),
                FinisherMultiplier = player.TryGetComponent(out PlayerMelee melee) ? melee.FinisherDamageMultiplier : 1.75f,
                BleedPerStack = player.TryGetComponent(out PlayerUpgradeEffects effects) ? effects.BleedDamagePerStack : 4f,
                Weights = upgrades.Weights,
                ElitePicksPerFloor = generator.EliteRoomCount * generator.EliteBonusPicks,
                FragmentsPerLevel = generator.FragmentRooms + generator.ExtraFragmentRoomChance,
                FullHeatHealth = 1f,
            };
            return true;
        }

        private void RunBalanceSim(string tag, int level, EnemyBase boss)
        {
            var loadout = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerLoadout>() : null;
            var spawner = FindAnyObjectByType<WaveSpawner>();
            bool hasInputs = PlayerSimInputs(level, out BalanceSim.Inputs inputs);
            int floorCount = hasInputs ? inputs.RoomFloors.Count : 0;
            if (!hasInputs || loadout == null || boss.Data == null || floorCount == 0)
            {
                Check(false, $"{tag} balance sim: has the player, loadout, generator, upgrades and {floorCount} room floors");
                return;
            }
            float fullHeat = 1f;
            if (spawner != null && spawner.Heat != null)
                foreach (HeatModifierData m in spawner.Heat.Modifiers)
                    if (m != null && m.Effect == HeatEffect.EnemyHealth)
                        fullHeat *= 1f + m.Value;
            var phased = boss as IPhasedBoss;
            var assist = boss as AssistBoss;
            inputs.BossHealth = boss.Data.MaxHealth;
            inputs.TransitionSeconds = phased != null ? phased.PhaseTransitionSeconds : 0f;
            inputs.FullHeatHealth = fullHeat;
            inputs.HealthScale = assist != null ? (s, n) => assist.ScaleFor(s, n).health : (System.Func<PlayerStats, int, float>)null;
            inputs.PhaseHeal = assist != null
                ? (b, hp, rng) => assist.CopyHeal(assist.CopiesFor(b, () => (float)rng.NextDouble()), hp)
                : (System.Func<List<UpgradeData>, float, System.Random, float>)null;
            var sim = new BalanceSim(inputs);
            (float tech, float frags) = sim.ExpectedPicks();
            string target = level == 1 ? "45-60" : level == 2 ? "60-75" : "90-120";
            var vitals = boss.GetComponentInChildren<VitalsTimer>();
            string vitalsNote = vitals != null ? $", vitals {vitals.Duration:0} s" : "";
            Log($"BALANCE {tag} {boss.Data.DisplayName}: {boss.Data.MaxHealth:0} HP base, ~{tech:0.#} Tech picks + {frags:0.#} fragments by now, " +
                $"weapons {string.Join("/", loadout.Weapons.Where(w => w != null).Select(w => w.DisplayName))}, full Heat HP x{fullHeat:0.##}{vitalsNote}; " +
                $"player uptime low {BalanceSim.LowUptime:P0} / mid {BalanceSim.MidUptime:P0} / high {BalanceSim.HighUptime:P0}");
            foreach (BalanceSim.Tier tier in new[] { BalanceSim.Tier.Low, BalanceSim.Tier.Mid, BalanceSim.Tier.High })
            {
                BalanceSim.Result r = sim.Run(tier);
                string left = vitals != null ? $", vitals left {vitals.Duration - r.Seconds,4:0} s / all Heat {vitals.Duration - r.SecondsFullHeat,4:0} s" : "";
                string heal = r.PhaseHeal > 0.5f ? $" (+{r.PhaseHeal:0} copied heal)" : "";
                string row = $"{tag} {boss.Data.DisplayName} {tier.ToString().ToLowerInvariant(),-4}: {r.Upgrades,2} upgrades, {r.Dps,5:0} dps at {r.Uptime:P0} uptime, " +
                             $"{r.Health,6:0} HP{heal} -> {r.Seconds,4:0} s (all Heat {r.SecondsFullHeat,4:0} s){left}";
                string targetNote = tier == BalanceSim.Tier.Mid ? $"  [target {target} s{(vitals != null ? ", ~45 s of vitals left" : "")}]"
                    : tier == BalanceSim.Tier.Low && vitals != null ? "  [target: 20+ s of vitals left]" : "";
                Log($"BALANCE {row}{targetNote}");
                balanceRows.Add(row);
                if (tier == BalanceSim.Tier.Mid)
                    Check(r.Seconds >= BalanceMinimumSeconds,
                        $"{tag} balance: a mid build takes at least {BalanceMinimumSeconds:0} s to kill {boss.Data.DisplayName} ({r.Seconds:0} s)");
                if (vitals == null)
                    continue;
                // S13: with no Heat, an average player's weak build must still beat ASSIST before the vitals run out.
                if (tier == BalanceSim.Tier.Low)
                {
                    Check(r.Seconds <= vitals.Duration,
                        $"{tag} balance: a low build ({r.Uptime:P0} uptime, no Heat) beats {boss.Data.DisplayName} within the vitals " +
                        $"({r.Seconds:0} s of {vitals.Duration:0} s, {vitals.Duration - r.Seconds:0} s left)");
                    if (vitals.Duration - r.Seconds < LowBuildVitalsMargin)
                        Log($"BALANCE WARN {tag} a low build has under {LowBuildVitalsMargin:0} s of vitals left ({vitals.Duration - r.Seconds:0} s)");
                }
                if (tier == BalanceSim.Tier.High && r.SecondsFullHeat > vitals.Duration)
                    Log($"BALANCE WARN {tag} a high build with all Heat on runs out of vitals ({r.SecondsFullHeat:0} s > {vitals.Duration:0} s): full Heat must stay winnable");
            }
        }

        // S12 fix 3: each level's enemy mix (danger per enemy) as the run met it.

        private readonly Dictionary<int, EnemyMixData> mixesSeen = new Dictionary<int, EnemyMixData>();

        /// <summary>
        /// S12 fix 3: combat room 1's first wave uses the level's mix: its wave cap, and every enemy hits with the mix's
        /// damage multiplier.
        /// </summary>
        private void CheckMixApplied(string tag, int level)
        {
            var spawner = FindAnyObjectByType<WaveSpawner>();
            EnemyMixData mix = spawner != null ? spawner.Mix : null;
            if (mix == null)
            {
                Check(false, $"{tag} the level has an enemy mix");
                return;
            }
            mixesSeen[level] = mix;
            int live = 0, matching = 0;
            foreach (EnemyBase enemy in LiveEnemies())
            {
                live++;
                if (Mathf.Approximately(enemy.DamageMultiplier, mix.DamageMultiplier))
                    matching++;
            }
            Check(live > 0 && matching == live && Mathf.Approximately(spawner.LastDamageMultiplier, mix.DamageMultiplier),
                $"{tag} enemies hit with the level's damage multiplier x{mix.DamageMultiplier:0.##} ({matching}/{live})");
            Check(mix.MaxRoomWaves <= 0 || spawner.LastRoomWaves <= mix.MaxRoomWaves,
                $"{tag} the room's own waves are capped ({spawner.LastRoomWaves}, cap {mix.MaxRoomWaves}; {spawner.LastWaves} in all)");
            Log($"DIFFICULTY {tag} mix: waves cap {mix.MaxRoomWaves}, enemies x{mix.EnemyCountMultiplier:0.##}, " +
                $"HP x{mix.HealthMultiplier:0.##}, damage x{mix.DamageMultiplier:0.##}");
        }

        /// <summary>
        /// S12 fix 4: power creep. With every upgrade at its Max Stacks (fragments included), crit chance tops out at 45%
        /// and homing at 0.5; the shop's upgrades cost 55.
        /// </summary>
        private void CheckStackLimits()
        {
            var seen = new HashSet<UpgradeData>();
            float crit = 0.05f, homing = 0f;
            int bleedStacks = 0;
            foreach (UpgradeData u in Resources.FindObjectsOfTypeAll<UpgradeData>())
            {
                if (u == null || !seen.Add(u))
                    continue;
                foreach (StatModifier m in u.Modifiers)
                {
                    if (m.stat == StatType.CritChance && m.type == ModifierType.Flat)
                        crit += m.value * u.MaxStacks;
                    if (m.stat == StatType.ProjectileHoming)
                        homing += m.value * u.MaxStacks;
                }
                if (u.Effect == UpgradeEffect.BuildBleed)
                    bleedStacks += Mathf.RoundToInt(u.EffectValue) * u.MaxStacks;
            }
            Check(seen.Count >= 15 && crit <= 0.451f && homing <= 0.51f && bleedStacks <= 5,
                $"S12 stacking: at most {crit:P0} crit chance, {homing:0.##} homing, {bleedStacks} bleed stacks in one run ({seen.Count} upgrades loaded)");
            var shop = FindAnyObjectByType<ShopScreen>(FindObjectsInactive.Include);
            Check(shop == null || shop.UpgradePrice >= 55, $"S12: shop upgrades cost {shop?.UpgradePrice} credits");
            Log($"BALANCE this smoke run held {Game.Upgrades.BuildPower.Count(RunStats.Current.Upgrades)} upgrades");
        }

        /// <summary>S12 fix 3: each enemy is more dangerous level by level (HP and damage), and later levels don't add waves.</summary>

        private void CheckDifficultyCurve()
        {
            bool rising = true;
            string curve = "";
            EnemyMixData previous = null;
            for (int level = 1; level <= LevelCount; level++)
            {
                if (!mixesSeen.TryGetValue(level, out EnemyMixData mix))
                {
                    rising = false;
                    continue;
                }
                curve += $" L{level} HP x{mix.HealthMultiplier:0.##} damage x{mix.DamageMultiplier:0.##};";
                if (previous != null && (mix.DamageMultiplier <= previous.DamageMultiplier || mix.HealthMultiplier < previous.HealthMultiplier))
                    rising = false;
                previous = mix;
            }
            Check(rising, $"difficulty curve: each level's enemies hit harder than the last ({curve.Trim()})");
        }

        /// <summary>#24: the level's AudioManager plays from the SoundBank, with the floor's music at its own volume.</summary>

        private void StartAudioChecks(string tag, FloorGenerator generator)
        {
            clipsPlayed.Clear();
            audioManager = FindAnyObjectByType<AudioManager>();
            SoundBank bank = audioManager != null ? audioManager.Bank : null;
            Check(bank != null && bank.shoot.HasClips && bank.enemyHit.HasClips && bank.enemyDeath.HasClips && bank.uiClick.HasClips,
                $"{tag} AudioManager plays from the Kenney SoundBank ({(bank != null ? bank.name : "no bank")})");
            if (audioManager == null)
                return;
            audioManager.Played += clip => clipsPlayed.Add(clip);
            AudioClip floorMusic = generator.Floor != null ? generator.Floor.Music : null;
            Check(audioManager.MusicPlaying && (floorMusic == null || audioManager.CurrentMusic == floorMusic),
                $"{tag} music playing: {(audioManager.CurrentMusic != null ? audioManager.CurrentMusic.name : "none")} " +
                $"at volume {audioManager.CurrentMusicVolume:0.00}{(floorMusic == null ? " (generated loop: the floor has none)" : "")}");
            if (generator.Floor != null && generator.Floor.LevelNumber <= 2)
                Check(floorMusic != null, $"{tag} the floor has its own music track");
            if (generator.Floor != null && generator.Floor.LevelNumber == 3)
                Check(floorMusic != null && audioManager.CurrentMusic == floorMusic,
                    $"{tag} the Core has no music, only its server hum ({(floorMusic != null ? floorMusic.name : "none: the generated loop plays")})");
            var clicks = audioManager.GetComponent<UiClickSounds>();
            if (clicks != null)
                clicks.Rescan();
            Check(clicks != null && clicks.HookedCount > 0, $"{tag} UI buttons click ({(clicks != null ? clicks.HookedCount : 0)} buttons)");
        }

        private void CheckAudioPlayed(string tag, int level)
        {
            SoundBank bank = audioManager != null ? audioManager.Bank : null;
            if (bank == null)
                return;
            void Played(SoundBank.Sound sound, string what)
            {
                bool any = false;
                foreach (AudioClip clip in sound.clips)
                    any |= clip != null && clipsPlayed.Contains(clip);
                Check(any, $"{tag} the {what} sound played (Kenney clip)");
            }
            Played(bank.shoot, "shoot");
            Played(bank.enemyHit, "enemy hit");
            Played(bank.enemyDeath, "enemy death");
            if (level == 1)
            {
                Played(bank.swing, "melee swing");
                Played(bank.dash, "dash");
                // Final (#166): the swing is the RPG Audio pack's two knife slices.
                bool knives = bank.swing.clips.Length == 2 && bank.swing.clips.All(c => c != null && c.name.StartsWith("knifeSlice"));
                Check(knives, $"{tag} the melee swing is the RPG Audio knife slices " +
                      $"({string.Join(", ", bank.swing.clips.Select(c => c != null ? c.name : "none"))})");
            }
            Played(bank.roomCleared, "room cleared");
            Played(bank.upgradePicked, "upgrade picked");
            Played(bank.bossDefeated, "boss defeated");
            Played(bank.dialogueOpened, "dialogue opened");
            if (level == 1)
                Played(bank.fragmentCollected, "fragment collected");
            if (level == 3)
                Played(bank.heartbeat, "heartbeat");
            else
                Check(audioManager.HeartbeatsPlayed == 0, $"{tag} no heartbeat outside the final fight ({audioManager.HeartbeatsPlayed} beats)");
            Log($"{tag} audio: {clipsPlayed.Count} different clips played");
        }

        /// <summary>
        /// Level 3: during ASSIST's vitals timer the AudioManager beats a heartbeat, at the tempo the bank says for the
        /// time left, and the tempo rises as the timer runs down (60 bpm full, about 140 at zero with the defaults).
        /// </summary>
        private void CheckHeartbeat(string tag, int beatsInFiveSeconds)
        {
            SoundBank.HeartbeatTiming timing = audioManager.Bank.heartbeatTiming;
            float total = vitalsFirst > 0f ? vitalsFirst : 180f;
            float full = timing.IntervalAt(total, total), half = timing.IntervalAt(total * 0.5f, total),
                  tenth = timing.IntervalAt(total * 0.1f, total), zero = timing.IntervalAt(0f, total);
            Check(audioManager.HeartbeatActive && beatsInFiveSeconds >= 3,
                $"{tag} heartbeat beating during the vitals timer ({beatsInFiveSeconds} beats in 5 s, one every {audioManager.HeartbeatInterval:0.00} s)");
            Check(full > half && half > tenth && tenth > zero,
                $"{tag} heartbeat speeds up as the timer runs down ({60f / full:0} -> {60f / half:0} -> {60f / tenth:0} -> {60f / zero:0} bpm at 100/50/10/0 % left)");
            float expected = timing.IntervalAt(vitalsLast, total);
            Check(Mathf.Abs(audioManager.HeartbeatInterval - expected) < 0.05f,
                $"{tag} heartbeat tempo follows the timer ({audioManager.HeartbeatInterval:0.00} s at {vitalsLast:0.0} s left, expected {expected:0.00})");
        }

        private const float PressureSeconds = 8f;
        private static readonly System.Reflection.FieldInfo AfterHitIFrames =
            typeof(Health).GetField("invincibilityAfterHit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        /// <summary>
        /// Difficulty stats (#35), logged, not checked: the player stands still (no shooting, no dashing) among the live
        /// enemies for PressureSeconds of game time, and the damage they would deal is added up, with the player's own
        /// after-hit i-frames. Meanwhile the invincibility lock is swapped for a damage filter that records each hit and
        /// lets none through (so no hit-stop either). Puts every level's enemies on the same terms: docs/difficulty.md.
        /// </summary>
        private IEnumerator MeasurePressure(string what, System.Action<float> measured = null)
        {
            Health health = PlayerLocator.PlayerHealth;
            if (health == null)
                yield break;
            List<EnemyBase> live = LiveEnemies();
            float liveHp = 0f;
            foreach (EnemyBase e in live)
                if (e.TryGetComponent(out Health h))
                    liveHp += h.Max;
            Stood stood = default;
            yield return StandStill(s => stood = s);
            measured?.Invoke(stood.Damage);
            Log($"DIFFICULTY {what}: {live.Count} enemies ({liveHp:0} HP: {string.Join(", ", live.Select(e => e.Data != null ? e.Data.DisplayName : e.name))}); " +
                $"standing still for {PressureSeconds:0} s: {stood.Damage:0} damage in {stood.Hits} hits, {stood.ContactHits} of them touches (player max HP {health.Max:0})");
        }

        /// <summary>S21: standing-still samples per boss phase (the median counts), like the reference wave's ReferenceRuns.</summary>
        private const int BossSamples = 3;

        /// <summary>
        /// S21 (S20: ASSIST's phase 2 measured 410 in S19 and 264 in S20 with nothing changed; bosses pick attacks at
        /// random, so one 8 s window is too noisy): BossSamples back-to-back windows of PressureSeconds each, every one
        /// logged; the median is the phase's number.
        /// </summary>
        private IEnumerator MeasureBossPressure(string what, System.Action<float> measured)
        {
            var samples = new List<float>();
            for (int i = 0; i < BossSamples; i++)
            {
                float damage = 0f;
                yield return MeasurePressure($"{what}, sample {i + 1} of {BossSamples}", d => damage = d);
                samples.Add(damage);
            }
            float median = Median(samples);
            Log($"DIFFICULTY {what}: median {median:0} of {BossSamples} samples ({string.Join(", ", samples.Select(s => s.ToString("0")))})");
            measured(median);
        }

        /// <summary>What standing still cost: damage, hits, and how many of the hits were touches (contact damage).</summary>
        private struct Stood
        {
            public float Damage;
            public int Hits;
            public int ContactHits;
        }

        /// <summary>
        /// The player stands still for PressureSeconds of game time; the damage the enemies would deal is added up with his
        /// own after-hit i-frames, and none of it lands (the invincibility lock is swapped for a recording filter).
        /// S14: a touch only counts once the enemy's contact interval has passed since its last counted touch, as in the
        /// game (a touch that lands starts that wait; here nothing lands, so the enemy would otherwise retry every frame,
        /// and the S13 numbers counted touches every 0.6 s of i-frames instead of every 0.8 s). With only set, only hits
        /// that enemy dealt are counted (S13's Cyberjunk reference also counted the elite room's enemies).
        /// </summary>
        private IEnumerator StandStill(System.Action<Stood> done, GameObject only = null)
        {
            Health health = PlayerLocator.PlayerHealth;
            if (health == null)
            {
                done(default);
                yield break;
            }
            float iFrames = AfterHitIFrames != null ? (float)AfterHitIFrames.GetValue(health) : 0f;
            float nextHit = 0f;
            var stood = new Stood();
            var lastTouch = new Dictionary<EnemyBase, float>();
            System.Func<DamageInfo, DamageInfo> previous = health.IncomingDamageFilter;
            health.IncomingDamageFilter = info =>
            {
                bool counts = only == null || info.Source == only;
                EnemyBase enemy = info.Source != null ? info.Source.GetComponent<EnemyBase>() : null;
                bool touch = enemy != null && enemy.IsContactHit(info);
                if (counts && touch && lastTouch.TryGetValue(enemy, out float last) && Time.time < last + enemy.ContactInterval)
                    counts = false;
                if (counts && Time.time >= nextHit)
                {
                    stood.Damage += info.Amount;
                    stood.Hits++;
                    if (touch)
                    {
                        stood.ContactHits++;
                        lastTouch[enemy] = Time.time;
                    }
                    nextHit = Time.time + iFrames;
                }
                info.Amount = 0f;
                return info;
            };
            health.ReleaseInvincibilityLock();
            yield return new WaitForSeconds(PressureSeconds);
            health.AddInvincibilityLock();
            health.IncomingDamageFilter = previous;
            done(stood);
        }

        // S13: standing still, level by level, against the same kind of wave (the S12 numbers were one random first wave
        // each). S14: checked as the time a mid build takes to die standing still (its max HP grows level by level).

        /// <summary>Damage standing still for 8 s against the level's reference first wave (ReferencePressure), and the live one.</summary>
        private readonly Dictionary<int, float> standingStill = new Dictionary<int, float>();
        /// <summary>S16: each reference run's damage, in order (standingStill is their median).</summary>
        private readonly Dictionary<int, List<float>> standingStillRuns = new Dictionary<int, List<float>>();
        /// <summary>
        /// S16: the reference wave is run this many times with fresh spawns and the median counts. One run swung a level
        /// by about a second (S14 Elden Necklace 6.7 s, S15 7.9 s with the same enemies).
        /// </summary>
        private const int ReferenceRuns = 3;
        private readonly Dictionary<int, float> liveStandingStill = new Dictionary<int, float>();
        /// <summary>S14: a mid build's expected max HP (no Heat) when the level starts (BalanceSim.ExpectedMaxHealth).</summary>
        private readonly Dictionary<int, float> midMaxHealth = new Dictionary<int, float>();
        /// <summary>Enemies in the reference first wave before the mix's count multiplier (Cyberjunk's first waves have 3).</summary>
        private const float ReferenceWaveSize = 3f;
        /// <summary>Reference enemies start this far from the player, on a clear line inside room 1.</summary>
        private const float ReferenceSpawnDistance = 6f;
        /// <summary>Reference spots keep this far inside the room's walls.</summary>
        private const float ReferenceWallMargin = 1.5f;
        /// <summary>
        /// S17: both reference spots keep this far from every door of room 1 (its doorway and entry point) and from any
        /// door, floor exit or other room's trigger. S16 hung when the player ended up in the fragment room next door.
        /// </summary>
        private const float ReferenceDoorClearance = 3f;
        /// <summary>S17: the held player may be this far from his spot after a run (he is frozen in place, so ~0).</summary>
        private const float ReferenceHoldTolerance = 0.25f;
        /// <summary>
        /// S14 targets, seconds a mid build (no Heat) takes to die standing still against the level's reference first wave:
        /// Cyberjunk 8+, Elden Necklace ~6, the Core ~5 (a second either way). S16: a second more on the slow side
        /// (Elden Necklace 5-8, the Core 4-7), for run-to-run noise; CheckStandingStill also wants each level faster.
        /// </summary>
        private static readonly float[] DeathSecondsMin = { 8f, 5f, 4f };
        private static readonly float[] DeathSecondsMax = { float.PositiveInfinity, 8f, 7f };
        private static readonly float[] DeathSecondsTarget = { 8f, 6f, 5f };
        /// <summary>S14: in the one-at-a-time test, no enemy deals more than this times its level's median.</summary>
        private const float OutlierMedianRatio = 1.5f;

        /// <summary>
        /// S13: after combat room 1 is cleared, each enemy the level's mix can put in a first wave is spawned on its own
        /// (with the mix's HP and damage), and the player stands still for PressureSeconds; then it's removed. The level's
        /// number is those damages by mix weight, times a first wave of ReferenceWaveSize x the mix's enemy count multiplier.
        /// S14: same spot every time (the player near room 1's centre, the enemy ReferenceSpawnDistance away on a clear
        /// line, ReferenceSpots), only that enemy's hits count, and the player goes back where he was afterwards.
        /// </summary>
        private IEnumerator ReferencePressure(string tag, int level, Room room)
        {
            var spawner = FindAnyObjectByType<WaveSpawner>();
            EnemyMixData mix = spawner != null ? spawner.Mix : null;
            Transform player = PlayerLocator.PlayerTransform;
            var entries = mix != null ? mix.Entries.Where(e => e != null && e.Enemy != null && e.FromCombatRoom <= 1).ToList() : new List<EnemyMixData.Entry>();
            Vector2 playerAt = default, at = default;
            bool spots = room != null && player != null && ReferenceSpots(room, player, out playerAt, out at);
            Check(mix != null && entries.Count > 0 && spots,
                $"{tag} standing still: the level's mix has first-wave enemies ({entries.Count}) and room 1 has a clear spot {ReferenceSpawnDistance:0} units from the player, " +
                $"both inside the room and {ReferenceDoorClearance:0}+ units from its doors");
            if (mix == null || entries.Count == 0 || !spots)
                yield break;
            if (PlayerSimInputs(level - 1, out BalanceSim.Inputs inputs))
                midMaxHealth[level] = new BalanceSim(inputs).ExpectedMaxHealth(BalanceSim.Tier.Mid);
            Vector2 playerWas = player.position;
            string stepWas = currentStep;
            float nearestDoor = NearestDoor(room, playerAt);
            // S17: held for all the runs: frozen in place (a hit's knockback can't move him), no movement input, room 1's
            // doors locked. In S15 the knockback walked him through doors (L1 into the elite room, L2 into the fragment
            // room) and in S16 into L3's fragment room, whose screen paused the game.
            Hold hold = HoldPlayer(room);
            float maxDrift = 0f;
            var roomsEntered = new List<string>();
            System.Action<GameObject> onEntered = r => { if (r != room.gameObject) roomsEntered.Add(r != null ? r.name : "?"); };
            GameEvents.RoomEntered += onEntered;
            float totalWeight = entries.Sum(e => e.Weight);
            float waveSize = ReferenceWaveSize * mix.EnemyCountMultiplier;
            var runs = new List<float>();
            var aloneRuns = new List<(string name, List<float> damages)>();
            for (int run = 0; run < ReferenceRuns; run++)
            {
                float perEnemy = 0f;
                var parts = new List<string>();
                for (int e = 0; e < entries.Count; e++)
                {
                    EnemyMixData.Entry entry = entries[e];
                    currentStep = $"{tag} standing still: reference run {run + 1} of {ReferenceRuns}, {entry.Enemy.name}";
                    PlacePlayer(playerAt);
                    GameObject enemy = Instantiate(entry.Enemy, at, Quaternion.identity, room.transform);
                    string name = enemy.TryGetComponent(out EnemyBase ai) && ai.Data != null ? ai.Data.DisplayName : entry.Enemy.name;
                    if (ai != null)
                    {
                        ai.SetHomeRoom(room.gameObject);
                        ai.SetDamageMultiplier(mix.DamageMultiplier);
                    }
                    if (enemy.TryGetComponent(out Health health))
                        health.SetMaxHealth(health.Max * mix.HealthMultiplier);
                    Stood stood = default;
                    yield return StandStill(s => stood = s, enemy);
                    maxDrift = Mathf.Max(maxDrift, Vector2.Distance(player.position, playerAt));
                    if (enemy != null)
                        Destroy(enemy); // quietly: no kill, no credits
                    yield return null;
                    perEnemy += stood.Damage * entry.Weight / totalWeight;
                    parts.Add($"{name} {stood.Damage:0} ({stood.Hits} hits, {stood.ContactHits} touches)");
                    if (run == 0)
                        aloneRuns.Add((name, new List<float>()));
                    aloneRuns[e].damages.Add(stood.Damage);
                }
                runs.Add(perEnemy * waveSize);
                Log($"DIFFICULTY {tag} reference run {run + 1} of {ReferenceRuns}: {perEnemy * waveSize:0} damage; one at a time: {string.Join(", ", parts)}");
            }
            GameEvents.RoomEntered -= onEntered;
            PlacePlayer(playerWas);
            Release(hold);
            currentStep = stepWas;
            Check(maxDrift <= ReferenceHoldTolerance && roomsEntered.Count == 0 && !GamePause.IsPaused,
                $"{tag} standing still: the player stayed at his spot in {room.name} for all {ReferenceRuns} runs (moved at most " +
                $"{maxDrift:0.00} units, nearest door {nearestDoor:0.0} units away, other rooms entered: " +
                $"{(roomsEntered.Count > 0 ? string.Join(", ", roomsEntered) : "none")}, paused: {GamePause.IsPaused})");
            standingStillRuns[level] = runs;
            standingStill[level] = Median(runs);
            Log($"DIFFICULTY {tag} standing still {PressureSeconds:0} s vs the reference first wave ({waveSize:0.##} enemies by mix weight, " +
                $"damage x{mix.DamageMultiplier:0.##}, each from {ReferenceSpawnDistance:0} units): median {standingStill[level]:0} damage of " +
                $"{ReferenceRuns} runs ({string.Join(" / ", runs.Select(r => r.ToString("0")))})");
            // S16: each enemy's median over the runs, so one lucky or unlucky run doesn't make an outlier either.
            CheckOutliers(tag, aloneRuns.Select(a => (a.name, Median(a.damages))).ToList());
        }

        private static float Median(List<float> values)
        {
            if (values == null || values.Count == 0)
                return 0f;
            List<float> sorted = values.OrderBy(v => v).ToList();
            int mid = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) * 0.5f;
        }

        /// <summary>
        /// S14: no enemy of a level's first waves deals more than OutlierMedianRatio x the level's median in the
        /// one-at-a-time test (S13: Content Filter 244 in the Core, the others 72-148), so no single enemy is the spike.
        /// </summary>
        private void CheckOutliers(string tag, List<(string name, float damage)> alone)
        {
            if (alone.Count < 2)
                return;
            float median = Median(alone.Select(a => a.damage).ToList());
            foreach ((string name, float damage) in alone)
                Check(median > 0f ? damage <= median * OutlierMedianRatio : damage <= 0f,
                    $"{tag} standing still: {name} deals {damage:0} alone, at most {OutlierMedianRatio:0.#}x the level's median " +
                    $"({median:0}; x{(median > 0f ? damage / median : 0f):0.00})");
        }

        /// <summary>S17: what HoldPlayer changed, so Release can put it back.</summary>
        private sealed class Hold
        {
            public Rigidbody2D Body;
            public RigidbodyConstraints2D Constraints;
            public readonly List<Door> Locked = new List<Door>();
        }

        /// <summary>
        /// S17: holds the player still for the reference runs: his body frozen (knockback and shoves can't move him; enemy
        /// contact still lands), his movement input off (GamePause.LockPlayerInput: time keeps running) and room 1's open
        /// doors locked (their doorways can't take him to the next room).
        /// </summary>
        private Hold HoldPlayer(Room room)
        {
            var hold = new Hold();
            GameObject player = PlayerLocator.Player;
            if (player != null && player.TryGetComponent(out Rigidbody2D body))
            {
                hold.Body = body;
                hold.Constraints = body.constraints;
                body.linearVelocity = Vector2.zero;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            foreach (Door door in room.Doors)
                if (door != null && !door.IsLocked)
                {
                    door.Lock();
                    hold.Locked.Add(door);
                }
            GamePause.LockPlayerInput(this);
            return hold;
        }

        private void Release(Hold hold)
        {
            GamePause.UnlockPlayerInput(this);
            foreach (Door door in hold.Locked)
                if (door != null)
                    door.Unlock();
            if (hold.Body != null)
            {
                hold.Body.constraints = hold.Constraints;
                hold.Body.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>S17: distance from the point to room's nearest door (its doorway or its entry point).</summary>
        private static float NearestDoor(Room room, Vector2 point)
        {
            float nearest = float.PositiveInfinity;
            foreach (Door door in room.Doors)
                if (door != null)
                    nearest = Mathf.Min(nearest, Vector2.Distance(point, door.transform.position),
                        Vector2.Distance(point, door.EntryPoint.position));
            return nearest;
        }

        /// <summary>
        /// S17: inside the room (its own entry trigger covers the point), ReferenceDoorClearance from its doors, and no door,
        /// floor exit or other room's trigger within that distance.
        /// </summary>
        private static bool SafeSpot(Room room, Collider2D inside, Vector2 point, Transform player)
        {
            if (inside != null && !inside.OverlapPoint(point))
                return false;
            if (NearestDoor(room, point) < ReferenceDoorClearance)
                return false;
            foreach (Collider2D col in Physics2D.OverlapCircleAll(point, ReferenceDoorClearance))
            {
                if (col == null || !col.isTrigger || col.transform.IsChildOf(player))
                    continue;
                if (col.GetComponentInParent<Door>() != null || col.GetComponentInParent<FloorExit>() != null)
                    return false;
                if (col.TryGetComponent(out RoomEntryTrigger trigger) && trigger.GetComponentInParent<Room>() != room)
                    return false;
            }
            return true;
        }

        private static void PlacePlayer(Vector2 at)
        {
            GameObject player = PlayerLocator.Player;
            if (player == null)
                return;
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = at;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = at;
        }

        /// <summary>
        /// S14: a free spot for the player as near room 1's centre as there is, and one ReferenceSpawnDistance away for the
        /// enemy, both inside the room (ReferenceWallMargin from its edge), with nothing solid between them for a body.
        /// </summary>
        private static bool ReferenceSpots(Room room, Transform player, out Vector2 playerAt, out Vector2 enemyAt)
        {
            playerAt = enemyAt = default;
            Bounds bounds = room.WorldBounds;
            Vector2 centre = bounds.center;
            float hx = bounds.extents.x - ReferenceWallMargin, hy = bounds.extents.y - ReferenceWallMargin;
            RoomEntryTrigger own = room.GetComponentInChildren<RoomEntryTrigger>();
            Collider2D inside = own != null ? own.GetComponent<Collider2D>() : null;
            var spots = new List<Vector2>();
            for (float x = -Mathf.Floor(hx); x <= hx; x += 1f)
                for (float y = -Mathf.Floor(hy); y <= hy; y += 1f)
                    spots.Add(centre + new Vector2(x, y));
            foreach (Vector2 p in spots.OrderBy(s => (s - centre).sqrMagnitude))
            {
                if (!FreeAt(p, 0.7f, player) || !SafeSpot(room, inside, p, player))
                    continue;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8f;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 q = p + direction * ReferenceSpawnDistance;
                    if (Mathf.Abs(q.x - centre.x) > hx || Mathf.Abs(q.y - centre.y) > hy || !FreeAt(q, 0.9f, player) ||
                        !SafeSpot(room, inside, q, player))
                        continue;
                    bool clear = true;
                    foreach (RaycastHit2D hit in Physics2D.CircleCastAll(p, 0.6f, direction, ReferenceSpawnDistance))
                        if (hit.collider != null && !hit.collider.transform.IsChildOf(player) && LineOfSight.IsWall(hit.collider))
                            clear = false;
                    if (!clear)
                        continue;
                    playerAt = p;
                    enemyAt = q;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Nothing solid (but the player) within radius of the point.</summary>
        private static bool FreeAt(Vector2 point, float radius, Transform player)
        {
            foreach (Collider2D col in Physics2D.OverlapCircleAll(point, radius))
                if (col != null && !col.isTrigger && !col.transform.IsChildOf(player))
                    return false;
            return true;
        }

        /// <summary>
        /// S14: standing still against the reference first wave, as the seconds a mid build (its expected max HP when the
        /// level starts, no Heat) takes to die: fails outside DeathSecondsMin-Max (Cyberjunk 8+ s, Elden Necklace ~6,
        /// the Core ~5). Out of range, it logs how much the level's enemies' hits would have to change on average; the fix
        /// is per enemy (their damage, contact damage, attack cooldown), not the mix's multiplier. Replaces S13's ratio to
        /// Cyberjunk, which ignored the player's max HP growing.
        /// </summary>
        private void CheckStandingStill()
        {
            var rows = new List<string>();
            var deathSeconds = new List<(int level, float seconds)>();
            for (int level = 1; level <= LevelCount; level++)
            {
                int i = Mathf.Clamp(level - 1, 0, DeathSecondsMin.Length - 1);
                string band = float.IsPositiveInfinity(DeathSecondsMax[i]) ? $"{DeathSecondsMin[i]:0}+ s" : $"{DeathSecondsMin[i]:0}-{DeathSecondsMax[i]:0} s";
                if (!standingStill.TryGetValue(level, out float damage) || !midMaxHealth.TryGetValue(level, out float hp))
                {
                    Check(false, $"difficulty curve: L{level} standing still measured against the reference first wave");
                    continue;
                }
                float seconds = damage > 0f ? hp * PressureSeconds / damage : float.PositiveInfinity;
                bool inBand = seconds >= DeathSecondsMin[i] && seconds <= DeathSecondsMax[i];
                string change = inBand || float.IsPositiveInfinity(seconds) ? "" : $"; its enemies' hits would need x{seconds / DeathSecondsTarget[i]:0.##} on average for ~{DeathSecondsTarget[i]:0} s";
                string live = liveStandingStill.TryGetValue(level, out float l) && l > 0f ? $"; live first wave {l:0} ({hp * PressureSeconds / l:0.0} s)" : "";
                string each = standingStillRuns.TryGetValue(level, out List<float> runs) && runs.Count > 1
                    ? $" (runs: {string.Join(" / ", runs.Select(r => r > 0f ? (hp * PressureSeconds / r).ToString("0.0") : "-"))} s)"
                    : "";
                string row = $"L{level} median {damage:0} damage in {PressureSeconds:0} s vs {hp:0} HP -> dies in {seconds:0.0} s{each} (target {band}){change}";
                rows.Add(row + live);
                deathSeconds.Add((level, seconds));
                Check(inBand, $"difficulty curve: standing still against L{level}'s reference first wave, a mid build ({hp:0} HP, no Heat) " +
                              $"dies in {seconds:0.0} s, median of {ReferenceRuns}{each} (target {band})");
            }
            Log($"DIFFICULTY time to die standing still by level (a mid build's max HP, no Heat): {string.Join(" | ", rows)}");
            // S16: the bands overlap now (8+, 5-8, 4-7), so the order is its own check: each level kills faster than the last.
            for (int k = 1; k < deathSeconds.Count; k++)
            {
                (int before, float slower) = deathSeconds[k - 1];
                (int after, float faster) = deathSeconds[k];
                Check(faster < slower, $"difficulty curve: L{after} kills faster than L{before} standing still ({faster:0.0} s < {slower:0.0} s)");
            }
        }

        /// <summary>
        /// Takes every upgrade in the floor's pool (UpgradeManager.Apply, same as picking it) and checks each kind of
        /// special effect once, against the first wave of the combat room the player is in.
        /// </summary>
        private IEnumerator TestUpgradeEffects(string tag)
        {
            var manager = FindAnyObjectByType<UpgradeManager>();
            FloorData floor = startedFloor;
            int poolSize = floor != null ? floor.TechUpgrades.Count + floor.FragmentUpgrades.Count : 0;
            Check(poolSize >= 20 && poolSize <= 25, $"{tag} upgrade pool has 20-25 upgrades ({poolSize})");
            if (manager == null || floor == null)
                yield break;

            GameObject player = PlayerLocator.Player;
            Health health = PlayerLocator.PlayerHealth;
            var holder = player.GetComponent<PlayerStatsHolder>();
            float maxBefore = health.Max;
            foreach (UpgradeData u in floor.TechUpgrades)
                manager.Apply(u);
            foreach (UpgradeData u in floor.FragmentUpgrades)
                manager.Apply(u);
            yield return null;
            Check(RunStats.Current.Upgrades.Count >= poolSize, $"{tag} took all {poolSize} upgrades");
            TestStacking(tag, manager, floor);
            Check(health.Max > maxBefore, $"{tag} max HP went up ({maxBefore} -> {health.Max})");
            Check(holder.Stats.Get(StatType.ProjectileHoming) > 0f, $"{tag} bullets home (Smart-ish Link)");

            // Wait for the first wave, then hit an enemy the way the player's weapons do (a crit).
            float waveDeadline = Time.realtimeSinceStartup + 6f;
            EnemyBase target = null;
            while (target == null && Time.realtimeSinceStartup < waveDeadline)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                foreach (EnemyBase e in FindObjectsByType<EnemyBase>())
                    if (e.TryGetComponent(out Health h) && !h.IsDead && h.Current > 15f)
                        target = e;
            }
            Check(target != null, $"{tag} an enemy to test on-hit effects on");
            if (target != null)
            {
                // Lose a little HP first (the invincibility lock is lifted for a moment) so the heals can show.
                health.ReleaseInvincibilityLock();
                health.TakeDamage(new DamageInfo(health.Max * 0.5f, Team.Enemy));
                health.AddInvincibilityLock();
                float hpBefore = health.Current;
                var enemyHealth = target.GetComponent<Health>();
                Health neighbour = null;
                foreach (EnemyBase e in FindObjectsByType<EnemyBase>())
                    if (e != target && e.TryGetComponent(out Health h) && !h.IsDead &&
                        Vector2.Distance(e.transform.position, target.transform.position) < 3.5f)
                        neighbour = h;
                float neighbourBefore = neighbour != null ? neighbour.Current : 0f;
                enemyHealth.TakeDamage(new DamageInfo(1f, Team.Player, player, Vector2.right, 0f, true));
                if (neighbour != null)
                    Check(neighbour.Current < neighbourBefore, $"{tag} hit chained to a nearby enemy (Mono-Wi-Fi)");
                else
                    Log($"{tag} no second enemy close enough to check the chain hit (skipped)");
                Check(target.GetComponent<BleedStatus>() != null, $"{tag} hit made the enemy bleed (Creeks of Ketchup)");
                Check(health.Current > hpBefore, $"{tag} critical hit healed ({hpBefore:0} -> {health.Current:0}) (Assassin's Crimson Spork)");

                var flask = player.GetComponent<PlayerFlask>();
                float beforeFlask = health.Current;
                Check(flask != null && flask.MaxCharges >= 1 && flask.TryDrink() && health.Current > beforeFlask,
                    $"{tag} flask drunk ({beforeFlask:0} -> {health.Current:0}) (Flask of Mild Sadness)");
            }

            var dash = player.GetComponent<PlayerDash>();
            Check(dash != null && dash.TryDash(), $"{tag} dashed");
            yield return null;
            Check(Time.timeScale < 1f && GamePause.NormalTimeScale < 1f, $"{tag} dash slowed time to {Time.timeScale:0.00} (Sandwichvistan)");
            Check(PlayerLocator.PlayerHidden, $"{tag} dash hid the player from enemies (Bloodhound's Shuffle)");
            yield return new WaitForSecondsRealtime(2f);
            Check(Mathf.Approximately(GamePause.NormalTimeScale, 1f) && !PlayerLocator.PlayerHidden,
                $"{tag} slow motion and hiding wore off");
            yield return TestDashEffectReturns(tag, dash, player.GetComponent<PlayerUpgradeEffects>());
        }

        /// <summary>S19 item 4: how long the dash chain runs, and the most of it slow motion / hiding may cover.</summary>
        private const float DashChainSeconds = 12f, DashChainMaxShare = 0.5f;

        /// <summary>
        /// S19 item 4: chaining dashes (Sandwichvistan + Bloodhound's Shuffle) has diminishing returns. The player is
        /// frozen in place and dashes whenever a charge is ready for DashChainSeconds: the first dash gets the full slow
        /// and hide, later ones get less, and neither covers more than DashChainMaxShare of the time.
        /// </summary>
        private IEnumerator TestDashEffectReturns(string tag, PlayerDash dash, PlayerUpgradeEffects effects)
        {
            GameObject player = PlayerLocator.Player;
            if (dash == null || effects == null || player == null || !player.TryGetComponent(out Rigidbody2D body))
            {
                Check(false, $"{tag} a player with a dash and upgrade effects for the diminishing-returns check");
                yield break;
            }
            RigidbodyConstraints2D constraints = body.constraints;
            body.linearVelocity = Vector2.zero;
            body.constraints = RigidbodyConstraints2D.FreezeAll; // dashing, but going nowhere (no room triggers)
            effects.ForgetRecentDashEffects();
            var slows = new List<float>();
            var hides = new List<float>();
            float firstSlowWanted = 0f, firstHideWanted = 0f, slowTime = 0f, hiddenTime = 0f, total = 0f;
            float until = Time.realtimeSinceStartup + DashChainSeconds;
            while (Time.realtimeSinceStartup < until && player != null)
            {
                if (!dash.IsDashing && dash.ChargesReady > 0 && dash.TryDash())
                {
                    if (slows.Count == 0)
                    {
                        firstSlowWanted = effects.LastSlowWanted;
                        firstHideWanted = effects.LastHideWanted;
                    }
                    slows.Add(effects.LastSlowGranted);
                    hides.Add(effects.LastHideGranted);
                }
                yield return null;
                float dt = Time.unscaledDeltaTime;
                total += dt;
                if (GamePause.NormalTimeScale < 1f)
                    slowTime += dt;
                if (PlayerLocator.PlayerHidden)
                    hiddenTime += dt;
            }
            if (body != null)
            {
                body.constraints = constraints;
                body.linearVelocity = Vector2.zero;
            }
            string Grants(List<float> g) => string.Join(", ", g.Select(x => x.ToString("0.00")));
            Log($"{tag} dash chain ({slows.Count} dashes in {total:0.0} s): slow motion given {Grants(slows)} s (wanted " +
                $"{firstSlowWanted:0.00}); hide given {Grants(hides)} s (wanted {firstHideWanted:0.00})");
            Check(slows.Count >= 4 && slows[0] >= firstSlowWanted - 0.01f && hides[0] >= firstHideWanted - 0.01f,
                $"{tag} the first dash of a chain gets the full slow motion and hide ({slows.Count} dashes; " +
                $"{(slows.Count > 0 ? slows[0] : 0f):0.00} of {firstSlowWanted:0.00} s, {(hides.Count > 0 ? hides[0] : 0f):0.00} of {firstHideWanted:0.00} s)");
            Check(slows.Count >= 4 && slows.Min() < firstSlowWanted * 0.5f && hides.Min() < firstHideWanted * 0.5f,
                $"{tag} chained dashes get diminishing returns (shortest slow {(slows.Count > 0 ? slows.Min() : 0f):0.00} s, " +
                $"shortest hide {(hides.Count > 0 ? hides.Min() : 0f):0.00} s; want under half the full length)");
            Check(total > 1f && slowTime <= total * DashChainMaxShare && hiddenTime <= total * DashChainMaxShare,
                $"{tag} dash chaining can't cover most of a fight: slowed {slowTime:0.0} s and hidden {hiddenTime:0.0} s of " +
                $"{total:0.0} s (at most {DashChainMaxShare:P0})");
            float wait = Time.realtimeSinceStartup + 3f;
            while ((GamePause.NormalTimeScale < 1f || PlayerLocator.PlayerHidden) && Time.realtimeSinceStartup < wait)
                yield return null;
            effects.ForgetRecentDashEffects(); // later checks (the fire-rate test) start with full effects
        }

        // ---------- Playtest fixes ----------

        /// <summary>
        /// Knives in hand, a test wall between the player and a test target in the aim direction: the swing must do
        /// no damage. Then without the wall the same swing must hit (so the test itself works).
        /// </summary>
        private IEnumerator TestMeleeThroughWall(string tag, Room room)
        {
            GameObject player = PlayerLocator.Player;
            var loadout = player.GetComponent<PlayerLoadout>();
            var melee = player.GetComponent<PlayerMelee>();
            var aim = player.GetComponent<PlayerAim>();
            int knives = IndexOfMelee(loadout);
            if (knives < 0 || melee == null || aim == null)
            {
                Check(false, $"{tag} melee weapon to test walls with");
                yield break;
            }
            Vector2 spot = FreeSpot(room, 2.5f);
            Teleport(player, spot);
            loadout.Equip(knives);
            yield return null;
            yield return null; // aim updates from the new position

            Vector2 dir = aim.AimDirection;
            var target = new GameObject("[Smoke] Target");
            target.transform.position = spot + dir * 1.35f;
            target.AddComponent<CircleCollider2D>().radius = 0.4f;
            var targetHealth = target.AddComponent<Health>();
            var wall = new GameObject("[Smoke] Wall");
            wall.transform.position = spot + dir * 0.75f;
            wall.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.3f, 3f);
            Physics2D.SyncTransforms();
            yield return null; // Health.Awake / Start

            dir = aim.AimDirection;
            target.transform.position = spot + dir * 1.35f;
            wall.transform.position = spot + dir * 0.75f;
            wall.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            Teleport(player, spot);
            Physics2D.SyncTransforms();
            float before = targetHealth.Current;
            melee.Swing();
            Check(Mathf.Approximately(targetHealth.Current, before),
                $"{tag} melee hit through a wall does no damage ({before:0} -> {targetHealth.Current:0})");

            Destroy(wall);
            yield return null;
            dir = aim.AimDirection;
            target.transform.position = spot + dir * 1.35f;
            Teleport(player, spot);
            Physics2D.SyncTransforms();
            before = targetHealth.Current;
            melee.Swing();
            Check(targetHealth.Current < before, $"{tag} same swing without the wall hits ({before:0} -> {targetHealth.Current:0})");

            Destroy(target);
            loadout.Equip(0);
            yield return null;
        }

        /// <summary>
        /// Two tanks of this level; a front hit (a real Debugger bullet) on tank A. At that moment A's shield must
        /// flash and B's must not; B must take no damage. Then a front hit on B flashes B's shield.
        /// </summary>
        private IEnumerator TestTankShields(string tag, Room room)
        {
            GameObject prefab = null;
            if (startedFloor != null)
                foreach (GameObject e in startedFloor.EnemyPool)
                    if (e != null && e.GetComponent<TankEnemy>() != null)
                        prefab = e;
            GameObject player = PlayerLocator.Player;
            var loadout = player.GetComponent<PlayerLoadout>();
            GameObject bullet = loadout != null && loadout.Weapons.Count > 0 ? loadout.Weapons[0].ProjectilePrefab : null;
            if (prefab == null || bullet == null)
            {
                Check(false, $"{tag} a tank enemy and the Debugger's bullet to test shields with");
                yield break;
            }

            Vector2 spot = FreeSpot(room, 3.5f);
            Teleport(player, spot + Vector2.down * 3f);
            var a = Instantiate(prefab, spot + Vector2.left * 1.6f, Quaternion.identity).GetComponent<TankEnemy>();
            var b = Instantiate(prefab, spot + Vector2.right * 1.6f, Quaternion.identity).GetComponent<TankEnemy>();
            yield return null;
            yield return null; // Start: they face the player

            SpriteRenderer shieldA = ShieldOf(a), shieldB = ShieldOf(b);
            Health healthA = a.GetComponent<Health>(), healthB = b.GetComponent<Health>();
            Color restA = shieldA != null ? shieldA.color : Color.clear;
            Color restB = shieldB != null ? shieldB.color : Color.clear;
            float hpB = healthB.Current;
            bool aFlashed = false, bFlashedOnA = false;
            int bHits = 0;
            void OnA(DamageInfo _)
            {
                aFlashed = shieldA != null && shieldA.color != restA;
                bFlashedOnA = shieldB != null && shieldB.color != restB;
            }
            void OnB(DamageInfo _) => bHits++;
            healthA.Damaged += OnA;
            healthB.Damaged += OnB;

            // A real player bullet flying into A's shield.
            Vector2 from = (Vector2)a.transform.position + a.Facing * 2.2f;
            Projectile shot = ProjectilePool.Spawn(bullet, from);
            shot.Launch(new DamageInfo(8f, Team.Player, player, -a.Facing, 0f), -a.Facing * 20f, 1f);
            float deadline = Time.realtimeSinceStartup + 1.5f;
            while (healthA.Current >= healthA.Max && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
            healthA.Damaged -= OnA;
            healthB.Damaged -= OnB;

            Check(healthA.Current < healthA.Max && aFlashed, $"{tag} front hit on tank A flashed A's shield (A hp {healthA.Current:0}/{healthA.Max:0})");
            Check(!bFlashedOnA, $"{tag} hitting tank A's shield doesn't flash tank B's shield");
            Check(bHits == 0 && Mathf.Approximately(healthB.Current, hpB), $"{tag} tank B took no damage ({bHits} hits)");

            bool bFlashed = false;
            void OnB2(DamageInfo _) => bFlashed = shieldB != null && shieldB.color != restB;
            healthB.Damaged += OnB2;
            healthB.TakeDamage(new DamageInfo(8f, Team.Player, player, -b.Facing, 0f));
            healthB.Damaged -= OnB2;
            Check(bFlashed, $"{tag} a front hit on tank B flashes B's own shield");

            // The shield breaks after enough front hits; then front hits land in full and the shield is gone.
            for (int i = 0; i < 80 && !a.ShieldBroken && !healthA.IsDead; i++) // 6x HP shield: ~54 hits of 10
                healthA.TakeDamage(new DamageInfo(10f, Team.Player, player, -a.Facing, 0f));
            Check(a.ShieldBroken && !healthA.IsDead, $"{tag} tank A's shield breaks from front hits (A hp {healthA.Current:0}/{healthA.Max:0})");
            yield return new WaitForSecondsRealtime(0.3f);
            float hpBeforeFull = healthA.Current;
            healthA.TakeDamage(new DamageInfo(10f, Team.Player, player, -a.Facing, 0f));
            Check(Mathf.Approximately(hpBeforeFull - healthA.Current, 10f) && (shieldA == null || !shieldA.enabled),
                $"{tag} with its shield broken, a front hit deals full damage ({hpBeforeFull:0} -> {healthA.Current:0}) and the shield is hidden");

            healthA.Kill();
            healthB.Kill();
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>
        /// Debugger in hand, full magazine: time between the starts of consecutive bursts (the median of up to
        /// FireRateSamples), normally and right after a dash with Sandwichvistan (slow motion). Measured on the player's
        /// clock, which runs at real-time speed in slow motion but stops during hit-stop (a bullet hitting an enemy),
        /// and the median ignores a single frame hitch: one real-time sample once read 0.439 s for a 0.247 s fire rate.
        /// Checks: the clock runs at 1 / time scale in slow motion (so player-clock seconds are real seconds there),
        /// the two medians match within FireRateTolerance (a weapon timed on game time would take twice as long in
        /// slow motion), and the bullets keep their full real-time speed. Real-time medians are logged too.
        /// </summary>
        private IEnumerator TestSlowMotionFireRate(string tag)
        {
            GameObject player = PlayerLocator.Player;
            var loadout = player.GetComponent<PlayerLoadout>();
            var weapon = player.GetComponent<PlayerWeapon>();
            var dash = player.GetComponent<PlayerDash>();
            loadout.Equip(0);
            yield return null;
            if (weapon == null || weapon.Weapon == null || weapon.Weapon.Kind != WeaponKind.Ranged || dash == null)
            {
                Check(false, $"{tag} Debugger and dash to test slow motion with");
                yield break;
            }

            yield return FullMagazine(weapon);
            BurstIntervals normal = null;
            yield return MeasureBurstIntervals(weapon, false, v => normal = v);

            yield return FullMagazine(weapon);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (dash.ChargesReady <= 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (player.TryGetComponent(out PlayerUpgradeEffects effects))
                effects.ForgetRecentDashEffects(); // S19 item 4: a full-length slow
            dash.TryDash();
            yield return null;
            float timeScale = GamePause.NormalTimeScale;
            bool slowed = timeScale < 1f;
            float clockRate = PlayerClock.Multiplier * timeScale; // player seconds per real second (hit-stop aside)
            BurstIntervals slow = null;
            float bulletSpeed = -1f;
            yield return MeasureBurstIntervals(weapon, true, v => slow = v, speed => bulletSpeed = speed);
            Check(slowed, $"{tag} Sandwichvistan slow motion on for the fire-rate test (time scale {timeScale:0.00})");
            Check(slowed && Mathf.Abs(clockRate - 1f) <= 0.01f,
                $"{tag} player clock runs at real-time speed in slow motion (x{PlayerClock.Multiplier:0.00} at time scale {timeScale:0.00})");
            float normalMedian = normal.PlayerMedian, slowMedian = slow.PlayerMedian;
            Check(normal.Count >= 2 && slow.Count >= 2 && Mathf.Abs(slowMedian - normalMedian) <= normalMedian * FireRateTolerance,
                $"{tag} fire rate during Sandwichvistan matches normal (median {normalMedian:0.000}s vs {slowMedian:0.000}s between " +
                $"bursts on the player clock, {normal.Count} vs {slow.Count} samples; real time {normal.RealMedian:0.000}s vs {slow.RealMedian:0.000}s)");
            float wanted = weapon.Weapon.ProjectileSpeed;
            Check(bulletSpeed > 0f && Mathf.Abs(bulletSpeed - wanted) <= wanted * 0.1f,
                $"{tag} player bullets keep full speed in slow motion ({bulletSpeed:0.0} of {wanted:0.0} units/s real time)");

            deadline = Time.realtimeSinceStartup + 3f;
            while (GamePause.NormalTimeScale < 1f && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        private static IEnumerator FullMagazine(PlayerWeapon weapon)
        {
            // A burst may still be firing (reload is refused until it ends), so keep asking.
            float deadline = Time.realtimeSinceStartup + 5f;
            while (weapon.Ammo < weapon.Weapon.MagazineSize && Time.realtimeSinceStartup < deadline)
            {
                weapon.TryReload();
                yield return null;
            }
        }

        /// <summary>Seconds between the starts of consecutive bursts, on the player clock and in real time.</summary>
        private sealed class BurstIntervals
        {
            public readonly List<float> Player = new List<float>();
            public readonly List<float> Real = new List<float>();
            public int Count => Player.Count;
            public float PlayerMedian => Median(Player);
            public float RealMedian => Median(Real);

            private static float Median(List<float> values)
            {
                if (values.Count == 0)
                    return -1f;
                var sorted = new List<float>(values);
                sorted.Sort();
                int mid = sorted.Count / 2;
                return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) * 0.5f;
            }
        }

        private const int FireRateSamples = 3;          // a 12-round magazine of 3-round bursts gives 3 intervals
        private const float FireRateTolerance = 0.15f;  // frame steps are ~7% of a 0.25 s interval at 60 fps

        /// <summary>
        /// Holds the trigger (TryFire every frame) until FireRateSamples burst-to-burst intervals are measured, the
        /// time runs out or (slowMotionOnly) slow motion ends. An interval across a reload isn't counted.
        /// </summary>
        private static IEnumerator MeasureBurstIntervals(PlayerWeapon weapon, bool slowMotionOnly, System.Action<BurstIntervals> result,
                                                         System.Action<float> bulletRealSpeed = null)
        {
            var intervals = new BurstIntervals();
            float lastPlayer = -1f, lastReal = -1f;
            bool fired = false;
            // Bullets already flying (from before slow motion) only get their new speed at their next physics step;
            // sample only bullets fired during this measurement.
            var older = new HashSet<Projectile>();
            foreach (Projectile p in FindObjectsByType<Projectile>())
                if (p.isActiveAndEnabled)
                    older.Add(p);
            float speed = -1f;
            float deadline = Time.realtimeSinceStartup + 4f;
            while (intervals.Count < FireRateSamples && Time.realtimeSinceStartup < deadline &&
                   (!slowMotionOnly || GamePause.NormalTimeScale < 1f))
            {
                if (weapon.TryFire())
                {
                    if (lastPlayer >= 0f)
                    {
                        intervals.Player.Add(PlayerClock.Time - lastPlayer);
                        intervals.Real.Add(Time.realtimeSinceStartup - lastReal);
                    }
                    lastPlayer = PlayerClock.Time;
                    lastReal = Time.realtimeSinceStartup;
                    fired = true;
                }
                else if (weapon.IsReloading)
                    lastPlayer = -1f;
                if (speed < 0f && fired)
                    foreach (Projectile p in FindObjectsByType<Projectile>())
                        if (p.isActiveAndEnabled && !older.Contains(p) && p.Team == Team.Player && p.TryGetComponent(out Rigidbody2D rb) &&
                            rb.linearVelocity.sqrMagnitude > 0.01f)
                        {
                            speed = rb.linearVelocity.magnitude * Time.timeScale; // world units per real second
                            break;
                        }
                yield return null;
            }
            result(intervals);
            bulletRealSpeed?.Invoke(speed);
        }

        private static int IndexOfMelee(PlayerLoadout loadout)
        {
            if (loadout == null)
                return -1;
            for (int i = 0; i < loadout.Weapons.Count; i++)
                if (loadout.Weapons[i] != null && loadout.Weapons[i].Kind == WeaponKind.Melee)
                    return i;
            return -1;
        }

        private static SpriteRenderer ShieldOf(TankEnemy tank)
        {
            Transform shield = tank.transform.Find("Shield");
            return shield != null ? shield.GetComponent<SpriteRenderer>() : null;
        }

        /// <summary>A spot in the room with no solid collider (other than the player) within radius.</summary>
        private static Vector2 FreeSpot(Room room, float radius)
        {
            Vector2 center = room.transform.position;
            Bounds bounds = room.WorldBounds;
            if (bounds.size.sqrMagnitude > 0.01f)
                center = bounds.center;
            Transform player = PlayerLocator.Player != null ? PlayerLocator.Player.transform : null;
            for (int ring = 0; ring < 6; ring++)
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4f;
                    Vector2 p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring * 1.5f;
                    bool free = true;
                    foreach (Collider2D col in Physics2D.OverlapCircleAll(p, radius))
                        if (!col.isTrigger && (player == null || !col.transform.IsChildOf(player)))
                            free = false;
                    if (free)
                        return p;
                }
            return center;
        }

        // ---------- Rooms, stacking, HUD ----------

        /// <summary>Every room of this floor: each door, entry point and spawn reachable by the player's collider.</summary>
        private void CheckRoomsWalkable(string tag, FloorGenerator generator)
        {
            float radius = 0.45f;
            foreach (Collider2D col in PlayerLocator.Player.GetComponentsInChildren<Collider2D>())
                if (!col.isTrigger)
                {
                    radius = Mathf.Min(col.bounds.extents.x, col.bounds.extents.y);
                    break;
                }
            Physics2D.SyncTransforms();
            var bad = new List<string>();
            foreach (Room room in generator.AllRooms)
                foreach (string problem in RoomReachability.Check(room, radius))
                    bad.Add($"{room.name}: {problem}");
            foreach (string b in bad)
                Log($"{tag} unreachable: {b}");
            Check(bad.Count == 0, $"{tag} all {generator.Rooms.Count} rooms walkable by the player's collider (radius {radius:0.00}): every door, entry point and spawn reachable ({bad.Count} problems)");
        }

        /// <summary>
        /// Door icons on every connected door (one pointing at the boss room); the minimap shows the start room and its known
        /// neighbours only, until the Hand-Drawn Map (RevealFloor) is taken, then every room.
        /// </summary>
        private void CheckDoorIconsAndMinimap(string tag, FloorGenerator generator, bool before)
        {
            var minimap = FindAnyObjectByType<MinimapView>();
            var icons = FindAnyObjectByType<DoorIcons>();
            RoomType end = generator.LastRoom != null ? generator.LastRoom.Type : RoomType.Boss; // exit room on a room floor
            Check(icons != null && icons.IconCount >= generator.Rooms.Count - 1 && icons.CountOf(end) == 1 &&
                  icons.CountOf(RoomType.Combat) > 0, $"{tag} door icons show the room type behind each door ({icons?.IconCount} icons, one {end})");
            if (before)
            {
                Check(minimap != null && minimap.CellCount == generator.AllRooms.Count && minimap.ShownCount >= 2 &&
                      minimap.ShownCount < minimap.CellCount && !minimap.RevealAll,
                    $"{tag} minimap: current room and known neighbours only ({minimap?.ShownCount}/{minimap?.CellCount})");
            }
            else
            {
                Check(minimap != null && minimap.RevealAll && minimap.ShownCount == minimap.CellCount,
                    $"{tag} Hand-Drawn Map reveals every room on the minimap ({minimap?.ShownCount}/{minimap?.CellCount})");
            }
        }

        /// <summary>Every stats line fits the window (no wrapping); upgrades show whole names then "+N more", never cut.</summary>
        private void CheckStatsFit(RunEndScreen screen, string stats)
        {
            string plain = System.Text.RegularExpressions.Regex.Replace(stats, "<[^>]+>", "");
            int longest = 0;
            string upgradesLine = "";
            foreach (string line in plain.Split('\n'))
            {
                longest = Mathf.Max(longest, line.Length);
                if (line.StartsWith("upgrades"))
                    upgradesLine = line;
            }
            int max = screen != null ? screen.MaxStatsLineChars : 70;
            Check(longest <= max, $"run end stats: every line fits ({longest} <= {max} chars)");
            Check(upgradesLine.Contains("more") && !upgradesLine.Contains("...") && upgradesLine.TrimEnd().EndsWith("more;"),
                $"upgrades line: whole names, then '+N more' ('{upgradesLine}')");
        }

        /// <summary>
        /// Fragment rooms (#40): 1-2 side rooms off the main path; normal offers never include imagination upgrades. Both
        /// levels leave first: nothing changes, and walking back in offers the same cards (S5 playtest). pick (Level 1):
        /// 2 imagination upgrades as human lines; picking one raises suspicion and FragmentCollected (tier 1 line). Not
        /// pick (Level 2): the floor's imagination pool is emptied on purpose first, so the room offers the fallback cards
        /// (S6); taking rest heals with no suspicion. Either way the fragment is gone and the room is spent after.
        /// </summary>
        private IEnumerator TestFragmentRoom(string tag, FloorGenerator generator, bool pick)
        {
            Check(generator.SideRooms.Count >= 1 && generator.SideRooms.Count <= 2 && !ContainsRoom(generator.Rooms, generator.SideRooms[0]) &&
                  generator.SideRooms[0].Type == RoomType.Reward, $"{tag} 1-2 fragment rooms off the main path ({generator.SideRooms.Count})");
            var manager = FindAnyObjectByType<UpgradeManager>();
            bool imaginationOffered = false;
            for (int i = 0; i < 25 && manager != null; i++)
                foreach (UpgradeData u in manager.CreateOffer())
                    imaginationOffered |= u.Pool == UpgradePool.Imagination;
            manager?.ClearOffer();
            Check(!imaginationOffered, $"{tag} imagination upgrades never show up after combat rooms");
            var notOne = new List<string>();
            foreach (UpgradeData u in startedFloor.FragmentUpgrades)
                if (u != null && u.SuspicionCost != 1)
                    notOne.Add($"{u.DisplayName} ({u.SuspicionCost})");
            Check(startedFloor.FragmentUpgrades.Count > 0 && notOne.Count == 0,
                $"{tag} every fragment raises suspicion by exactly 1 ({(notOne.Count == 0 ? "all 1" : string.Join(", ", notOne))})");
            var screen = FindAnyObjectByType<FragmentScreen>();
            if (generator.SideRooms.Count == 0 || screen == null)
            {
                Check(false, $"{tag} a fragment room and its screen");
                yield break;
            }
            if (!pick)
                yield return EmptyImaginationPool(tag, manager); // Level 2: the fallback, on purpose (S6)
            int suspicionBefore = RunStats.Current.Suspicion, fragmentsBefore = RunStats.Current.FragmentsCollected;
            int changes = 0;
            void OnChanged(int _) => changes++;
            GameEvents.SuspicionChanged += OnChanged;
            Room room = generator.SideRooms[0];
            var visual = room.GetComponentInChildren<Game.Art.FragmentVisual>(true);
            MovePlayerInto(room);
            yield return MetaSmokeFlow.WaitFor(() => screen.IsOpen, 3f);
            int available = 0;
            foreach (UpgradeData u in startedFloor.FragmentUpgrades)
                if (u != null && RunStats.Current.CountOf(u) < u.MaxStacks)
                    available++;
            int expected = Mathf.Min(2, available);
            bool human = screen.Offer.Count == expected;
            foreach (UpgradeData u in screen.Offer)
                human &= u.Pool == UpgradePool.Imagination && !u.CodeLine.Contains(";");
            Check(screen.IsOpen && Time.timeScale == 0f && human,
                $"{tag} fragment room offers {expected} imagination upgrades as human lines ({screen.Offer.Count}; {available} not taken yet)");
            Check(screen.ChoiceCount > 0 && screen.HeadingShown,
                $"{tag} fragment room never opens empty: \"take one?\" over {screen.ChoiceCount} cards");
            if (pick)
                Check(available > 0 && !screen.ShowingFallback && screen.ChoiceCount == expected,
                    $"{tag} imagination left ({available}): no fallback ({screen.ChoiceCount} cards)");
            else
                Check(available == 0 && screen.ShowingFallback && screen.ChoiceCount == (screen.FallbackCredits > 0 ? 2 : 1),
                    $"{tag} nothing left to imagine (emptied on purpose): the room offers the fallback instead " +
                    $"({screen.ChoiceCount} cards: rest{(screen.FallbackCredits > 0 ? $", payday +{screen.FallbackCredits}" : "")})");
            yield return Screenshot(pick ? "fragment_room" : "fragment_room_fallback");

            // Leaving takes nothing; the room keeps its offer and opens again (S5 playtest).
            var before = new List<UpgradeData>(screen.Offer);
            int cardsBefore = screen.ChoiceCount;
            bool fallbackBefore = screen.ShowingFallback;
            screen.Leave();
            Check(!screen.IsOpen && RunStats.Current.Suspicion == suspicionBefore && changes == 0 && Time.timeScale > 0f,
                $"{tag} leave() takes nothing and suspicion stays {suspicionBefore}");
            MovePlayerInto(generator.StartRoom);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!screen.IsOpen && visual != null && visual.gameObject.activeSelf,
                $"{tag} out of the fragment room: the fragment is still there (nothing taken)");
            MovePlayerInto(room);
            yield return MetaSmokeFlow.WaitFor(() => screen.IsOpen, 3f);
            bool same = screen.Offer.Count == before.Count && screen.ChoiceCount == cardsBefore && screen.ShowingFallback == fallbackBefore;
            for (int i = 0; same && i < before.Count; i++)
                same &= screen.Offer[i] == before[i];
            Check(screen.IsOpen && same && cardsBefore > 0 && visual.gameObject.activeSelf && RunStats.Current.Suspicion == suspicionBefore,
                $"{tag} left without taking one: walking back in offers the same {cardsBefore} cards again" +
                $"{(fallbackBefore ? " (the fallback)" : "")}, fragment still there, suspicion still {RunStats.Current.Suspicion}");
            if (!screen.IsOpen)
            {
                GameEvents.SuspicionChanged -= OnChanged;
                yield break;
            }

            if (pick)
            {
                UpgradeData chosen = screen.Offer[0];
                screen.Pick(0);
                yield return null;
                Check(!screen.IsOpen && RunStats.Current.CountOf(chosen) == 1 && RunStats.Current.FragmentsCollected == fragmentsBefore + 1 &&
                      RunStats.Current.Suspicion == suspicionBefore + chosen.SuspicionCost && changes == 1,
                    $"{tag} picking {chosen.DisplayName}: FragmentCollected, suspicion {suspicionBefore} -> {RunStats.Current.Suspicion}");
                yield return MetaSmokeFlow.WaitFor(() => dialoguesSeen.Contains("suspicion-tier-1"), 3f);
                Check(suspicionBefore > 0 || dialoguesSeen.Contains("suspicion-tier-1"), $"{tag} ASSIST's tier 1 warning plays");
                // S8 item 5: the fragment is a trace a real person left in the files; his line for it plays.
                var fragmentLines = FindAnyObjectByType<Game.Story.FragmentLines>();
                DialogueData pickupLine = fragmentLines != null ? fragmentLines.LineFor(chosen) : null;
                yield return MetaSmokeFlow.WaitFor(() => pickupLine != null && dialoguesSeen.Contains(pickupLine.Id), 8f);
                Check(pickupLine != null && dialoguesSeen.Contains(pickupLine.Id) && fragmentLines.LastPlayed == pickupLine &&
                      !string.IsNullOrEmpty(chosen.CodeLine) && chosen.CodeLine.StartsWith("A "),
                    $"{tag} {chosen.DisplayName}: a trace someone left in the files ('{chosen.CodeLine}'), his line `{pickupLine?.Id}` plays");
                var hud = FindAnyObjectByType<HudController>();
                Check(hud != null && hud.SuspicionShown.Contains($"suspicion = {RunStats.Current.Suspicion}"), $"{tag} HUD shows suspicion ('{hud?.SuspicionShown}')");
            }
            else
            {
                // The rest card: heals, spends the room, no suspicion, not an imagination fragment.
                Health health = PlayerLocator.PlayerHealth;
                health.Revive(0.5f);
                float hurt = health.Current;
                bool took = screen.Pick(0);
                yield return null;
                float healed = Mathf.Min(health.Max, hurt + health.Max * screen.FallbackHealFraction);
                Check(took && !screen.IsOpen && Mathf.Abs(health.Current - healed) < 0.5f && Time.timeScale > 0f &&
                      RunStats.Current.Suspicion == suspicionBefore && changes == 0 && RunStats.Current.FragmentsCollected == fragmentsBefore,
                    $"{tag} taking the fallback (rest): {hurt:0} -> {health.Current:0} of {health.Max:0} HP, suspicion still " +
                    $"{RunStats.Current.Suspicion}, fragments still {RunStats.Current.FragmentsCollected}");
                health.Revive(1f);
            }
            GameEvents.SuspicionChanged -= OnChanged;
            Check(pick || changes == 0, $"{tag} suspicion only changes when an imagination fragment is taken ({changes} changes)");

            // Taken (a fragment or the fallback): the fragment is gone and the room is spent.
            yield return MetaSmokeFlow.WaitFor(() => !GamePause.IsPaused, 10f); // the tier 1 line after a pick
            MovePlayerInto(generator.StartRoom);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!visual.gameObject.activeSelf, $"{tag} the fragment is gone once {(pick ? "one is" : "the fallback is")} taken");
            MovePlayerInto(room);
            yield return new WaitForSecondsRealtime(1f);
            Check(!screen.IsOpen && screen.TakenIn(room.gameObject),
                $"{tag} after taking {(pick ? "a fragment" : "the fallback")} the room is spent: walking back in opens nothing");
            if (screen.IsOpen)
                screen.Leave();
        }

        /// <summary>
        /// S6: takes every imagination upgrade of the floor the run can still take, so its fragment room has nothing left
        /// to offer and must show the fallback. (By Level 2 a smoke run had often taken them all by chance.)
        /// </summary>
        private IEnumerator EmptyImaginationPool(string tag, UpgradeManager manager)
        {
            int applied = 0;
            if (manager != null)
                foreach (UpgradeData u in startedFloor.FragmentUpgrades)
                    while (u != null && applied < 50 && RunStats.Current.CountOf(u) < u.MaxStacks && manager.Apply(u))
                        applied++;
            yield return MetaSmokeFlow.WaitFor(() => !GamePause.IsPaused, 15f); // ASSIST's suspicion lines
            Log($"{tag} emptied the floor's imagination pool on purpose: {applied} taken, suspicion {RunStats.Current.Suspicion}");
        }

        private static bool ContainsRoom(IReadOnlyList<Room> rooms, Room room)
        {
            foreach (Room r in rooms)
                if (r == room)
                    return true;
            return false;
        }

        /// <summary>
        /// Difficulty curve (#35): the level's WaveSpawner has an enemy mix made of the floor's enemies; the first combat
        /// room only gets enemies allowed there, later rooms get every enemy, and per-wave limits hold.
        /// </summary>
        private void CheckEnemyMix(string tag)
        {
            var spawner = FindAnyObjectByType<WaveSpawner>();
            EnemyMixData mix = spawner != null ? spawner.Mix : null;
            Check(mix != null && mix.Entries.Count > 0, $"{tag} WaveSpawner has an enemy mix ({(mix != null ? mix.name : "none")})");
            if (mix == null || startedFloor == null)
                return;

            bool allInPool = true, anyLimited = false, anyUnlimited = false;
            var expectedLater = new HashSet<GameObject>();
            foreach (EnemyMixData.Entry e in mix.Entries)
            {
                allInPool &= e.Enemy != null && ContainsPrefab(startedFloor.EnemyPool, e.Enemy);
                if (e.Weight > 0f)
                {
                    expectedLater.Add(e.Enemy);
                    anyLimited |= e.MaxPerWave > 0;
                    anyUnlimited |= e.MaxPerWave <= 0;
                }
            }
            Check(allInPool, $"{tag} every enemy in the mix is in the floor's Enemy Pool (so elites can swap in)");

            bool firstRoomOk = true;
            var seenLater = new HashSet<GameObject>();
            for (int i = 0; i < 400; i++)
            {
                GameObject first = mix.Pick(1, null, () => Random.value);
                EnemyMixData.Entry entry = EntryOf(mix, first);
                firstRoomOk &= first != null && entry != null && entry.FromCombatRoom <= 1;
                GameObject later = mix.Pick(99, null, () => Random.value);
                if (later != null)
                    seenLater.Add(later);
            }
            Check(firstRoomOk, $"{tag} the first combat room only spawns enemies allowed from room 1");
            Check(seenLater.SetEquals(expectedLater), $"{tag} later rooms spawn every enemy in the mix ({seenLater.Count}/{expectedLater.Count})");

            if (anyLimited && anyUnlimited)
            {
                var counts = new Dictionary<GameObject, int>();
                for (int i = 0; i < 20; i++)
                {
                    GameObject e = mix.Pick(99, counts, () => Random.value);
                    counts[e] = counts.TryGetValue(e, out int n) ? n + 1 : 1;
                }
                bool limitsOk = true;
                foreach (EnemyMixData.Entry e in mix.Entries)
                    if (e.MaxPerWave > 0 && counts.TryGetValue(e.Enemy, out int n) && n > e.MaxPerWave)
                        limitsOk = false;
                Check(limitsOk, $"{tag} a 20-enemy wave keeps every Max Per Wave limit");
            }
        }

        private static EnemyMixData.Entry EntryOf(EnemyMixData mix, GameObject enemy)
        {
            foreach (EnemyMixData.Entry e in mix.Entries)
                if (e.Enemy == enemy)
                    return e;
            return null;
        }

        private static bool ContainsPrefab(IReadOnlyList<GameObject> pool, GameObject prefab)
        {
            foreach (GameObject g in pool)
                if (g == prefab)
                    return true;
            return false;
        }

        /// <summary>Tier 2+: never in the first combat room; in later rooms some enemies are elites (more HP, a marker).</summary>
        private void TestElites(string tag)
        {
            var spawner = FindAnyObjectByType<WaveSpawner>();
            int tier = SuspicionTracker.CurrentTier;
            Check(tier >= 2, $"{tag} suspicion tier {tier} (from Level 1's fragments)");
            if (spawner == null || startedFloor == null)
                return;
            int firstRoomElites = 0, laterElites = 0;
            GameObject elite = null;
            for (int i = 0; i < 60; i++)
            {
                if (spawner.ChooseEnemy(startedFloor.EnemyPool, 1).GetComponent<EnemyBase>().Data.IsElite)
                    firstRoomElites++;
                GameObject e = spawner.ChooseEnemy(startedFloor.EnemyPool, 3);
                if (e.GetComponent<EnemyBase>().Data.IsElite)
                {
                    laterElites++;
                    elite = e;
                }
            }
            Check(firstRoomElites == 0 && laterElites > 0, $"{tag} elites only in later rooms ({laterElites}/60 later, {firstRoomElites} in the first)");
            if (elite == null)
                return;
            int index = -1;
            for (int i = 0; i < startedFloor.EliteEnemyPool.Count; i++)
                if (startedFloor.EliteEnemyPool[i] == elite)
                    index = i;
            EnemyData baseData = index >= 0 ? startedFloor.EnemyPool[index].GetComponent<EnemyBase>().Data : null;
            EnemyData eliteData = elite.GetComponent<EnemyBase>().Data;
            Check(baseData != null && eliteData.MaxHealth > baseData.MaxHealth &&
                  eliteData.AttackDamage >= baseData.AttackDamage && eliteData.ContactDamage >= baseData.ContactDamage &&
                  eliteData.AttackDamage + eliteData.ContactDamage > baseData.AttackDamage + baseData.ContactDamage &&
                  elite.transform.Find("EliteMarker") != null,
                $"{tag} {eliteData.DisplayName}: more HP ({baseData?.MaxHealth} -> {eliteData.MaxHealth}) and damage, with a marker");
        }

        /// <summary>Uniques and maxed upgrades are never offered and can't be applied again; stackables can, up to their max.</summary>
        private void TestStacking(string tag, UpgradeManager manager, FloorData floor)
        {
            var all = new List<UpgradeData>(floor.TechUpgrades);
            all.AddRange(floor.FragmentUpgrades);
            int uniques = all.FindAll(u => u.IsUnique).Count;
            Check(uniques > 0 && uniques < all.Count, $"{tag} pool has unique and stackable upgrades ({uniques} unique, {all.Count - uniques} stackable)");

            bool offeredBad = false;
            for (int i = 0; i < 40 && !offeredBad; i++)
                foreach (UpgradeData u in manager.CreateOffer())
                    if (RunStats.Current.CountOf(u) >= u.MaxStacks)
                    {
                        offeredBad = true;
                        Log($"{tag} offered {u.DisplayName} although it's at {RunStats.Current.CountOf(u)}/{u.MaxStacks}");
                    }
            manager.ClearOffer();
            Check(!offeredBad, $"{tag} 40 offers never include an owned unique or a maxed upgrade");

            UpgradeData unique = all.Find(u => u.IsUnique);
            Check(unique != null && !manager.Apply(unique) && RunStats.Current.CountOf(unique) == 1,
                $"{tag} a unique upgrade can't be taken twice ({unique?.DisplayName})");

            UpgradeData stackable = all.Find(u => u.MaxStacks >= 2);
            if (stackable != null)
            {
                while (RunStats.Current.CountOf(stackable) < stackable.MaxStacks && manager.Apply(stackable)) { }
                Check(RunStats.Current.CountOf(stackable) == stackable.MaxStacks && !manager.Apply(stackable),
                    $"{tag} {stackable.DisplayName} stacks to its max ({RunStats.Current.CountOf(stackable)}/{stackable.MaxStacks}) and no further");
            }
        }

        /// <summary>
        /// The Java editor: opens on Three Sum paused with the controls off, the build screen can't open over it, Tab
        /// types 4 spaces, Run shows "Running..." and keeps frames coming, then the example results; Submit passes all
        /// tests with the reference solution and fails the starter code; it closes and the game resumes.
        /// </summary>
        private IEnumerator TestJavaEditor(string tag)
        {
            var editor = FindAnyObjectByType<Game.LeetGrind.JavaEditorScreen>();
            var catalog = FindAnyObjectByType<Game.LeetGrind.ProblemCatalog>();
            Game.LeetGrind.CodingProblem problem = catalog != null ? catalog.Find(JavaSmokeChecks.ThreeSumId) : null;
            Check(editor != null && problem != null, $"{tag} Java editor and Three Sum in the scene");
            if (editor == null || problem == null)
                yield break;

            Check(editor.Open(problem) && editor.IsOpen && Time.timeScale == 0f && GamePause.PlayerInputLocked,
                $"{tag} Java editor opens paused with the player's controls off");
            Check(editor.Code == problem.StarterCode && editor.Output.Length > 0, $"{tag} Java editor shows the starter code");
            var build = FindAnyObjectByType<BuildScreen>();
            Check(build != null && !build.Open(), $"{tag} Tab can't open the build screen while the Java editor is open");

            editor.Code = "";
            editor.CodeInput.Type('\t');
            Check(editor.Code == "    ", $"{tag} Tab in the code box types 4 spaces ('{editor.Code.Replace(" ", "·")}')");

            editor.Code = problem.ReferenceSolution;
            bool started = editor.Run();
            Check(started && editor.IsRunning && editor.Status.Contains("Running..."), $"{tag} Run shows '{editor.Status}' while it works");
            int frames = 0;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (editor.IsRunning && Time.realtimeSinceStartup < deadline)
            {
                frames++;
                yield return null;
            }
            int examples = problem.ExampleTests.Count;
            Check(frames > 5 && editor.LastResult != null && editor.LastResult.Verdict == Game.LeetGrind.JudgeVerdict.Passed &&
                  editor.Output.Contains("Accepted") && editor.Output.Contains("expected") && editor.Status.Contains($"{examples}/{examples}"),
                $"{tag} Run: the UI stayed responsive ({frames} frames) and shows the {examples} example results ({editor.Status})");
            yield return Screenshot("java_editor_run");

            editor.Submit();
            deadline = Time.realtimeSinceStartup + 20f;
            while (editor.IsRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            int all = examples + problem.HiddenTests.Count;
            Check(editor.LastResult != null && editor.LastResult.Verdict == Game.LeetGrind.JudgeVerdict.Passed &&
                  editor.Status.Contains($"{all}/{all}") && editor.Output.Contains("hidden test"),
                $"{tag} Submit: the reference solution passes all {all} tests ({editor.Status})");

            // Drafts: kept per problem for this run (closing and reopening brings the code back), never in the asset.
            string draft = editor.Code;
            editor.Close();
            Check(editor.Open(problem) && editor.Code == draft && RunStats.Current.CodeDraft(problem.Id) == draft,
                $"{tag} the draft comes back after closing and reopening the editor (kept for this run)");
            Check(problem.StarterCode == problemSnapshot?.StarterCode && problem.StarterCode != draft,
                $"{tag} the draft isn't written into the problem asset (starter code unchanged)");

            editor.ResetCode();
            Check(editor.Code == problem.StarterCode, $"{tag} reset() restores the starter code");
            editor.Submit();
            deadline = Time.realtimeSinceStartup + 20f;
            while (editor.IsRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            string hiddenInput = problem.HiddenTests[0].input;
            Check(editor.LastResult != null && editor.LastResult.Verdict == Game.LeetGrind.JudgeVerdict.Failed &&
                  editor.Output.Contains("Wrong Answer") && !editor.Output.Contains(hiddenInput),
                $"{tag} Submit: the starter code fails and hidden inputs aren't shown ({editor.Status})");
            yield return Screenshot("java_editor_submit");

            editor.Close();
            Check(!editor.IsOpen && Time.timeScale > 0f && !GamePause.PlayerInputLocked, $"{tag} Java editor closes and the game resumes");
        }

        /// <summary>
        /// The dialogue box: plays the placeholder conversation paused, raises DialogueStarted, types the line out, the
        /// first press finishes the line and the next goes on; after the last line it closes, raises DialogueEnded and
        /// the game resumes.
        /// </summary>
        private IEnumerator TestDialogue(string tag)
        {
            var runner = FindAnyObjectByType<Game.Story.DialogueRunner>();
            DialogueData data = runner != null ? runner.DebugDialogue : null;
            Check(runner != null && data != null && data.Lines.Count >= 2, $"{tag} dialogue box and placeholder dialogue in the scene");
            if (runner == null || data == null || data.Lines.Count < 2)
                yield break;

            dialogueStarted = dialogueEnded = null;
            autoAdvanceDialogue = false;
            var hud = FindAnyObjectByType<HudController>();
            Check(runner.Play(data) && runner.IsPlaying && Time.timeScale == 0f && dialogueStarted == data,
                $"{tag} dialogue starts paused and raises DialogueStarted");
            Check(hud != null && !hud.IsShown, $"{tag} the HUD is hidden while dialogue is open (no overlap with the weapon panel)");
            yield return null;
            yield return null;
            Check(runner.IsTyping && runner.VisibleCharacters < data.Lines[0].text.Length && runner.ShownSpeaker == data.Lines[0].speaker,
                $"{tag} line 1 types out ({runner.VisibleCharacters}/{data.Lines[0].text.Length} chars) with its speaker '{runner.ShownSpeaker}'");
            runner.Advance();
            Check(runner.LineIndex == 0 && !runner.IsTyping && runner.ShownText == data.Lines[0].text,
                $"{tag} first press finishes the line without moving on");
            yield return Screenshot("dialogue"); // look pass 2: the line fully typed, not mid-typing
            runner.Advance();
            Check(runner.LineIndex == 1 && runner.ShownSpeaker == data.Lines[1].speaker, $"{tag} next press goes to line 2");

            float deadline = Time.realtimeSinceStartup + 10f;
            while (runner.IsTyping && Time.realtimeSinceStartup < deadline)
                yield return null; // let it type on its own (unscaled time while paused)
            Check(runner.ShownText == data.Lines[1].text, $"{tag} a line finishes typing by itself while the game is paused");
            var minimap = FindAnyObjectByType<MinimapView>();
            yield return MetaSmokeFlow.WaitFor(() => minimap == null || minimap.Alpha <= 0.05f, 2f);
            Check(minimap != null && minimap.Alpha <= 0.05f,
                $"{tag} the minimap hides while dialogue is open (the box covers its corner; alpha {(minimap != null ? minimap.Alpha : -1f):0.00})");

            for (int i = 0; i < 2 * data.Lines.Count && runner.IsPlaying; i++)
                runner.Advance();
            Check(!runner.IsPlaying && dialogueEnded == data && Time.timeScale > 0f && !GamePause.PlayerInputLocked,
                $"{tag} dialogue ends after the last line, raises DialogueEnded and the game resumes");
            Check(hud != null && hud.IsShown, $"{tag} the HUD is back after the dialogue");
            yield return MetaSmokeFlow.WaitFor(() => minimap == null || minimap.Alpha >= 0.2f, 2f);
            Check(minimap != null && minimap.Alpha >= 0.2f, $"{tag} the minimap is back after the dialogue (alpha {(minimap != null ? minimap.Alpha : -1f):0.00})");
            autoAdvanceDialogue = true;
        }

        /// <summary>The build screen opens paused with the weapons, upgrades and stats; the HUD lists the weapons carried.</summary>
        private IEnumerator CheckBuildScreen(string tag)
        {
            var build = FindAnyObjectByType<BuildScreen>();
            var loadout = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerLoadout>() : null;
            Check(build != null && build.Panel != null && loadout != null && loadout.CurrentWeapon != null, $"{tag} build screen and loadout present");
            if (build == null || build.Panel == null || loadout == null || loadout.CurrentWeapon == null)
                yield break;

            var hud = FindAnyObjectByType<HudController>();
            string current = loadout.CurrentWeapon.DisplayName;
            bool hudLists = false;
            if (hud != null)
                foreach (Text t in hud.GetComponentsInChildren<Text>(true))
                    if (t.name == "WeaponsText" && t.text.Contains($"[{current}]"))
                    {
                        bool all = true;
                        foreach (WeaponData w in loadout.Weapons)
                            all &= t.text.Contains(w.DisplayName);
                        hudLists = all;
                    }
            Check(hudLists, $"{tag} HUD lists the {loadout.Weapons.Count} weapons carried with [{current}] marked");

            Check(build.Open() && build.IsOpen && Time.timeScale == 0f, $"{tag} build screen opens and pauses");
            string all3 = "";
            foreach (Text t in build.Panel.GetComponentsInChildren<Text>(true))
                all3 += t.text + "\n";
            UpgradeData owned = RunStats.Current.Upgrades.Count > 0 ? RunStats.Current.Upgrades[0] : null;
            string stacks = owned == null ? "" : owned.IsUnique ? "unique" : $"{RunStats.Current.CountOf(owned)}/{owned.MaxStacks}";
            Check(all3.Contains(current) && owned != null && all3.Contains(owned.DisplayName) && all3.Contains(stacks) &&
                  all3.Contains("maxHealth") && all3.Contains(" -> "),
                $"{tag} build screen shows the weapon in hand, upgrades with stacks ({owned?.DisplayName} {stacks}) and stats");
            int fullDescriptions = 0, ownedKinds = 0;
            var counted = new HashSet<UpgradeData>();
            foreach (UpgradeData u in RunStats.Current.Upgrades)
            {
                if (u == null || !counted.Add(u) || string.IsNullOrWhiteSpace(u.Description))
                    continue;
                ownedKinds++;
                string full = string.Join(" ", u.Description.Split(new[] { ' ', '\n', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries));
                if (all3.Contains("// " + full))
                    fullDescriptions++;
            }
            Check(ownedKinds > 0 && fullDescriptions == ownedKinds,
                $"{tag} build screen shows every upgrade description in full ({fullDescriptions}/{ownedKinds})");
            yield return Screenshot("build_screen");
            build.Close();
            Check(!build.IsOpen && Time.timeScale > 0f, $"{tag} build screen closes and the game resumes");
        }

        /// <summary>
        /// Takes upgrades until only 2 can be offered: the screen shows 2 cards. Then maxes the rest: the screen shows the
        /// fallback card, and taking it heals to full without counting as an upgrade.
        /// </summary>
        private IEnumerator TestPoolRunsOut(string tag)
        {
            var manager = FindAnyObjectByType<UpgradeManager>();
            var screen = FindAnyObjectByType<UpgradeScreen>();
            if (manager == null || screen == null)
            {
                Check(false, $"{tag} upgrade manager and screen to test the pool running out");
                yield break;
            }

            int slots = manager.ChoicesPerOffer;
            int keep = Mathf.Max(1, slots - 1);
            foreach (UpgradeData u in manager.EligibleUpgrades())
            {
                if (manager.EligibleCount() <= keep)
                    break;
                while (manager.IsEligible(u) && manager.Apply(u)) { }
            }
            Check(manager.EligibleCount() == keep, $"{tag} {keep} upgrades left to offer ({manager.EligibleCount()})");
            screen.Open();
            Check(screen.IsOpen && !screen.ShowingFallback && manager.CurrentOffer.Count == keep && screen.VisibleCards == keep,
                $"{tag} with {keep} upgrades left the screen shows {keep} cards ({screen.VisibleCards} shown, {slots} slots)");
            bool maxedOffered = false;
            foreach (UpgradeData u in manager.CurrentOffer)
                maxedOffered |= RunStats.Current.CountOf(u) >= u.MaxStacks;
            Check(!maxedOffered, $"{tag} no maxed upgrade among them");
            yield return new WaitForSecondsRealtime(0.5f); // the screen ignores input for a moment after opening
            screen.Pick(0);
            Check(!screen.IsOpen, $"{tag} picked one of the {keep} cards");

            foreach (UpgradeData u in manager.EligibleUpgrades())
                while (manager.IsEligible(u) && manager.Apply(u)) { }
            Check(manager.EligibleCount() == 0 && manager.HasFallback, $"{tag} nothing left to offer: fallback available");

            Health health = PlayerLocator.PlayerHealth;
            health.ReleaseInvincibilityLock();
            health.TakeDamage(new DamageInfo(health.Max * 0.4f, Team.Enemy));
            health.AddInvincibilityLock();
            float hurt = health.Current;
            int upgradesBefore = RunStats.Current.Upgrades.Count;
            screen.Open();
            Check(screen.IsOpen && screen.ShowingFallback && screen.VisibleCards == 1, $"{tag} the screen offers the fallback card ({screen.VisibleCards} shown)");
            yield return new WaitForSecondsRealtime(0.5f);
            screen.Pick(0);
            yield return null;
            Check(!screen.IsOpen && hurt < health.Max && Mathf.Approximately(health.Current, health.Max) &&
                  RunStats.Current.Upgrades.Count == upgradesBefore,
                $"{tag} the fallback healed to full ({hurt:0} -> {health.Current:0}/{health.Max:0}) and isn't an upgrade");
            Check(Time.timeScale > 0f, $"{tag} game resumed after the fallback");
        }

        /// <summary>With every unique owned, each card shown is a stackable one and shows "owned: n -> n+1".</summary>
        private void CheckOwnedOnCards(string tag)
        {
            int cards = 0, withOwned = 0;
            foreach (UpgradeChoiceView view in FindObjectsByType<UpgradeChoiceView>())
            {
                if (!view.isActiveAndEnabled || view.Upgrade == null)
                    continue;
                cards++;
                int owned = RunStats.Current.CountOf(view.Upgrade);
                string wanted = $"owned: {owned} -> {owned + 1}";
                foreach (Text t in view.GetComponentsInChildren<Text>())
                    if (t.text.Contains(wanted))
                    {
                        withOwned++;
                        break;
                    }
            }
            Check(cards > 0 && withOwned == cards, $"{tag} every upgrade card shows its owned count ({withOwned}/{cards})");
        }

        /// <summary>Every HUD text sits on a dark, mostly opaque backing (so it reads on any floor).</summary>
        // ---------- Art (docs/art.md) ----------

        private static readonly HashSet<string> PlaceholderTextures = new HashSet<string>
            { "Square", "Circle", "Ring", "Triangle", "Diamond", "Slash" };

        private static bool IsArt(Sprite sprite) => sprite != null && !PlaceholderTextures.Contains(sprite.texture.name);

        /// <summary>The player, the floor and walls, and the fragment in a fragment room use real sprites, not placeholder shapes.</summary>
        private void CheckLevelArt(string tag, FloorGenerator generator)
        {
            GameObject player = PlayerLocator.Player;
            var body = player != null ? player.GetComponent<SpriteRenderer>() : null;
            Check(body != null && IsArt(body.sprite) && player.GetComponent<Game.Art.SpriteOutline>() != null,
                $"{tag} player drawn with a real sprite and outlined ({(body != null && body.sprite != null ? body.sprite.name : "none")})");

            Room start = generator.Rooms[0];
            var floor = start.transform.Find("Grid/Floor")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var walls = start.transform.Find("Grid/Walls")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            Vector3Int corner = walls != null ? walls.cellBounds.min : Vector3Int.zero;
            Check(floor != null && walls != null && IsArt(floor.GetSprite(Vector3Int.zero)) && IsArt(walls.GetSprite(corner)),
                $"{tag} floor and wall tiles drawn with real sprites");

            if (generator.SideRooms.Count > 0)
            {
                var fragment = generator.SideRooms[0].GetComponentInChildren<Game.Art.FragmentVisual>(true);
                var sprite = fragment != null ? fragment.GetComponent<SpriteRenderer>() : null;
                Check(sprite != null && IsArt(sprite.sprite) && fragment.GetComponent<Game.Art.GlowBob>() != null,
                    $"{tag} fragment room has a glowing, bobbing fragment");
            }
        }

        /// <summary>Every live enemy has a real sprite, and every enemy telegraph uses the same colour.</summary>
        private void CheckEnemyArt(string tag)
        {
            List<EnemyBase> enemies = LiveEnemies();
            var placeholders = new List<string>();
            var colours = new HashSet<Color>();
            foreach (EnemyBase enemy in enemies)
            {
                Transform body = enemy.transform.Find("Body");
                if (body == null || !body.TryGetComponent(out SpriteRenderer sprite) || !IsArt(sprite.sprite))
                    placeholders.Add(enemy.name);
                colours.Add(enemy.TelegraphColor);
            }
            Check(enemies.Count > 0 && placeholders.Count == 0,
                $"{tag} {enemies.Count} enemies drawn with real sprites{(placeholders.Count > 0 ? " (placeholder: " + string.Join(", ", placeholders) + ")" : "")}");
            Check(colours.Count <= 1, $"{tag} every enemy telegraph is the same colour ({colours.Count} colours)");
        }

        /// <summary>
        /// Fires a few Debugger shots, then: every live projectile has a dark outline, and the player's shots and the
        /// enemies' shots never share a colour.
        /// </summary>
        private IEnumerator FireAndCheckShots(string tag)
        {
            var weapon = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerWeapon>() : null;
            var loadout = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerLoadout>() : null;
            loadout?.Equip(0); // the Debugger
            if (weapon != null)
                yield return FullMagazine(weapon); // earlier tests may have emptied it
            // Sample every frame while firing: a shot that hits a nearby wall is gone within a frame or two.
            var seen = new HashSet<Projectile>();
            var playerColours = new HashSet<Color>();
            var enemyColours = new HashSet<Color>();
            int shots = 0, outlined = 0;
            float end = Time.realtimeSinceStartup + 0.8f;
            while (weapon != null && Time.realtimeSinceStartup < end)
            {
                weapon.TryFire();
                yield return null;
                foreach (Projectile p in FindObjectsByType<Projectile>())
                {
                    if (!p.isActiveAndEnabled || !p.TryGetComponent(out SpriteRenderer sprite) || !seen.Add(p))
                        continue;
                    shots++;
                    if (p.GetComponent<Game.Art.SpriteOutline>() != null)
                        outlined++;
                    (p.Team == Team.Player ? playerColours : enemyColours).Add(sprite.color);
                }
            }
            Check(shots > 0 && outlined == shots, $"{tag} every projectile on screen is outlined ({outlined}/{shots})");
            playerColours.IntersectWith(enemyColours);
            Check(playerColours.Count == 0, $"{tag} player and enemy shots never share a colour");
        }

        /// <summary>
        /// The minimap is small and fades while the player is behind it: with the camera held still, the player is put
        /// where the panel is on screen, then back.
        /// </summary>
        private IEnumerator TestMinimapFade(string tag)
        {
            var minimap = FindAnyObjectByType<MinimapView>();
            var follow = FindAnyObjectByType<CameraFollow>();
            Camera cam = Camera.main;
            GameObject player = PlayerLocator.Player;
            RectTransform panel = minimap != null ? minimap.Panel : null;
            Check(panel != null && panel.rect.width <= 260f && panel.rect.height <= 200f,
                $"{tag} the minimap is small ({(panel != null ? panel.rect.size.ToString() : "none")})");
            if (panel == null || follow == null || cam == null || player == null)
                yield break;
            Vector3 home = player.transform.position;
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            var snap = cam.GetComponent<CameraRoomSnap>();
            bool snapOn = snap != null && snap.enabled;
            follow.enabled = false; // hold the camera still (S8: the room snap too)
            if (snap != null)
                snap.enabled = false;
            // S8 build 2: the Pixel Perfect Camera's pixel snapping sets the camera's view matrix while it renders, and
            // ScreenToWorldPoint uses that matrix until the next render. Right after a screenshot peek (LookSmokeChecks
            // .Peek moves the camera back the same frame) it still pointed at the peeked room, 32 units away, and the
            // player went off-screen. Let the held camera render first; MinimapView does the same conversion every frame.
            yield return null;
            yield return null;
            Vector3 camAt = cam.transform.position;
            Vector3 behind = cam.ScreenToWorldPoint((corners[0] + corners[2]) * 0.5f);
            behind.z = home.z;
            Place(player, behind);
            // S8: watched every frame, with what happened logged, so a failure says why.
            bool everBehind = false;
            float minAlpha = 1f;
            float until = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                everBehind |= minimap.SomethingBehind;
                minAlpha = Mathf.Min(minAlpha, minimap.Alpha);
            }
            Vector3 playerAt = player.transform.position;
            Vector2 bodyAt = player.TryGetComponent(out Rigidbody2D body) ? body.position : (Vector2)playerAt;
            bool faded = minimap.SomethingBehind && minimap.Alpha < 0.5f;
            Check(faded, $"{tag} the minimap fades while the player is behind it (alpha {minimap.Alpha:0.00})");
            if (!faded)
                Log($"{tag} minimap fade: put at {behind}, player now {playerAt} (body {bodyAt}), camera {camAt} -> {cam.transform.position}, " +
                    $"behind seen {everBehind}, lowest alpha {minAlpha:0.00}, timeScale {Time.timeScale}, paused {GamePause.IsPaused}, " +
                    $"panel {corners[0]}..{corners[2]}, screen {Screen.width}x{Screen.height}, cam rect {cam.pixelRect}, " +
                    $"collider {(player.GetComponentInChildren<Collider2D>() is Collider2D c ? $"{c.GetType().Name} on {c.enabled}, trigger {c.isTrigger}, body sim {(body != null && body.simulated)}" : "none")}");
            Place(player, home);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(minimap.SomethingBehind || minimap.Alpha > 0.9f, $"{tag} the minimap comes back when nothing is behind it (alpha {minimap.Alpha:0.00})");
            follow.enabled = true;
            if (snap != null)
                snap.enabled = snapOn;
        }

        private static void Place(GameObject player, Vector3 position)
        {
            if (player.TryGetComponent(out Rigidbody2D body))
                body.position = position;
            player.transform.position = position;
        }

        /// <summary>Each weapon in the loadout shows its own held sprite, and it swaps with the weapon.</summary>
        private IEnumerator TestHeldWeapons(string tag)
        {
            GameObject player = PlayerLocator.Player;
            var loadout = player != null ? player.GetComponent<PlayerLoadout>() : null;
            var view = player != null ? player.GetComponentInChildren<Game.Art.HeldWeaponView>() : null;
            Check(loadout != null && view != null, $"{tag} the player's hand shows the current weapon (HeldWeaponView)");
            if (loadout == null || view == null)
                yield break;
            var sprites = new HashSet<Sprite>();
            bool allMatch = true;
            for (int i = 0; i < loadout.Weapons.Count; i++)
            {
                loadout.Equip(i);
                yield return null;
                WeaponData w = loadout.CurrentWeapon;
                bool match = w != null && w.HeldSprite != null && view.Shown == w && view.Sprite == w.HeldSprite;
                allMatch &= match;
                sprites.Add(view.Sprite);
                Log($"{tag} holding {w?.DisplayName}: {(view.Sprite != null ? view.Sprite.name : "none")}");
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Screenshot($"held_{i + 1}_{(w != null ? w.DisplayName.Replace(" ", "") : "none")}");
            }
            Check(allMatch && sprites.Count == loadout.Weapons.Count,
                $"{tag} each of the {loadout.Weapons.Count} weapons shows its own held sprite and it swaps with the weapon");
            loadout.Equip(0);
        }

        private static List<EnemyBase> LiveEnemies()
        {
            var list = new List<EnemyBase>();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
                if (enemy.TryGetComponent(out Health h) && !h.IsDead)
                    list.Add(enemy);
            return list;
        }

        private void CheckHudBacking(string tag)
        {
            var hud = FindAnyObjectByType<HudController>();
            if (hud == null)
            {
                Check(false, $"{tag} HUD present");
                return;
            }
            int texts = 0, backed = 0;
            foreach (Text t in hud.GetComponentsInChildren<Text>(true))
            {
                texts++;
                for (Transform p = t.transform.parent; p != null && p != hud.transform; p = p.parent)
                    if (p.TryGetComponent(out Image image) && image.color.a >= 0.5f &&
                        image.color.r + image.color.g + image.color.b < 0.6f)
                    {
                        backed++;
                        break;
                    }
            }
            Check(texts > 0 && backed == texts, $"{tag} every HUD text has a dark backing panel ({backed}/{texts})");
        }

        private static void Teleport(GameObject player, Vector2 position)
        {
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = position;
        }

        /// <summary>Walks onto the Noonveil pickup in the Level 2 start room, then swings it and fires its wave.</summary>
        private IEnumerator PickUpNoonveil(string tag)
        {
            var pickup = FindAnyObjectByType<WeaponPickup>();
            Check(pickup != null, $"{tag} Noonveil pickup in the start room");
            if (pickup == null)
                yield break;
            Check(pickup.GetComponentInChildren<Game.Art.GlowBob>() != null, $"{tag} Noonveil pickup glows");
            // S10: the pathing checks put the player back where he stood before them, and earlier checks had left him
            // outside every room, so the camera (snapped to him) showed only the backdrop. Stand him in the pickup's room,
            // a few steps from it towards the room's middle, then bring the camera to him and let it render.
            GameObject player = PlayerLocator.Player;
            Room pickupRoom = pickup.GetComponentInParent<Room>();
            if (pickupRoom == null)
                foreach (Room r in FindAnyObjectByType<FloorGenerator>().AllRooms)
                    if (r != null && r.WorldBounds.Contains(new Vector3(pickup.transform.position.x, pickup.transform.position.y, r.transform.position.z)))
                        pickupRoom = r;
            Vector2 at = pickup.transform.position;
            Vector2 toMiddle = pickupRoom != null ? (Vector2)pickupRoom.transform.position - at : Vector2.zero;
            Vector2 stand = at + (toMiddle.magnitude > 1f ? toMiddle.normalized * Mathf.Min(2.5f, toMiddle.magnitude) : new Vector2(-2.5f, 0f));
            Teleport(player, stand);
            Physics2D.SyncTransforms();
            var follow = FindAnyObjectByType<CameraFollow>();
            if (follow != null)
                follow.SnapToTarget();
            yield return null;
            yield return new WaitForSecondsRealtime(0.2f); // the room's entry trigger, then the camera snap
            if (follow != null)
                follow.SnapToTarget();
            yield return null;
            Camera cam = Camera.main;
            bool InView(Vector3 p)
            {
                Vector3 v = cam != null ? cam.WorldToViewportPoint(p) : new Vector3(-1f, -1f, 0f);
                return v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
            }
            Check(pickupRoom != null && InView(player.transform.position) && InView(pickup.transform.position),
                $"{tag} pickup shot: the camera shows him and the Noonveil pickup in {(pickupRoom != null ? pickupRoom.name : "no room")}");
            yield return Screenshot("level2_pickup");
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

        /// <summary>Level start: invincible, into the first combat room, kill every wave, pick an upgrade.</summary>
        private IEnumerator ClearOneRoom()
        {
            var generator = FindAnyObjectByType<FloorGenerator>();
            if (generator == null || generator.Rooms.Count < 2 || PlayerLocator.Player == null)
            {
                Check(false, "a floor and a player to clear a room in");
                yield break;
            }
            PlayerLocator.PlayerHealth.AddInvincibilityLock();
            roomCleared = false;
            MovePlayerInto(generator.Rooms[1]);
            float deadline = Time.realtimeSinceStartup + 40f;
            while (!roomCleared && Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                KillAll<EnemyBase>();
            }
            Check(roomCleared, "cleared a combat room");
            var screen = FindAnyObjectByType<UpgradeScreen>();
            yield return MetaSmokeFlow.WaitFor(() => screen != null && screen.IsOpen, 5f);
            yield return new WaitForSecondsRealtime(0.5f);
            if (screen != null && screen.IsOpen)
                screen.Pick(0);
        }

        /// <summary>Into the boss room, then the boss dies.</summary>
        private IEnumerator KillLevelBoss()
        {
            var generator = FindAnyObjectByType<FloorGenerator>();
            if (generator == null)
                yield break;
            MovePlayerInto(generator.BossRoom);
            EnemyBase boss = null;
            float deadline = Time.realtimeSinceStartup + 10f;
            while ((boss = FindBoss()) == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Check(boss != null, "the level's boss spawned");
            if (boss != null)
                boss.GetComponent<Health>().Kill();
        }

        private void MovePlayerInto(Room room)
        {
            Vector2 target = room.transform.position;
            foreach (Door door in room.Doors)
                if (door != null && door.IsConnected && (IsSideRoom(room) || door.ConnectedRoom == null || !IsSideRoom(door.ConnectedRoom)))
                    target = door.EntryPoint.position; // a main-path door, so clearing the room never walks into a fragment or shop room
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

        /// <summary>After the whole run (editor used, drafts typed), the Three Sum asset is exactly as it was at the start.</summary>
        private void CheckProblemAfterRun()
        {
            var catalog = FindAnyObjectByType<Game.LeetGrind.ProblemCatalog>();
            Game.LeetGrind.CodingProblem problem = catalog != null ? catalog.Find(JavaSmokeChecks.ThreeSumId) : null;
            Check(problem != null && problemSnapshot != null && ProblemSnapshot.Of(problem).Fingerprint == problemSnapshot.Fingerprint,
                "the Three Sum problem asset is unchanged after the run (starter code, tests, text)");
        }

        /// <summary>A draft left in the editor is gone once a new game starts (RunStats.StartNew, as the RunManager does).</summary>
        private IEnumerator CheckDraftsClearOnNewGame()
        {
            var editor = FindAnyObjectByType<Game.LeetGrind.JavaEditorScreen>();
            var catalog = FindAnyObjectByType<Game.LeetGrind.ProblemCatalog>();
            Game.LeetGrind.CodingProblem problem = catalog != null ? catalog.Find(JavaSmokeChecks.ThreeSumId) : null;
            if (editor == null || problem == null)
            {
                Check(false, "Java editor and Three Sum to check drafts on a new game");
                yield break;
            }
            const string leftover = "// a draft from the last run";
            if (editor.Open(problem))
            {
                editor.Code = leftover;
                editor.Close();
            }
            bool kept = RunStats.Current.CodeDraft(problem.Id) == leftover;
            RunStats.StartNew();
            yield return null;
            bool reopened = editor.Open(problem);
            string code = editor.Code;
            editor.Close();
            Check(kept && reopened && code == problem.StarterCode,
                $"a new game clears the editor drafts (draft kept before: {kept}, starter code after: {code == problem.StarterCode})");
        }

        private void Check(bool ok, string what)
        {
            if (!ok)
                failures++;
            Log($"{(ok ? "PASS" : "FAIL")} {what}");
        }

        private static void Log(string message) => Debug.Log($"[Smoke] {message}");

        /// <summary>Saves a screenshot to the -smokeshots folder (only when that flag is given and there is a screen).</summary>
        /// <summary>
        /// A screenshot (only with -smokeshots). Look pass 2: when a dialogue line is on screen it is finished typing and held
        /// for the shot first (S8 shots caught boxes mid-typing or empty), then given back to auto-advance.
        /// </summary>
        public static IEnumerator Screenshot(string name)
        {
            if (ShotsDirectory() == null)
                yield break;
            var runner = FindAnyObjectByType<Game.Story.DialogueRunner>();
            string held = HoldDialogueId;
            if (runner != null && runner.IsPlaying && runner.Current != null && !runner.Choosing)
            {
                HoldDialogueId = runner.Current.Id;
                if (runner.IsTyping)
                    runner.Advance(); // finishes typing the line; doesn't move on
                yield return null;
            }
            yield return Capture(name);
            HoldDialogueId = held;
        }

        /// <summary>The -smokeshots folder, or null when shots are off (or in batch mode, which can't capture).</summary>
        private static string ShotsDirectory()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, ShotsFlag);
            return i < 0 || i + 1 >= args.Length || Application.isBatchMode ? null : args[i + 1];
        }

        private static IEnumerator Capture(string name)
        {
            string directory = ShotsDirectory();
            if (directory == null)
                yield break;
            System.IO.Directory.CreateDirectory(directory);
            // S8: never mid fade-in (SceneFader); a fade-out is left alone (its scene change is coming).
            float until = Time.realtimeSinceStartup + 1f;
            while (SceneFader.Instance != null && SceneFader.Instance.Fading && !SceneFader.Instance.Pending && Time.realtimeSinceStartup < until)
                yield return null;
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(directory, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            Log($"screenshot {path}");
        }

        /// <summary>A screenshot of the line on screen, fully typed (every Screenshot does this since look pass 2).</summary>
        public static IEnumerator ScreenshotFullLine(string name) => Screenshot(name);

        /// <summary>Off the main path: fragment (Reward) and shop rooms.</summary>
        private static bool IsSideRoom(Room room) => room.Type == RoomType.Reward || room.Type == RoomType.Shop;

        /// <summary>S17: the watchdog's last resort: still stuck after recovering, so the run ends here (summary, quit).</summary>
        private void GiveUp()
        {
            StopAllCoroutines();
            GamePause.ResetAll();
            Finish();
        }

        private void Finish()
        {
            watchdog?.Stop();
            Log($"watchdog stepped in {watchdog?.Fired ?? 0} times");
            pauseWatch?.Summary();
            var stuck = new List<string>();
            foreach (KeyValuePair<string, int> e in EnemyNavigator.StuckFallbacksByEnemy)
                stuck.Add($"{e.Key} {e.Value}");
            Log($"stuck fallbacks during the run: {EnemyNavigator.StuckFallbacks - PathingSmokeChecks.ForcedStuckFallbacks}" +
                $" (not counting {PathingSmokeChecks.ForcedStuckFallbacks} forced by the pinned-enemy checks)" +
                (stuck.Count > 0 ? $"; by enemy, forced included: {string.Join(", ", stuck)}" : ""));
            Log($"done: {failures} failed checks, {errors} errors/exceptions logged");
            Application.Quit(failures == 0 && errors == 0 ? 0 : 1);
        }
    }
}
