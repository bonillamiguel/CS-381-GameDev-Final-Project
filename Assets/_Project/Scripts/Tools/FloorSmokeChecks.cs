using System;
using System.Collections;
using System.Collections.Generic;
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
    /// The smoke test's floor checks (used by PlaytestSmokeTest): each level is three floors that share its scene, two room
    /// floors left through an exit room and a boss floor (antechamber + boss). Checks the structure of each floor, the
    /// chain and room totals of the level, the story beats between floors, and that the run (upgrades, suspicion, weapons,
    /// HP without a heal, the level's combat-room count) carries over from one floor to the next.
    /// </summary>
    public class FloorSmokeChecks
    {
        /// <summary>Combat rooms per level before the split into floors (min, max); the floors must add up to the same.</summary>
        private static readonly Dictionary<int, (int min, int max)> LevelRoomTotals = new Dictionary<int, (int, int)>
        {
            { 1, (4, 6) }, { 2, (5, 6) }, { 3, (5, 7) },
        };

        /// <summary>Fragment rooms per level before the split into floors (1, plus one more at 35%), on average.</summary>
        private const float FragmentsPerLevelBefore = 1.35f;
        /// <summary>How far the swept average may be from FragmentsPerLevelBefore.</summary>
        private const float FragmentsPerLevelTolerance = 0.25f;
        /// <summary>Layouts of each room floor the fragment sweep builds (seeds 1 x 7919 .. FragmentSweepSeeds x 7919).</summary>
        private const int FragmentSweepSeeds = 40;

        private readonly Action<bool, string> check;
        private readonly Action<string> log;
        private readonly List<string> dialogues;

        // What the run had when it left the last floor (compared on the next one).
        private int upgradesBefore = -1, suspicionBefore = -1, weaponsBefore = -1;
        private float healthBefore = -1f;
        private bool completedRaised;

        /// <summary>HP the player leaves a room floor with (the next floor must start at the same fraction: no heal).</summary>
        private const float HurtFraction = 0.6f;

        public FloorSmokeChecks(Action<bool, string> check, Action<string> log, List<string> dialoguesSeen)
        {
            this.check = check;
            this.log = log;
            dialogues = dialoguesSeen;
        }

        /// <summary>A level's first floor: a room floor ending in an exit room, the level's chain of 3 floors, room totals.</summary>
        public void FirstFloor(string tag, FloorGenerator generator)
        {
            FloorData floor = generator.Floor;
            RoomFloorShape(tag, generator, 1);

            // The level's chain: 3 floors in one scene, two room floors then a boss floor with no combat rooms.
            var chain = new List<FloorData>();
            for (FloorData f = floor; f != null && f.LevelNumber == floor.LevelNumber; f = f.NextFloor)
                chain.Add(f);
            bool shape = chain.Count == 3 && !chain[0].IsBossFloor && !chain[1].IsBossFloor && chain[2].IsBossFloor &&
                         chain[2].MaxRooms == 0 && chain[2].BossPrefab != null;
            bool numbered = true, oneScene = true;
            for (int i = 0; i < chain.Count; i++)
            {
                numbered &= chain[i].FloorNumber == i + 1 && !string.IsNullOrEmpty(chain[i].FloorName);
                oneScene &= chain[i].SceneName == floor.SceneName;
            }
            check(shape && numbered && oneScene, $"{tag} the level is 3 floors in one scene: " +
                string.Join(" -> ", chain.ConvertAll(f => $"{f.FloorNumber} {f.FloorName} ({(f.IsBossFloor ? "boss" : $"{f.MinRooms}-{f.MaxRooms} rooms")})")));

            int min = 0, max = 0;
            foreach (FloorData f in chain)
            {
                min += f.MinRooms;
                max += f.MaxRooms;
            }
            if (LevelRoomTotals.TryGetValue(floor.LevelNumber, out (int min, int max) before))
                check(min == before.min && max == before.max,
                    $"{tag} combat rooms per level as before the split: {min}-{max} (was {before.min}-{before.max})");
            check(chain.Count == 3 && chain[1].CombatRoomOffset == chain[0].MinRooms,
                $"{tag} floor 2 counts its combat rooms after floor 1's ({(chain.Count > 1 ? chain[1].CombatRoomOffset : -1)})");
            string beats = string.Join(" ", chain.ConvertAll(f => (f.IntroDialogue != null ? "i" : "-") + (f.OutroDialogue != null ? "o" : "-") +
                                                                   (f.BossIntroDialogue != null ? "b" : "-")));
            string want = ScriptBeats.TryGetValue(floor.LevelNumber, out string w) ? w : "";
            check(chain.Count == 3 && beats == want,
                $"{tag} each floor has the story beats the script gives it (intro / outro / boss intro: {beats}, script: {want})");
            FragmentsPerLevel(tag, generator, chain);
        }

        /// <summary>
        /// The beats docs/script-v2.md gives each level's three floors: i = intro, o = outro, b = boss intro, - = none.
        /// Elden Necklace's first two floors have no outro, and the boss floors of Levels 2 and 3 no intro card.
        /// </summary>
        private static readonly Dictionary<int, string> ScriptBeats = new Dictionary<int, string>
        {
            { 1, "io- io- iob" },
            { 2, "i-- i-- -ob" },
            { 3, "io- io- -ob" },
        };

        /// <summary>
        /// Review edit 2: fragment rooms are counted per level, so a level has about as many as before the split into
        /// floors. A spare generator far from the level (with the live generator's fragment settings) builds every room
        /// floor of the level with the same FragmentSweepSeeds seeds and adds up each seed's fragment rooms; the average
        /// must be within FragmentsPerLevelTolerance of FragmentsPerLevelBefore, and every level gets Fragment Rooms or
        /// one more. Built and destroyed in one frame: it never moves the player and raises no floor events.
        /// </summary>
        private void FragmentsPerLevel(string tag, FloorGenerator live, List<FloorData> chain)
        {
            const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            System.Reflection.FieldInfo Field(string name) => typeof(FloorGenerator).GetField(name, Private);
            int guaranteed = (int)Field("fragmentRooms").GetValue(live);
            float chance = (float)Field("extraFragmentRoomChance").GetValue(live);

            var go = new GameObject("FragmentSweep (smoke test)");
            go.SetActive(false);
            go.transform.position = new Vector3(-6000f, -6000f, 0f);
            var spare = go.AddComponent<FloorGenerator>();
            Field("generateOnAwake").SetValue(spare, false);
            Field("raiseFloorStarted").SetValue(spare, false);
            Field("fragmentRooms").SetValue(spare, guaranteed);
            Field("extraFragmentRoomChance").SetValue(spare, chance);
            go.SetActive(true);

            int total = 0, outside = 0, onBoss = 0;
            string firstOutside = "";
            for (int s = 1; s <= FragmentSweepSeeds; s++)
            {
                int level = 0;
                foreach (FloorData f in chain)
                {
                    Field("floor").SetValue(spare, f);
                    Field("seed").SetValue(spare, s * 7919);
                    spare.Generate();
                    level += spare.SideRooms.Count;
                    if (f.IsBossFloor)
                        onBoss += spare.SideRooms.Count;
                }
                total += level;
                if (level < guaranteed || level > guaranteed + 1)
                {
                    outside++;
                    if (firstOutside.Length == 0)
                        firstOutside = $"; seed {s * 7919} has {level}";
                }
            }
            UnityEngine.Object.Destroy(go);

            float mean = (float)total / FragmentSweepSeeds;
            check(Mathf.Abs(mean - FragmentsPerLevelBefore) <= FragmentsPerLevelTolerance && outside == 0 && onBoss == 0,
                $"{tag} fragment rooms per level close to before the floors: {mean:0.00} on average over {FragmentSweepSeeds} " +
                $"seeds (before: {FragmentsPerLevelBefore:0.00}; settings {guaranteed} + {chance:0.00}), each level " +
                $"{guaranteed}-{guaranteed + 1} ({outside} outside{firstOutside}), {onBoss} on boss floors");
        }

        /// <summary>Walks onto the exit of a room floor: FloorCompleted, the outro beat, the run's state remembered.</summary>
        public IEnumerator TakeExit(string tag, FloorGenerator generator, Action<Room> moveInto, Action<bool> done)
        {
            FloorData floor = generator.Floor;
            Room exitRoom = generator.ExitRoom;
            FloorExit exit = exitRoom != null ? exitRoom.GetComponentInChildren<FloorExit>() : null;
            check(exit != null, $"{tag} the exit room has the way down");
            if (exit == null || PlayerLocator.Player == null)
            {
                done(false);
                yield break;
            }

            yield return MetaSmokeFlow.WaitFor(() => !GamePause.IsPaused, 10f); // a beat or a screen still open
            PlayerLocator.PlayerHealth.Revive(HurtFraction); // so "no heal between floors" can be told from full HP
            Remember();
            completedRaised = false;
            void OnCompleted(FloorData f) => completedRaised |= f == floor;
            GameEvents.FloorCompleted += OnCompleted;

            moveInto(exitRoom);
            yield return new WaitForSecondsRealtime(0.5f);
            check(!exit.Used, $"{tag} arriving in the exit room doesn't take the exit by itself");
            Teleport(PlayerLocator.Player, exit.transform.position); // step on it: the trigger takes it
            yield return MetaSmokeFlow.WaitFor(() => exit == null || exit.Used, 3f);
            bool byTrigger = exit == null || exit.Used;
            check(byTrigger, $"{tag} stepping on the exit takes it (trigger)");
            if (!byTrigger)
                exit.Use();
            yield return MetaSmokeFlow.WaitFor(() => completedRaised, 2f);
            GameEvents.FloorCompleted -= OnCompleted;
            check(completedRaised, $"{tag} taking the exit completes the floor (FloorCompleted)");

            string outro = floor.OutroDialogue != null ? floor.OutroDialogue.Id : "";
            if (outro.Length > 0)
            {
                yield return MetaSmokeFlow.WaitFor(() => dialogues.Contains(outro), 8f);
                check(dialogues.Contains(outro), $"{tag} the floor's outro beat `{outro}` plays before the next floor");
                check(MetaSmokeFlow.ActiveScene == floor.SceneName, $"{tag} the next floor waits for the outro (still in {MetaSmokeFlow.ActiveScene})");
            }
            done(true);
        }

        /// <summary>A level's second floor: same run, same scene, the landing room, rooms counted on, then its exit.</summary>
        public IEnumerator SecondFloor(string tag, FloorGenerator generator, Action<Room> moveInto, Action<bool> done)
        {
            MessagesNotRepeated(tag);
            if (generator == null || PlayerLocator.Player == null)
            {
                check(false, $"{tag} second floor generated with a player");
                done(false);
                yield break;
            }
            PlayerLocator.PlayerHealth.AddInvincibilityLock();
            RoomFloorShape(tag, generator, 2);
            check(generator.StartRoom != null && generator.StartRoom.name.Contains("Landing"),
                $"{tag} the second floor starts in the landing ({generator.StartRoom?.name})");
            CheckCarriedOver(tag);

            var spawner = UnityEngine.Object.FindAnyObjectByType<WaveSpawner>();
            int offset = generator.Floor.CombatRoomOffset;
            check(spawner != null && spawner.CombatRoomsEntered == offset,
                $"{tag} the level's combat rooms are counted on from floor 1 (starts at {spawner?.CombatRoomsEntered}, offset {offset})");
            yield return TakeExit(tag, generator, moveInto, done);
        }

        /// <summary>A level's boss floor: the antechamber and the boss room, nothing else.</summary>
        public void BossFloor(string tag, FloorGenerator generator)
        {
            MessagesNotRepeated($"{tag}-3");
            FloorData floor = generator.Floor;
            check(floor != null && floor.FloorNumber == 3 && floor.IsBossFloor && generator.Rooms.Count == 2 &&
                  generator.BossRoom != null && generator.ExitRoom == null && generator.SideRooms.Count == 0,
                $"{tag}-3 boss floor: antechamber + boss room ({generator.Rooms.Count} rooms, {generator.SideRooms.Count} side rooms)");
            check(generator.StartRoom != null && generator.StartRoom.name.Contains("Antechamber"),
                $"{tag}-3 the boss floor starts in the antechamber ({generator.StartRoom?.name})");
            CheckHud($"{tag}-3", floor);
            CheckCarriedOver($"{tag}-3");
            string intro = floor != null && floor.IntroDialogue != null ? floor.IntroDialogue.Id : "";
            if (intro.Length > 0)
                check(dialogues.Contains(intro), $"{tag}-3 the boss floor's intro beat `{intro}` played");
        }

        /// <summary>
        /// S5 playtest: Elden Necklace's ground messages never repeat within a run: none of this floor's lines was on an
        /// earlier floor of the run, and none twice here. Levels without messages are skipped.
        /// </summary>
        private void MessagesNotRepeated(string tag)
        {
            var messages = UnityEngine.Object.FindAnyObjectByType<Game.Story.GroundMessages>();
            if (messages == null || messages.PlacedLines.Count == 0)
                return;
            var repeats = new List<int>();
            var earlier = new HashSet<int>(messages.EarlierThisRun);
            foreach (int line in messages.PlacedLines)
                if (earlier.Contains(line))
                    repeats.Add(line);
            var distinct = new HashSet<int>(messages.PlacedLines);
            check(repeats.Count == 0 && distinct.Count == messages.PlacedLines.Count && messages.EarlierThisRun.Count > 0,
                $"{tag} no ground message repeats this run: {messages.PlacedLines.Count} new here, {messages.EarlierThisRun.Count} " +
                $"on earlier floors{(repeats.Count > 0 ? "; repeated: " + string.Join(", ", repeats) : "")}");
        }

        // ---------- Helpers ----------

        private void RoomFloorShape(string tag, FloorGenerator generator, int number)
        {
            FloorData floor = generator.Floor;
            int combat = generator.Rooms.Count - 2;
            check(floor != null && floor.FloorNumber == number && !floor.IsBossFloor && generator.ExitRoom != null &&
                  generator.BossRoom == null && combat >= floor.MinRooms && combat <= floor.MaxRooms,
                $"{tag} room floor {number} ({floor?.FloorName}): start + {combat} combat rooms + exit room");
            CheckHud(tag, floor);
            string intro = floor != null && floor.IntroDialogue != null ? floor.IntroDialogue.Id : "";
            if (intro.Length > 0)
                check(dialogues.Contains(intro), $"{tag} the floor's intro beat `{intro}` played");
        }

        private void CheckHud(string tag, FloorData floor)
        {
            var hud = UnityEngine.Object.FindAnyObjectByType<HudController>();
            string shown = hud != null ? hud.LevelShown : "";
            check(floor != null && shown.Contains($"level {floor.LevelNumber}-{floor.FloorNumber}") && shown.Contains(floor.FloorName),
                $"{tag} HUD names the floor ('{shown}')");
        }

        private void Remember()
        {
            upgradesBefore = RunStats.Current.Upgrades.Count;
            suspicionBefore = RunStats.Current.Suspicion;
            var loadout = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerLoadout>() : null;
            weaponsBefore = loadout != null ? loadout.Weapons.Count : -1;
            Health health = PlayerLocator.PlayerHealth;
            healthBefore = health != null && health.Max > 0f ? health.Current / health.Max : 1f;
        }

        private void CheckCarriedOver(string tag)
        {
            var holder = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerStatsHolder>() : null;
            var loadout = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<PlayerLoadout>() : null;
            check(RunStats.Current.Started && !RunStats.Current.Ended && RunStats.Current.Upgrades.Count == upgradesBefore &&
                  RunStats.Current.Suspicion == suspicionBefore && (upgradesBefore == 0 || (holder != null && holder.Stats.Modifiers.Count > 0)),
                $"{tag} the same run carries on: {RunStats.Current.Upgrades.Count} upgrades (had {upgradesBefore}), suspicion " +
                $"{RunStats.Current.Suspicion} (had {suspicionBefore})");
            check(loadout != null && loadout.Weapons.Count == weaponsBefore,
                $"{tag} the weapons carried over ({loadout?.Weapons.Count}, had {weaponsBefore})");
            Health health = PlayerLocator.PlayerHealth;
            float now = health != null && health.Max > 0f ? health.Current / health.Max : -1f;
            check(Mathf.Abs(now - healthBefore) < 0.02f, $"{tag} HP carried over without a heal ({healthBefore:0.00} -> {now:0.00})");
        }

        private static void Teleport(GameObject player, Vector2 position)
        {
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = position;
            Physics2D.SyncTransforms();
        }
    }
}
