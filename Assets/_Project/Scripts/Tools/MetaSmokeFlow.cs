using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Hub;
using Game.LeetGrind;
using Game.Meta;
using Game.Story;
using Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's meta flow (used by PlaytestSmokeTest): title -> new game (confirm wipes the save) -> every
    /// Opening branch -> Hub -> a run that dies (credits kept) -> back to the Hub -> buy a permanent upgrade -> the
    /// full run is started from the desk (PlaytestSmokeTest plays it), followed by the ending and level select.
    /// All saves live in the "smoketest" folder (SaveSystem, -smoketest).
    /// </summary>
    public class MetaSmokeFlow
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;
        private readonly List<string> dialogues;

        public MetaSmokeFlow(Action<bool, string> check, Action<string> log, List<string> dialoguesSeen)
        {
            this.check = check;
            this.log = log;
            dialogues = dialoguesSeen;
        }

        public const string TitleScene = "Title";
        public const string OpeningScene = "Opening";
        public const string HubScene = "Hub";

        public static string ActiveScene => SceneManager.GetActiveScene().name;

        public static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
        }

        public IEnumerator WaitScene(string scene, float seconds = 15f)
        {
            // Not before a scene change that was asked for has happened (SceneFader fades out first).
            yield return WaitFor(() => ActiveScene == scene && (SceneFader.Instance == null || !SceneFader.Instance.Pending), seconds);
            yield return null;
            yield return null; // Start has run
            check(ActiveScene == scene, $"scene {scene} loaded (active: {ActiveScene})");
        }

        // ---------- Title, new game, opening ----------

        public IEnumerator NewGameAndOpening()
        {
            // Fresh smoketest folder.
            if (Directory.Exists(SaveSystem.Folder))
                foreach (string f in Directory.GetFiles(SaveSystem.Folder, "*.json"))
                    File.Delete(f);
            check(SaveSystem.Folder.Replace('\\', '/').EndsWith("/smoketest"), $"smoke test saves live in their own folder ({SaveSystem.Folder})");

            SceneFlow.Load(TitleScene);
            yield return WaitScene(TitleScene);
            // Final (#166): the title plays its own music, Cybershaman (SoundBankBuilder.AddToTitle).
            var titleAudio = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            AudioClip titleMusic = titleAudio != null ? titleAudio.CurrentMusic : null;
            check(titleAudio != null && titleAudio.MusicPlaying && titleMusic != null && titleMusic.name.ToLowerInvariant().Contains("cybershaman"),
                $"title: music playing ({(titleMusic != null ? titleMusic.name : "none")}, volume {(titleAudio != null ? titleAudio.CurrentMusicVolume : 0f):0.00})");
            var title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
            check(title != null && !title.ContinueAvailable, "title: no save, so no continue()");

            // A save to lose: continue() shows; new_game() asks first.
            SaveSystem.UseSlot(SaveSystem.MainSlot);
            SaveSystem.Data.credits = 999;
            SaveSystem.Save();
            SceneFlow.Load(TitleScene);
            yield return WaitScene(TitleScene);
            title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
            check(title != null && title.ContinueAvailable, "title: continue() shows when a save exists");
            yield return new LookSmokeChecks(check, log).TitleSkyline("title"); // S8 item 12
            yield return Screenshot("title");
            title.ShowSettings();
            yield return Screenshot("title_settings");
            yield return CheckSettingsPanel(title.Settings, title.SettingsShown, "title settings()");
            title.HideSettings();
            check(!title.SettingsShown, "title: back closes settings()");
            title.AskNewGame();
            yield return Screenshot("title_confirm");
            check(title.ConfirmOpen && ActiveScene == TitleScene, "new_game() asks before wiping the save");
            title.HideConfirm();
            check(!title.ConfirmOpen && SaveSystem.Data.credits == 999, "saying no keeps the save");
            title.AskNewGame();
            title.NewGame();
            check(SaveSystem.Data.credits == 0 && SaveSystem.IsMainSlot, "yes wipes the save (credits 0)");
            yield return WaitScene(OpeningScene);
            var look = new LookSmokeChecks(check, log); // S19 item 5: the first thing anyone sees
            look.Place("opening", "Opening", skyline: true);
            look.OpeningRoom("opening");
            yield return Screenshot("opening_room");

            // Every branch: three times reloading the Opening, the last one goes on to the Hub.
            var branches = new[] { OpeningOutcome.GaveUp, OpeningOutcome.Failed, OpeningOutcome.CouldntRun, OpeningOutcome.Passed };
            for (int i = 0; i < branches.Length; i++)
            {
                if (i > 0)
                {
                    SceneFlow.Load(OpeningScene);
                    yield return WaitScene(OpeningScene);
                }
                yield return OpeningBranch(branches[i], last: i == branches.Length - 1);
            }
        }

        private IEnumerator OpeningBranch(OpeningOutcome want, bool last)
        {
            var opening = UnityEngine.Object.FindAnyObjectByType<OpeningSequence>();
            var editor = UnityEngine.Object.FindAnyObjectByType<JavaEditorScreen>();
            check(opening != null && editor != null, $"opening ({want}): sequence and Java editor in the scene");
            if (opening == null || editor == null)
                yield break;
            dialogues.Clear();
            yield return WaitFor(() => editor.IsOpen, 15f);
            check(editor.IsOpen && dialogues.Contains("opening-intro") && editor.Problem != null && editor.Problem.Id == "three-sum",
                $"opening ({want}): intro line, then the editor opens with Three Sum");
            if (last)
                yield return Screenshot("opening_editor");

            switch (want)
            {
                case OpeningOutcome.GaveUp:
                    editor.Close();
                    break;
                case OpeningOutcome.Failed:
                    editor.ResetCode();
                    editor.Submit();
                    yield return WaitFor(() => !editor.IsRunning, 25f);
                    editor.Close();
                    break;
                case OpeningOutcome.CouldntRun:
                    opening.ReportResult(new JudgeResult { Verdict = JudgeVerdict.CouldNotRun, Message = "smoke: runner error" });
                    editor.Close();
                    break;
                case OpeningOutcome.Passed:
                    editor.Code = editor.Problem.ReferenceSolution;
                    editor.Submit();
                    yield return WaitFor(() => !editor.IsOpen, 30f); // closes itself after an accepted submit
                    break;
            }
            string branchId = want == OpeningOutcome.Passed ? "opening-passed" : want == OpeningOutcome.Failed ? "opening-failed" :
                want == OpeningOutcome.CouldntRun ? "opening-couldnt-run" : "opening-gave-up";
            yield return WaitFor(() => dialogues.Contains(branchId), 5f);
            check(opening.Outcome == want && dialogues.Contains(branchId), $"opening branch {want}: plays `{branchId}` ({opening.Outcome})");
            if (!last)
                yield break;

            yield return WaitFor(() => dialogues.Contains("opening-mute"), 10f);
            check(dialogues.Contains("opening-mute") && dialogues.IndexOf("opening-mute") > dialogues.IndexOf(branchId),
                "opening: \"ASSIST, mute.\" after the branch");
            check(StorySmokeChecks.Shown.Exists(l => l.Id == "opening-intro" && l.Card && l.CardText == "11:48 PM"),
                "opening: the 11:48 PM card");
            yield return FirstMorning();
            yield return FirstEvening();
        }

        // ---------- Day cycle (script v2) ----------

        public const string WorkplaceScene = "Workplace";

        public static WorkplaceSequence Work => UnityEngine.Object.FindAnyObjectByType<WorkplaceSequence>();

        /// <summary>The first morning at work: the card, ASSIST's task, the title on his monitor, the copy; then home.</summary>
        private IEnumerator FirstMorning()
        {
            yield return WaitScene(WorkplaceScene, 20f);
            check(SaveSystem.Data.openingSeen && !SaveSystem.Data.archiveFound, "opening-seen flag saved; the archive isn't found yet");
            WorkplaceSequence work = Work;
            check(work != null && work.Current == WorkplaceSequence.Visit.FirstMorning && !work.Skippable,
                $"workplace: the first morning (not skippable) ({work?.Current})");
            if (work == null)
                yield break;
            yield return WaitFor(() => work.MonitorTitleShown, 15f);
            check(work.MonitorTitleShown && dialogues.Contains("work-first-morning") && !dialogues.Contains("work-first-archive"),
                "first morning: ASSIST's task, then a title screen flickers on his monitor");
            new LookSmokeChecks(check, log).Place("workplace", "Workplace"); // S8 item 12
            yield return Screenshot("workplace_first_morning");
            check(StorySmokeChecks.Shown.Exists(l => l.Id == "work-first-morning" && l.Card && l.CardText.StartsWith("8:02 AM. Archive Division, floor 31.")),
                "first morning: the 8:02 AM card");
            yield return WaitScene(HubScene, 20f);
            check(dialogues.Contains("work-first-archive") && SaveSystem.Data.archiveFound &&
                  StorySmokeChecks.Shown.Exists(l => l.Id == "work-first-archive" && l.System && l.Text.StartsWith("copying archive/")),
                "first morning: his lines, the archive copied to his implant (system text), then home; archive-found saved");
        }

        /// <summary>The first evening at home: 7:15 PM, the copy to the old laptop, "Just one."</summary>
        private IEnumerator FirstEvening()
        {
            yield return WaitFor(() => dialogues.Contains("hub-first-evening"), 5f);
            yield return new WaitForSecondsRealtime(0.3f);
            check(Hub != null && Hub.ArrivalLine != null && Hub.ArrivalLine.Id == "hub-first-evening" && SaveSystem.Data.firstEveningSeen &&
                  StorySmokeChecks.Shown.Exists(l => l.Id == "hub-first-evening" && l.Card && l.CardText == "7:15 PM") &&
                  StorySmokeChecks.Shown.Exists(l => l.Id == "hub-first-evening" && l.System && l.Text.Contains("old laptop")),
                "first evening: the 7:15 PM card, the copy to the old laptop, his lines; flag saved");
            yield return WaitFor(() => !GamePause.IsPaused, 5f);
            yield return null;
            CheckDeskHint("first evening", expectShown: true); // S22
            new LookSmokeChecks(check, log).Place("hub", "Hub", skyline: true); // S8 item 12
            new LookSmokeChecks(check, log).HubMotion("hub"); // look pass 3 item 7
            new LookSmokeChecks(check, log).HubWindow("hub"); // S10
            yield return Screenshot("hub");
            yield return Apartment(firstEvening: true);
        }

        /// <summary>
        /// Things in the apartment: the window, the old laptop and the fridge are always there; the dragon drawing and the
        /// dice after their fragments were picked; the laptop opened again (frog game) after reaching Elden Necklace.
        /// The first evening uses the window (its line plays once); after the full run, the reopened laptop.
        /// </summary>
        public IEnumerator Apartment(bool firstEvening)
        {
            HubDirector hub = Hub;
            if (hub == null)
                yield break;
            SaveData save = SaveSystem.Data;
            bool Shown(string id) => hub.Thing(id) != null && hub.Thing(id).gameObject.activeSelf;
            bool reached2 = save.furthestLevel >= 2;
            check(Shown("window") && Shown("fridge") && Shown("laptop") != reached2 && Shown("laptop-frog") == reached2 &&
                  Shown("drawing") == save.HasBestiary("fridge-drawing") && Shown("dice") == save.HasBestiary("lucky-dice"),
                $"apartment: window, fridge; laptop {(reached2 ? "opened again (reached Elden Necklace)" : "closed")}; drawing " +
                $"{Shown("drawing")}, dice {Shown("dice")} (fragments picked: {save.HasBestiary("fridge-drawing")}, {save.HasBestiary("lucky-dice")})");
            string id = firstEvening ? "window" : "laptop-frog";
            string line = firstEvening ? "hub-window" : "hub-laptop-frog";
            ApartmentObject thing = hub.Thing(id);
            if (thing == null || !thing.Usable)
            {
                check(thing != null && thing.Seen, $"apartment: {id} can be used (or was already)");
                yield break;
            }
            yield return WaitFor(() => !GamePause.IsPaused && UnityEngine.Object.FindAnyObjectByType<DialogueRunner>() is DialogueRunner r && !r.IsPlaying, 8f);
            thing.Interactable.Use();
            yield return WaitFor(() => dialogues.Contains(line), 3f);
            if (!firstEvening)
                yield return Screenshot("hub_laptop_frog");
            yield return WaitFor(() => !GamePause.IsPaused, 8f);
            check(dialogues.Contains(line) && thing.Seen && !thing.Usable && save.HasApartmentSeen(id),
                $"apartment: E on the {id} plays `{line}` once (saved; no prompt after)");
        }

        /// <summary>
        /// A work day after a run: the next-day card, then ASSIST's line from the expected tier (or the Core line), then
        /// home with the "Evening." card. Optionally skips it (a work day seen before).
        /// </summary>
        public IEnumerator WorkDay(string tag, string expectedTier, bool skip = false, bool expectCoreLine = false, bool expectEmptyChair = false)
        {
            int daysBefore = SaveSystem.Data.workDays;
            yield return WaitScene(WorkplaceScene, 20f);
            WorkplaceSequence work = Work;
            check(work != null && work.Current == WorkplaceSequence.Visit.WorkDay && work.Skippable == (daysBefore > 0),
                $"{tag}: a work day ({work?.Current}), skippable only after the first ({work?.Skippable}, {daysBefore} before)");
            if (work == null)
                yield break;
            bool chairAtStart = work.EmptyChairShown;
            check(chairAtStart == !SaveSystem.Data.emptyChairCardSeen, $"{tag}: the empty chair is there until its card has played ({chairAtStart})");
            if (skip)
            {
                yield return new WaitForSecondsRealtime(0.3f);
                work.Skip();
                yield return WaitScene(HubScene, 10f);
                check(SaveSystem.Data.workDays == daysBefore + 1, $"{tag}: skip goes home and still counts the day ({SaveSystem.Data.workDays})");
            }
            else
            {
                bool shot = false;
                bool chairLast = chairAtStart;
                float end = Time.realtimeSinceStartup + 25f;
                while (ActiveScene == WorkplaceScene && Time.realtimeSinceStartup < end)
                {
                    if (work != null)
                        chairLast = work.EmptyChairShown;
                    if (!shot && work != null && work.PlayedLine != null)
                    {
                        shot = true;
                        yield return PlaytestSmokeTest.ScreenshotFullLine($"workday_{tag.Replace(' ', '_')}");
                    }
                    yield return null;
                }
                yield return WaitScene(HubScene, 10f);
                bool nextDay = StorySmokeChecks.Shown.Exists(l => l.Id == "work-next-day" && l.Card && l.CardText == "The next day.");
                if (expectCoreLine)
                    check(nextDay && work.PlayedLine != null && work.PlayedLine.Id == "work-after-core-death" && !SaveSystem.Data.diedInCore,
                        $"{tag}: after a death in the Core, ASSIST's special line instead of a tier line ({work.PlayedLine?.Id})");
                else
                    check(nextDay && work.PlayedTier == expectedTier && work.PlayedLine != null && work.PlayedLine.Id.StartsWith($"work-{TierPrefix(expectedTier)}-"),
                        $"{tag}: the next-day card, then ASSIST's {expectedTier} line ({work.PlayedTier}: {work.PlayedLine?.Id}; " +
                        $"{SaveSystem.Data.runCount} runs, furthest level {SaveSystem.Data.furthestLevel})");
                if (work.PlayedDetail != null)
                    log($"{tag}: small detail `{work.PlayedDetail.Id}`");
                check(work.PlayedEmptyChair == expectEmptyChair && (!expectEmptyChair || (SaveSystem.Data.emptyChairCardSeen && chairAtStart && !chairLast)),
                    $"{tag}: the empty-chair card {(expectEmptyChair ? "plays (note 9 found) and the chair is gone after it" : "doesn't play")} " +
                    $"({work.PlayedEmptyChair}, chair {chairAtStart} -> {chairLast})");
            }
            yield return WaitFor(() => dialogues.Contains("hub-evening"), 5f);
            check(Hub != null && Hub.ArrivalLine != null && Hub.ArrivalLine.Id == "hub-evening", $"{tag}: home, \"Evening.\"");
            yield return WaitFor(() => !GamePause.IsPaused, 5f);
        }

        private static string TierPrefix(string tier) => tier == "threatening" ? "threat" : tier;

        /// <summary>The tiers: polite for runs 1-3, firm from run 4 or Elden Necklace, threatening from run 8 or the Core.</summary>
        private void CheckWorkTiers(WorkplaceSequence work)
        {
            if (work == null)
                return;
            string Tier(int runs, int level) => work.TierFor(runs, level)?.name ?? "";
            check(Tier(1, 1) == "polite" && Tier(3, 1) == "polite" && Tier(4, 1) == "firm" && Tier(1, 2) == "firm" &&
                  Tier(7, 2) == "firm" && Tier(8, 1) == "threatening" && Tier(1, 3) == "threatening",
                "work tiers: polite runs 1-3, firm from run 4 or Elden Necklace, threatening from run 8 or the Core");
        }

        // ---------- Hub, death run, shop ----------

        public HubDirector Hub => UnityEngine.Object.FindAnyObjectByType<HubDirector>();

        /// <summary>Hub -> desk -> Level 1: clears one combat room (credits), then dies -> Hub with the credits kept.</summary>
        public IEnumerator DeathRun(Func<IEnumerator> clearOneRoom, GamepadSmokeChecks gamepad = null)
        {
            HubDirector hub = Hub;
            check(hub != null && hub.Desk != null && hub.Terminal != null && hub.Shop != null, "hub: desk, terminal and shop");
            if (hub == null)
                yield break;
            int runsBefore = SaveSystem.Data.runCount;
            hub.UseDesk();
            yield return WaitScene("Level1_Cyberjunk");
            yield return new WaitForSecondsRealtime(1.5f);
            check(SaveSystem.Data.runCount == runsBefore + 1 && RunStats.Current.Launched, $"desk starts a run (run count {SaveSystem.Data.runCount})");

            yield return ControlsCardChecks(gamepad);
            yield return Tutorial();
            yield return clearOneRoom();
            int earned = RunStats.Current.CreditsEarned;
            check(earned > 0 && SaveSystem.Data.credits == earned, $"clearing a room earned credits ({earned}, saved {SaveSystem.Data.credits})");
            var hud = UnityEngine.Object.FindAnyObjectByType<HudController>();
            bool hudShows = false;
            if (hud != null)
                foreach (UnityEngine.UI.Text t in hud.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    hudShows |= t.name == "CreditsText" && t.text.Contains(earned.ToString());
            check(hudShows, "HUD shows the credits");

            Health health = PlayerLocator.PlayerHealth;
            while (health.IsInvincible)
                health.ReleaseInvincibilityLock();
            health.Kill();
            var end = UnityEngine.Object.FindAnyObjectByType<RunEndScreen>();
            yield return WaitFor(() => end != null && end.IsShown, 6f);
            check(end != null && end.IsShown && RunStats.Current.Result == RunResult.Died, "dying shows the death screen");
            string stats = end != null ? end.ShownStats : "";
            bool allStats = true;
            foreach (string key in new[] { "time", "rooms_cleared", "kills", "damage_dealt", "upgrades", "fragments", "suspicion", "credits_earned", "killed_by" })
                allStats &= stats.Contains(key);
            check(allStats && stats.Contains($"+{earned}"), "death screen: time, rooms, kills, damage dealt, upgrades, fragments, suspicion, credits earned, killed by");
            check(end != null && end.ShownSubtitle.Contains("ASSIST") && end.ShownSubtitle.Contains("That's okay. I can just do it for you."),
                $"death screen: ASSIST's line for dying in Cyberjunk 2177 ('{end?.ShownSubtitle}')");
            yield return Screenshot("death_screen");
            end.Restart(); // sleep(): the next work day, then home
            yield return WorkDay("work day 1", "polite");
            check(SaveSystem.Data.credits == earned, $"back in the Hub with the credits kept ({SaveSystem.Data.credits})");
        }

        /// <summary>
        /// S22: the first-run controls card opens after Level 1's opening beat (paused), lists the basics for the keyboard,
        /// switches to the gamepad's buttons, closes with B (keyboard close: Close(), as the button does), and saves its flag.
        /// </summary>
        private IEnumerator ControlsCardChecks(GamepadSmokeChecks gamepad)
        {
            var card = UnityEngine.Object.FindAnyObjectByType<ControlsCard>();
            yield return WaitFor(() => card != null && card.IsOpen, 8f);
            check(card != null && card.IsOpen && GamePause.IsPaused && !SaveSystem.Data.controlsCardSeen,
                "controls card: the first run opens it in the start room, game paused");
            if (card == null || !card.IsOpen)
                yield break;
            check(dialogues.Contains("floor-1-1-intro"), "controls card: opens after the level's opening beat (floor-1-1-intro)");
            string keys = card.ShownText;
            check(keys.Contains("W A S D") && keys.Contains("mouse") && keys.Contains("left click") && keys.Contains("Space") &&
                  keys.Contains("right click") && keys.Contains("Q") && keys.Contains("flask") && keys.Contains("Esc") &&
                  keys.Contains("controls();"),
                "controls card: move, aim, shoot, dash, special, swap, flask, pause and where the full list is (keyboard)");
            yield return Screenshot("controls_card");
            yield return new WaitForSecondsRealtime(0.5f); // past the card's input delay
            if (gamepad != null)
                yield return gamepad.CloseControlsCard(card);
            else
                card.Close();
            yield return null;
            check(!card.IsOpen && !card.Pending && !GamePause.IsPaused && SaveSystem.Data.controlsCardSeen,
                "controls card: closed, the game resumes, shown-once flag saved");
        }

        /// <summary>First run, first room: every prompt in order, each gone once done; the flag is saved.</summary>
        private IEnumerator Tutorial()
        {
            var tutorial = UnityEngine.Object.FindAnyObjectByType<TutorialPrompts>();
            check(tutorial != null && tutorial.Running && tutorial.CurrentAction == "move" && !SaveSystem.Data.tutorialDone,
                $"tutorial: first run shows the first prompt ('{tutorial?.CurrentText}')");
            yield return Screenshot("tutorial_hud_minimap");
            if (tutorial == null || !tutorial.Running)
                yield break;
            tutorial.Notify("dash");
            check(tutorial.CurrentAction == "move", "tutorial: doing something else doesn't skip a prompt");
            var order = new[] { "move", "shoot", "dash", "special", "swap", "flask", "build", "pause" };
            bool inOrder = true;
            foreach (string action in order)
            {
                inOrder &= tutorial.CurrentAction == action;
                tutorial.Notify(action);
                yield return null;
            }
            check(inOrder && !tutorial.Running, "tutorial: move, shoot, dash, special, swap, flask, build, pause, one at a time");
            check(SaveSystem.Data.tutorialDone, "tutorial-done flag saved");
        }

        /// <summary>Called on the full run's Level 1: the tutorial is over for good.</summary>
        public void CheckNoTutorial()
        {
            var tutorial = UnityEngine.Object.FindAnyObjectByType<TutorialPrompts>();
            check(tutorial != null && !tutorial.Running, "tutorial: not shown again on the next run");
            var card = UnityEngine.Object.FindAnyObjectByType<ControlsCard>();
            check(card != null && !card.IsOpen && !card.Pending, "controls card: not shown again on the next run");
        }

        /// <summary>S22: the Hub's "go to the desk" line, read with the keyboard's or the gamepad's key.</summary>
        public static DeskHint DeskHint => UnityEngine.Object.FindAnyObjectByType<DeskHint>();

        /// <param name="expectShown">The desk hasn't been opened yet (the line shows whenever nothing pauses).</param>
        public void CheckDeskHint(string tag, bool expectShown)
        {
            DeskHint hint = DeskHint;
            string keyboard = hint != null ? hint.TextFor(false) : "";
            bool wantShown = expectShown && !GamePause.IsPaused;
            check(hint != null && keyboard.Contains("desk.open();") && keyboard.Contains("[E]") &&
                  hint.TextFor(true).Contains("[Y]") && hint.Shown == wantShown &&
                  (!wantShown || hint.ShownText == keyboard) && SaveSystem.Data.deskOpened == !expectShown,
                $"{tag}: the desk line is {(wantShown ? "shown" : expectShown ? "hidden while paused" : "gone")} " +
                $"('{hint?.ShownText}', paused {GamePause.IsPaused}, desk opened {SaveSystem.Data.deskOpened})");
        }

        /// <summary>Buys the max-HP permanent upgrade at the terminal.</summary>
        public IEnumerator BuyUpgrade()
        {
            HubDirector hub = Hub;
            UpgradeShopScreen shop = hub != null ? hub.Shop : null;
            if (shop == null)
            {
                check(false, "shop in the Hub");
                yield break;
            }
            yield return WaitFor(() => !GamePause.IsPaused, 5f); // arrival line done
            hub.Terminal.Use();
            check(shop.IsOpen && Time.timeScale == 0f, "terminal opens the upgrade shop (paused)");
            yield return Screenshot("shop");
            MetaUpgradeData maxHp = null;
            foreach (MetaUpgradeData u in shop.Upgrades)
                if (u != null && u.Kind == MetaUpgradeKind.Stat && u.Stat == StatType.MaxHealth)
                    maxHp = u;
            check(shop.Upgrades.Count == 5 && maxHp != null && maxHp.MaxLevel == 3, $"shop sells 5 permanent upgrades with 3 levels ({shop.Upgrades.Count})");
            int cost = PermanentUpgrades.NextCost(maxHp);
            if (SaveSystem.Data.credits < cost)
            {
                check(!shop.Buy(maxHp) && PermanentUpgrades.LevelOf(maxHp) == 0, $"can't buy with too few credits ({SaveSystem.Data.credits} < {cost})");
                SaveSystem.AddCredits(cost - SaveSystem.Data.credits + 15); // smoke only: top up to afford it
            }
            int credits = SaveSystem.Data.credits;
            bool bought = shop.Buy(maxHp);
            check(bought && PermanentUpgrades.LevelOf(maxHp) == 1 && SaveSystem.Data.credits == credits - cost,
                $"bought {maxHp?.DisplayName} level 1 for {cost} ({credits} -> {SaveSystem.Data.credits})");
            yield return WaitFor(() => dialogues.Contains("shop-first-purchase"), 5f);
            int his = dialogues.IndexOf("shop-buy-meta-max-hp"), assist = dialogues.IndexOf("shop-first-purchase");
            check(his >= 0 && assist > his && SaveSystem.Data.firstPurchaseSeen,
                $"first purchase ever: his Ergonomic Chair line, then ASSIST's ({string.Join(",", dialogues)})");
            yield return WaitFor(() => UnityEngine.Object.FindAnyObjectByType<DialogueRunner>() is DialogueRunner r && !r.IsPlaying, 5f);

            // A second purchase: only his line for that upgrade.
            MetaUpgradeData second = null;
            foreach (MetaUpgradeData u in shop.Upgrades)
                if (u != null && u.Id == "meta-damage")
                    second = u;
            if (second != null && SaveSystem.Data.credits < PermanentUpgrades.NextCost(second))
                SaveSystem.AddCredits(PermanentUpgrades.NextCost(second) - SaveSystem.Data.credits); // smoke only
            dialogues.Clear();
            check(second != null && shop.Buy(second), "bought a second permanent upgrade (Mechanical Keyboard)");
            yield return WaitFor(() => dialogues.Contains("shop-buy-meta-damage"), 3f);
            yield return new WaitForSecondsRealtime(0.5f);
            check(dialogues.Contains("shop-buy-meta-damage") && !dialogues.Contains("shop-first-purchase"),
                $"later purchases: only his line for that upgrade ({string.Join(",", dialogues)})");
            int withLines = 0;
            foreach (MetaUpgradeData u in shop.Upgrades)
                if (shop.LineFor(u) != null && shop.LineFor(u).Lines.Count > 0 && shop.LineFor(u).Lines[0].speaker == "4471")
                    withLines++;
            check(withLines == shop.Upgrades.Count, $"every permanent upgrade has his reaction line ({withLines}/{shop.Upgrades.Count})");
            yield return WaitFor(() => UnityEngine.Object.FindAnyObjectByType<DialogueRunner>() is DialogueRunner r && !r.IsPlaying, 5f);
            shop.Close();
            check(!shop.IsOpen && Time.timeScale > 0f, "shop closes");
        }

        /// <summary>
        /// Pause menu (#51) in a level: opens and pauses, never on the frame something else closed, controls lists every
        /// key, settings change the volume, build() opens the build screen, resume() resumes.
        /// </summary>
        public IEnumerator PauseMenuChecks()
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
            var build = UnityEngine.Object.FindAnyObjectByType<BuildScreen>();
            check(menu != null && build != null, "pause menu and build screen in the level");
            if (menu == null || build == null)
                yield break;
            yield return WaitFor(() => !GamePause.IsPaused, 5f);
            yield return null;
            check(menu.Open() && menu.IsOpen && Time.timeScale == 0f && GamePause.PlayerInputLocked, "Esc: pause menu opens and pauses");
            menu.Close();
            check(!menu.IsOpen && Time.timeScale > 0f, "resume() closes it and the game resumes");

            yield return null;
            build.Open();
            yield return null; // a frame with the build screen open
            build.Close();     // the Esc press that closed it...
            check(!menu.CanOpen, "...doesn't also open the pause menu on the same press");
            yield return null;
            yield return null;
            check(menu.CanOpen, "the next Esc press can open it");

            menu.Open();
            yield return Screenshot("pause_menu");
            menu.ShowControls();
            yield return Screenshot("pause_controls");
            string controls = menu.ControlsText;
            check(menu.ControlsShown && controls.Contains("pause") && controls.Contains("Esc") && controls.Contains("flask") &&
                  controls.Contains("build screen") && controls.Contains("Tab") && controls.Contains("swap") &&
                  controls.Contains("// mouse recommended"), "controls() lists every key, and recommends the mouse");
            menu.ShowMain();
            menu.ShowSettings();
            yield return Screenshot("pause_settings");
            yield return CheckSettingsPanel(menu.Settings, menu.SettingsShown, "pause settings()");
            menu.ShowMain();
            menu.OpenBuild();
            check(!menu.IsOpen && build.IsOpen && Time.timeScale == 0f, "build() opens the build screen");
            build.Close();
            yield return null;
            check(!GamePause.IsPaused, "game resumes after the build screen");
        }

        /// <summary>A run left through the pause menu: quit_to_hub() is a night over: the next work day, then home.</summary>
        public IEnumerator QuitToHubRun()
        {
            HubDirector hub = Hub;
            if (hub == null)
                yield break;
            yield return WaitFor(() => !GamePause.IsPaused, 5f);
            // The desk opens its menu (no notes found yet), and start_run() in it starts the run.
            DeskMenu desk = hub.DeskMenu;
            check(desk != null, "hub: the desk has its menu");
            if (desk != null)
            {
                // S22: the desk line stays until the desk menu opens (the death run went in through UseDesk()).
                yield return null; // the line comes back the frame after a pause ends
                CheckDeskHint("hub, desk never opened", expectShown: true);
                hub.Desk.Use();
                check(SaveSystem.Data.deskOpened && DeskHint != null && !DeskHint.Shown,
                    "desk.open(): the desk line is gone for good (flag saved)");
                check(desk.IsOpen && GamePause.IsPaused && desk.NotesLabel.Contains($"0 of {desk.Notes?.NoteCount}"),
                    $"desk.open(): the desk menu, paused, notes '{desk.NotesLabel}'");
                desk.OpenNotes();
                check(!desk.NotesOpen, "notes_4472/ stays shut with no notes found");
                yield return Screenshot("desk_menu");
                desk.StartRun();
            }
            else
                hub.UseDesk();
            yield return WaitScene("Level1_Cyberjunk");
            yield return new WaitForSecondsRealtime(1f);
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
            dialogues.Clear();
            check(menu != null && menu.Open(), "pause menu opens in a new run");
            // As if the last run had died in the Core: this work day plays ASSIST's special line instead.
            SaveSystem.Data.diedInCore = true;
            menu?.QuitToHub();
            check(RunStats.Current.Result == RunResult.Quit, "quit_to_hub(): the run ends as quit");
            yield return WaitScene(WorkplaceScene, 10f);
            CheckWorkTiers(Work);
            yield return WorkDay("work day 2", "polite", expectCoreLine: true);

            // A work day seen before can be skipped (straight from the Hub: no run needed for this one).
            DayCycle.EndOfRun(null);
            yield return WorkDay("work day 3 (skipped)", "polite", skip: true);
        }

        /// <summary>
        /// Level select (#42), after the full run: Title -> continue() -> Hub; the desk now offers Levels 1-3; starting at
        /// Level 3 gives 4 free picks per skipped level (8), on the upgrade screen; then quit to the Hub.
        /// </summary>
        public IEnumerator LevelSelect()
        {
            SceneFlow.Load(TitleScene);
            yield return WaitScene(TitleScene);
            var title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
            check(title != null && title.ContinueAvailable && SaveSystem.Data.highestUnlockedLevel == 3,
                $"beating the bosses unlocked Levels 2 and 3 (highest {SaveSystem.Data.highestUnlockedLevel}); continue() shows");
            title?.Continue();
            yield return WaitScene(HubScene);
            yield return WaitFor(() => !GamePause.IsPaused, 5f);
            HubDirector hub = Hub;
            yield return Apartment(firstEvening: false);
            yield return DeskNotes(hub);
            hub.UseDesk();
            // Script v2: the Core is never chosen (ASSIST forces him in after Godrick), so the desk offers Levels 1-2 only.
            check(hub.LevelSelectOpen && hub.LevelChoices == 2 && SaveSystem.Data.highestUnlockedLevel == 3,
                $"the desk opens the level select with Levels 1 and 2 only, though the Core is unlocked ({hub.LevelChoices})");
            yield return Screenshot("level_select");
            hub.CloseLevelSelect();
            check(!hub.LevelSelectOpen && !GamePause.IsPaused, "back closes the level select");
            hub.UseDesk();
            hub.StartRun(3, fromLevelSelect: true);
            yield return null;
            check(ActiveScene == HubScene && hub.LevelSelectOpen, "the desk can't start a run in the Core");
            hub.StartRun(2, fromLevelSelect: true);
            yield return WaitScene("Level2_EldenNecklace");
            int owed = RunStats.Current.PendingFreePicks;
            var progression = UnityEngine.Object.FindAnyObjectByType<RunManager>()?.Progression;
            int perLevel = progression != null ? progression.FreePicksPerSkippedLevel : 4;
            check(RunStats.Current.FromLevelSelect && RunStats.Current.StartLevel == 2 && owed == perLevel,
                $"starting at Level 2: {owed} free picks ({perLevel} per skipped level)");
            var screen = UnityEngine.Object.FindAnyObjectByType<UpgradeScreen>();
            int picks = 0;
            float deadline = Time.realtimeSinceStartup + 40f;
            while (picks < perLevel && Time.realtimeSinceStartup < deadline)
            {
                yield return WaitFor(() => screen != null && screen.IsOpen, 8f);
                if (screen == null || !screen.IsOpen)
                    break;
                yield return new WaitForSecondsRealtime(0.45f); // the screen ignores clicks for a moment
                screen.Pick(0);
                picks++;
                yield return null;
            }
            check(picks == perLevel && RunStats.Current.Upgrades.Count == perLevel && RunStats.Current.PendingFreePicks == 0,
                $"took {picks} free picks one after another ({RunStats.Current.Upgrades.Count} upgrades)");
            var tutorial = UnityEngine.Object.FindAnyObjectByType<TutorialPrompts>();
            check(tutorial == null || !tutorial.Running, "no tutorial on a level-select run");
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
            yield return WaitFor(() => !GamePause.IsPaused, 5f);
            yield return null;
            yield return null;
            menu?.Open();
            dialogues.Clear();
            menu?.QuitToHub();
            // A run has reached the Core, so ASSIST threatens at work now; note 9 was found, so the chair is gone.
            yield return WorkDay("work day after the Core", "threatening", expectEmptyChair: true);
            yield return HubMenu();
        }

        /// <summary>After the full run (every floor's note read): the desk's notes_4472/ lists all of them and rereads one.</summary>
        private IEnumerator DeskNotes(HubDirector hub)
        {
            DeskMenu desk = hub != null ? hub.DeskMenu : null;
            if (desk == null || !desk.Open())
            {
                check(false, "the desk menu opens after the run");
                yield break;
            }
            int total = desk.Notes.NoteCount;
            check(total == 9 && desk.NotesLabel.Contains($"{total} of {total}"), $"desk: every note found ('{desk.NotesLabel}')");
            desk.OpenNotes();
            NotesScreen notes = desk.Notes;
            check(desk.NotesOpen && notes.Readable == total && notes.CountShown.Contains($"{total} of {total}"),
                $"notes_4472/: {notes.Readable} notes to reread ({notes.CountShown})");
            check(notes.Show(0) && notes.ShownText.Contains("debug port") && notes.Show(total - 1) && notes.ShownText.Contains("reassigned"),
                $"rereading notes 1 and {total}: '{notes.ShownText}'");
            yield return Screenshot("desk_notes");
            desk.CloseNotes();
            check(desk.IsOpen && !desk.NotesOpen, "back from the notes returns to the desk menu");
            desk.Close();
            check(!desk.IsOpen && !GamePause.IsPaused, "close() closes the desk menu");
            yield return null;
            yield return null;
        }

        /// <summary>
        /// Only with -smoketest -unlockAll (instead of the full smoke test): on a fresh save, the desk offers all three
        /// levels without changing the save, and starting Level 3 from the desk works.
        /// </summary>
        public IEnumerator UnlockAll()
        {
            SaveSystem.UseSlot(SaveSystem.MainSlot);
            SaveSystem.Wipe(); // a fresh save in the smoketest folder (the title already loaded the last run's)
            check(SaveSystem.Data.highestUnlockedLevel == 1, $"-unlockAll: fresh save, only Level 1 unlocked in it ({SaveSystem.Data.highestUnlockedLevel})");
            SceneFlow.Load(HubScene);
            yield return WaitScene(HubScene);
            yield return WaitFor(() => !GamePause.IsPaused, 10f);
            HubDirector hub = Hub;
            hub.UseDesk();
            check(hub.LevelSelectOpen && hub.LevelChoices == 3 && hub.PlayableLevelChoices == 3,
                $"-unlockAll: the desk offers all 3 levels ({hub.PlayableLevelChoices} playable)");
            yield return Screenshot("unlockall_level_select");
            hub.CloseLevelSelect();
            check(SaveSystem.Data.highestUnlockedLevel == 1, "-unlockAll: the save's unlocked levels are unchanged");
            hub.StartRun(3, fromLevelSelect: true);
            yield return WaitScene("Level3_Core");
            check(SceneManager.GetActiveScene().name == "Level3_Core" && RunStats.Current.StartLevel == 3,
                "-unlockAll: a run starts at Level 3 from the desk");
            yield return CoreLogoutDisabled("-unlockAll");
        }

        /// <summary>The forced Core: quit_to_hub() shows "logout disabled" and does nothing.</summary>
        public IEnumerator CoreLogoutDisabled(string tag)
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
            yield return WaitFor(() => menu != null && menu.QuitToHubDisabled, 5f);
            check(menu != null && menu.QuitToHubDisabled, $"{tag}: in the Core, quit_to_hub() is disabled (logout disabled)");
            if (menu == null)
                yield break;
            string scene = ActiveScene;
            menu.QuitToHub();
            yield return null;
            yield return null;
            check(ActiveScene == scene && !RunStats.Current.Ended, $"{tag}: quit_to_hub() in the Core does nothing");
        }

        /// <summary>The Hub's Esc menu: resume, controls, settings, quit to title; no build() or quit_to_hub(). Ends on the Title.</summary>
        public IEnumerator HubMenu()
        {
            yield return WaitFor(() => !GamePause.IsPaused, 5f); // the arrival line
            yield return null;
            yield return null;
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenu>();
            check(menu != null && menu.CanOpen, "Hub: Esc can open the menu");
            if (menu == null)
                yield break;
            HubDirector home = Hub;
            DialogueData assistBefore = home != null ? home.AssistHomeLine : null;
            yield return new LeetGrindSmokeChecks(check, log).Terminal(Hub); // stretch #7
            // ASSIST at home after a LeetGrind solve (once; one ASSIST line an evening at most).
            yield return WaitFor(() => home != null && home.AssistHomeLine != null, 3f);
            yield return WaitFor(() => UnityEngine.Object.FindAnyObjectByType<DialogueRunner>() is DialogueRunner r && !r.IsPlaying && !GamePause.IsPaused, 8f);
            check(home != null && (assistBefore != null ? home.AssistHomeLine == assistBefore
                                                        : home.AssistHomeLine != null && home.AssistHomeLine.Id == "hub-assist-leetgrind" &&
                                                          SaveSystem.Data.HasAssistHomeSeen("hub-assist-leetgrind")),
                $"Hub: after a LeetGrind solve ASSIST offers to do them (unless it already spoke this evening: {assistBefore?.Id}; now {home?.AssistHomeLine?.Id})");
            yield return new BestiarySmokeChecks(check, log).Hub(menu, Hub?.DeskMenu); // stretch #6
            yield return WaitFor(() => menu.CanOpen, 3f);
            check(menu.Open() && menu.IsOpen && Time.timeScale == 0f, "Hub: Esc opens the menu (paused)");
            check(!menu.HasBuild && !menu.HasQuitToHub && menu.HasQuitToTitle,
                $"Hub menu: no build() or quit_to_hub(), has quit_to_title() (build {menu.HasBuild}, hub {menu.HasQuitToHub})");
            yield return Screenshot("hub_menu");
            menu.ShowControls();
            check(menu.ControlsShown && menu.ControlsText.Contains("Hub"), "Hub menu: controls()");
            menu.ShowMain();
            menu.ShowSettings();
            check(menu.SettingsShown, "Hub menu: settings()");
            menu.ShowMain();
            menu.Close();
            check(!menu.IsOpen && !GamePause.IsPaused, "Hub menu: resume()");
            yield return null;
            yield return null;
            menu.Open();
            menu.QuitToTitle();
            yield return WaitScene(TitleScene);
        }

        private static IEnumerator Screenshot(string name) => PlaytestSmokeTest.Screenshot(name);

        /// <summary>
        /// The ending (#49): the victory screen after ASSIST continues to it; notifications fill the screen, he walks out
        /// and says his line, the card (his name, then "Former Employee 4471"), the credits, then the Title; game-beaten.
        /// </summary>
        public IEnumerator Ending()
        {
            var end = UnityEngine.Object.FindAnyObjectByType<RunEndScreen>();
            check(end != null && end.IsShown && end.ContinuesToEnding, "victory screen after ASSIST: continue() to the ending");
            if (end == null)
                yield break;
            yield return Screenshot("victory_screen");
            dialogues.Clear();
            PlaytestSmokeTest.HoldDialogueId = "ending-dawn"; // S8: kept open for its screenshot
            end.Restart();
            yield return WaitScene("Ending");
            var ending = UnityEngine.Object.FindAnyObjectByType<EndingSequence>();
            check(ending != null, "ending scene plays");
            if (ending == null)
                yield break;
            ending.Speed = 6f; // smoke only
            int notifications = 0;
            bool denied = false, chair = false;
            string card = "", credits = "";
            var phases = new HashSet<EndingSequence.Phase>();
            var opening = EndingSequence.Phase.None;
            var shots = new HashSet<string>();
            float deadline = Time.realtimeSinceStartup + 60f;
            while (ActiveScene == "Ending" && ending != null && Time.realtimeSinceStartup < deadline)
            {
                phases.Add(ending.Current);
                foreach (EndingSequence.Phase p in ending.Visited) // a phase can be over before the first look (S8: scene fade-in)
                    phases.Add(p);
                if (opening == EndingSequence.Phase.None && ending.Visited.Count > 0)
                    opening = ending.Visited[0];
                notifications = Mathf.Max(notifications, ending.NotificationsShown);
                denied |= ending.AccessDeniedShown;
                chair |= ending.EmptyChairShown;
                if (ending.CardText.Trim().Length > card.Trim().Length)
                    card = ending.CardText;
                if (ending.CreditsText.Length > credits.Length)
                    credits = ending.CreditsText;
                if (ending.Current == EndingSequence.Phase.Dawn && !shots.Contains("d") &&
                    UnityEngine.Object.FindAnyObjectByType<DialogueRunner>() is DialogueRunner dawnRunner && dawnRunner.IsPlaying)
                {
                    shots.Add("d");
                    yield return Screenshot("ending_dawn");
                    PlaytestSmokeTest.HoldDialogueId = "epilogue-morning"; // the next one to keep open
                }
                if (ending.Current == EndingSequence.Phase.Notifications && notifications == 4 && !shots.Contains("n"))
                {
                    shots.Add("n");
                    yield return Screenshot("ending_notifications");
                }
                if (ending.Current == EndingSequence.Phase.Lobby && ending.AccessDeniedShown && !shots.Contains("l"))
                {
                    shots.Add("l");
                    new LookSmokeChecks(check, log).Place("ending", "Ending", skyline: true); // S8 item 12
                    yield return Screenshot("ending_lobby");
                }
                if (ending.Current == EndingSequence.Phase.WalkOut && !shots.Contains("w") && dialogues.Contains("ending-line"))
                {
                    shots.Add("w");
                    yield return PlaytestSmokeTest.ScreenshotFullLine("ending_walk");
                }
                if (ending.Current == EndingSequence.Phase.Card && card.Contains("Former") && !shots.Contains("c"))
                {
                    shots.Add("c");
                    yield return Screenshot("ending_card");
                }
                if (ending.Current == EndingSequence.Phase.Credits && !shots.Contains("r") && ending.CreditsText.Length > 0)
                {
                    shots.Add("r");
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield return Screenshot("ending_credits");
                }
                yield return null;
            }
            if (PlaytestSmokeTest.HoldDialogueId == "ending-dawn")
                PlaytestSmokeTest.HoldDialogueId = null;
            check(dialogues.Contains("ending-dawn") && opening == EndingSequence.Phase.Dawn,
                $"the ending opens on the 6:00 AM card (first phase {opening})");
            check(notifications == 4, $"four notifications stack up on a black screen, one at a time ({notifications})");
            check(phases.Contains(EndingSequence.Phase.Lobby) && dialogues.Contains("ending-lobby") && denied,
                "he goes to work anyway: the lobby card, the badge reader says ACCESS DENIED");
            check(phases.Contains(EndingSequence.Phase.WalkOut) && dialogues.Contains("ending-line"), "he walks back out and says his lines");
            check(SaveSystem.Data.NotesFoundCount == 9 && chair && dialogues.Contains("ending-4472"),
                $"every one of 4472's notes found ({SaveSystem.Data.NotesFoundCount}): the empty chair shows and `ending-4472` plays");
            check(card.Contains("Daniel Cho") && card.Contains("Former Employee 4471"), $"final card: '{card.Replace("\n", " / ")}'");
            check(credits.Contains("Miguel") && credits.Contains("Qizhang") && credits.Contains("Harrison") && credits.Contains("Santiago") &&
                  credits.Contains("Eclipse Temurin") && credits.Contains("1-Bit Pack") && credits.Contains("Sci-Fi Sounds") && credits.Contains("Ruskerdax") &&
                  credits.Contains("Ruhinre") && credits.Contains("Python Software Foundation") && credits.Contains("w64devkit"),
                "credits: team names and roles, Eclipse Temurin, CPython, w64devkit, sprites, sound effects and music");
            CheckCreditLines(credits);
            yield return Epilogue();
            yield return WaitScene(TitleScene);
            check(SaveSystem.Data.gameBeaten, "game-beaten flag saved");
        }

        /// <summary>
        /// S12 fix 8: Harrison's role is "// Story, design, programming and art direction" (the old Claude Code line is gone),
        /// and every other credit (team roles, bundled runtimes, assets and their licenses) is exactly as written. Final: with
        /// #166's lines (Santiago's final audio mix, RPG Audio, the code editor font, Cybershaman on the title too).
        /// The roll shows each role as "// role" in a colour tag, then the name.
        /// </summary>
        private void CheckCreditLines(string credits)
        {
            string plain = System.Text.RegularExpressions.Regex.Replace(credits, "<[^>]+>", "");
            (string role, string name)[] expected =
            {
                ("Story, design, programming and art direction", "Harrison"),
                ("Core contracts, player movement, dash, first weapon system", "Miguel"),
                ("Enemy wall pathing, per-level enemy mixes, breakable tank shield, Adam Smashed's charge combo", "Qizhang"),
                ("Level 1 and 2 music picks, playtest mode removal, final audio mix and credits", "Santiago"),
                ("Bundled Java runtime", "Eclipse Temurin 21 (Eclipse Adoptium, GPLv2 with Classpath Exception)"),
                ("Bundled Python", "CPython, Windows embeddable package (Python Software Foundation, PSF License)"),
                ("Bundled C++ compiler", "w64devkit by Christopher Wellons: GCC and GNU Binutils (GNU Project, GPLv3), Mingw-w64"),
                ("Sprites", "1-Bit Pack by Kenney (kenney.nl, CC0)"),
                ("Sound effects", "Impact, Interface, Sci-Fi Sounds and RPG Audio by Kenney (kenney.nl, CC0)"),
                ("Code editor font", "Liberation Sans (Google and Red Hat, SIL Open Font License 1.1)"),
                ("Title and Level 1 music", "Cybershaman by Ruskerdax (opengameart.org/content/cybershaman, CC0)"),
                ("Level 2 music", "Whispers in the Fog by Ruhinre (opengameart.org/content/whispers-in-the-fog, CC0)"),
                ("Thanks for playing", "Unprompted"),
            };
            var missing = new List<string>();
            foreach ((string role, string name) in expected)
                if (!plain.Contains($"// {role}\n{name}\n"))
                    missing.Add(role);
            check(missing.Count == 0, "credits: every role line and name exactly as written, Harrison's line above his name reads " +
                  $"\"// Story, design, programming and art direction\"{(missing.Count > 0 ? " (missing: " + string.Join("; ", missing) + ")" : "")}");
            check(!plain.Contains("Claude Code") && !plain.Contains("Built with"), "credits: no \"Built with Claude Code\" line");
        }

        /// <summary>After the credits: Employee 5119 at his old desk, daniel_cho/frog_game, its title screen and his note.</summary>
        private IEnumerator Epilogue()
        {
            yield return WaitScene("Epilogue", 30f);
            var epilogue = UnityEngine.Object.FindAnyObjectByType<EpilogueSequence>();
            check(epilogue != null, "the epilogue plays after the credits");
            if (epilogue == null)
                yield break;
            epilogue.Speed = 4f; // smoke only
            var phases = new HashSet<EpilogueSequence.Phase>();
            bool files = false;
            string title = "", note = "";
            float deadline = Time.realtimeSinceStartup + 40f;
            while (ActiveScene == "Epilogue" && epilogue != null && Time.realtimeSinceStartup < deadline)
            {
                phases.Add(epilogue.Current);
                files |= epilogue.FilesShown;
                if (epilogue.FrogTitleShown)
                    title = epilogue.FrogTitleText;
                if (epilogue.NoteText.Length > note.Length)
                    note = epilogue.NoteText;
                if (epilogue.Current == EpilogueSequence.Phase.Morning && !ShotTaken("m"))
                {
                    new LookSmokeChecks(check, log).Place("epilogue", "Epilogue"); // S8 item 12
                    yield return PlaytestSmokeTest.ScreenshotFullLine("epilogue_morning");
                    PlaytestSmokeTest.HoldDialogueId = null;
                }
                if (epilogue.Current == EpilogueSequence.Phase.Files && !ShotTaken("f"))
                    yield return Screenshot("epilogue_files");
                if (epilogue.Current == EpilogueSequence.Phase.FrogGame && note.Length > 0 && !ShotTaken("g"))
                    yield return Screenshot("epilogue_frog_game");
                yield return null;
            }
            PlaytestSmokeTest.HoldDialogueId = null;
            check(dialogues.Contains("epilogue-card") && dialogues.Contains("epilogue-morning"),
                "epilogue: some years later, ASSIST's good morning to Employee 5119");
            check(files && title.Contains("made for fun. just for fun.") && note.Contains("I'm 4471") && note.Contains("keep going."),
                $"epilogue: the untagged daniel_cho/frog_game, its title screen ('{title.Replace("\n", " / ")}') and his note");
            check(dialogues.Contains("epilogue-labels") && phases.Contains(EpilogueSequence.Phase.Hold),
                "epilogue: \"Is something wrong with the labels?\", hold on the frog's title screen, then the Title");
        }

        private readonly HashSet<string> epilogueShots = new HashSet<string>();

        private bool ShotTaken(string key) => !epilogueShots.Add(key);

        /// <summary>
        /// settings() on the Title and in the pause menu: master, music and sound-effects volume change, are saved, and
        /// reach the audio (the listener, and the AudioManager's music if one is playing). Puts the player's values back.
        /// </summary>
        private IEnumerator CheckSettingsPanel(SettingsPanel panel, bool shown, string where)
        {
            check(shown && panel != null && panel.HasAllControls, $"{where}: shown, with master, music and sound-effects sliders and fullscreen");
            if (panel == null)
                yield break;
            float master = GameSettings.MasterVolume, music = GameSettings.MusicVolume, sfx = GameSettings.SfxVolume;
            var audio = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            panel.SetMusicVolume(1f);
            float fullMusic = audio != null ? audio.CurrentMusicVolume : 0f;

            panel.SetMasterVolume(0.5f);
            panel.SetMusicVolume(0.25f);
            panel.SetSfxVolume(0.75f);
            yield return null;
            check(Mathf.Approximately(AudioListener.volume, 0.5f) && Mathf.Approximately(GameSettings.MasterVolume, 0.5f) &&
                  Mathf.Approximately(GameSettings.MusicVolume, 0.25f) && Mathf.Approximately(GameSettings.SfxVolume, 0.75f) &&
                  panel.MasterLabel.Contains("50%") && panel.MusicLabel.Contains("25%") && panel.SfxLabel.Contains("75%"),
                $"{where}: master, music and sound-effects volumes change and are saved ({panel.MasterLabel} {panel.MusicLabel} {panel.SfxLabel})");
            if (audio != null && fullMusic > 0f)
                check(Mathf.Approximately(audio.CurrentMusicVolume, fullMusic * 0.25f),
                    $"{where}: music volume reaches the music ({fullMusic:0.000} -> {audio.CurrentMusicVolume:0.000})");

            panel.SetMasterVolume(master);
            panel.SetMusicVolume(music);
            panel.SetSfxVolume(sfx);
            panel.Refresh();
        }

        /// <summary>Called on the full run's Level 1: the bought +10 max HP is applied.</summary>
        public void CheckPermanentUpgradeApplied()
        {
            var holder = PlayerLocator.Player != null ? PlayerLocator.Player.GetComponent<Game.Player.PlayerStatsHolder>() : null;
            float baseHp = holder != null ? holder.Stats.GetBase(StatType.MaxHealth) : 0f;
            float maxHp = holder != null ? holder.Stats.Get(StatType.MaxHealth) : 0f;
            check(holder != null && maxHp >= baseHp + 10f - 0.01f, $"permanent +10 max HP applied in the run ({baseHp} -> {maxHp})");
        }
    }
}
