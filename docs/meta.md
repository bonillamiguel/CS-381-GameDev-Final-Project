# Meta progression: title, opening, Hub, saves (#46, #41)

Everything outside a run. Code: `Scripts/Meta`, `Scripts/Hub`, `Scripts/Story/OpeningSequence.cs`.
Lines: `docs/story.md` (see the top of that file for how it becomes `DialogueData` assets).

## Flow

```
Title --continue()--> Hub                (or Opening if it was never finished)
      --new_game()--> confirm (wipes the save) --> Opening --> Hub
Hub   --desk--> Level 1 --> Level 2 --> Level 3 --> win screen
             \-> death screen --return_to_hub()--> Hub (credits kept)
```

## Save (`SaveSystem`, `SaveData`)

- JSON at `Application.persistentDataPath/save.json` (Windows: `%USERPROFILE%\AppData\LocalLow\<company>\<product>\`).
  With `-smoketest`, saves live in a `smoketest` subfolder.
- Fields: `credits`, `upgradeLevels` (permanent upgrade id -> level), `highestUnlockedLevel`, `runCount`,
  `hubReturns`, flags `openingSeen`, `tutorialDone`, `firstHubReturnSeen`, `gameBeaten`, `firstPurchaseSeen`,
  `notesFound` (Employee 4472's notes read so far, 0-based: level by level, floor by floor), `furthestLevel` (furthest
  level any run has reached), `bestiary` (archive.index entries unlocked), `solvedProblems` (LeetGrind problems solved
  at the Hub terminal; each paid its reward once).
- Every change is written straight away (`SaveSystem.Save()`), so quitting never loses credits.

## Credits

- `CreditsAwarder` (one per level scene) pays `Credits Per Room Cleared` (10) on every `RoomCleared` and
  `Credits Per Boss` (50) on every `BossDefeated`, into the save immediately, so they are **kept on death**.
- `GameEvents.CreditsChanged(total, delta)` updates the HUD (`credits = N;`, top-right under the level) and the Hub.
- Tunables: `Data/Meta/Progression.asset`.
- The Hub's LeetGrind workstation pays each problem's **Credits Reward** (15 to 40) the first time it is solved
  (docs/leetgrind.md).

## Permanent upgrades (Hub terminal)

`Data/Meta/Upgrades/Meta_*.asset` (`MetaUpgradeData`), listed in `Progression.asset`. 3 levels each; `Costs` has one
entry per level. The RunManager applies the owned levels as stat modifiers every time the player spawns.

| Asset | Shown as | Effect per level | Costs |
| --- | --- | --- | --- |
| Meta_MaxHealth | Ergonomic Chair, `maxHP += 10;` | +10 max HP | 40 / 80 / 160 |
| Meta_Damage | Mechanical Keyboard, `damage *= 1.05;` | +5% damage | 50 / 100 / 200 |
| Meta_DashCooldown | Standing Desk, `dash.cooldown -= 0.1;` | -0.1 s dash cooldown | 50 / 100 / 200 |
| Meta_Flask | Second Coffee Mug, `flask.charges += 1;` | +1 starting flask charge | 60 / 120 / 240 |
| Meta_Reroll | Rubber Duck, `run.rerolls += 1;` | +1 free reroll for the whole run (used after an offer's own reroll) | 40 / 80 / 160 |

## Hub (`Scenes/Hub.unity`)

His apartment, placeholder shapes: hazy brown-gray room, orange glow from the data centers through the window.
Walk with WASD (`HubWalker`); stand at the **desk**, the **terminal** (upgrade shop) or the **LeetGrind workstation**
(bottom left: coding problems for credits, `LeetGrindTerminalScreen`, docs/leetgrind.md) and press **E**.
The desk opens its menu (`DeskMenu`, paused): `start_run();` (Level 1, or the level select below) and `notes_4472/`
(`NotesScreen`: the notes of Employee 4472 found so far, picked from a list and shown on the right; shut until one is
found). Esc goes back from the notes, then closes the menu. Each floor of a run has one of 4472's notes in a random
combat room (`NoteSpawner`; on a boss floor, in the antechamber), read with E; finding all nine adds `ending-4472` to
the ending (docs/story.md).
**Esc** opens the Hub's menu (`PauseMenu` without `build()` and `quit_to_hub()`): `resume()`, `controls()`,
`settings()`, `quit_to_title()`.
Coming home, the Hub plays `hub-first-evening` once per save (save flag `firstEveningSeen`), and `hub-evening`
("Evening.") after every work day (`DayCycle.ArrivingFromWork`).
**Things in the apartment** (`ApartmentObject`, listed on the HubDirector, built by `MetaSceneBuilder.BuildApartment`):
the window, the old laptop and the empty fridge door are always there; the six-legged dragon drawing (after picking
Mom's Fridge Drawing in a run), the dice on the desk (after Grandpa's Lucky Dice) and the laptop opened again (after a
run first reaches Elden Necklace; it replaces the closed one) appear later. E on one plays his line once (save list
`apartmentSeen`); E uses the closest thing in range. **ASSIST at home** says one line an evening at most, each once
per save (`assistHomeSeen`): after a LeetGrind solve (`hub-assist-leetgrind`), or the evening the dragon drawing is up
(`hub-assist-dragon`).
Buying an upgrade plays his line for that upgrade (`shop-buy-<upgrade id>`, e.g. `shop-buy-meta-max-hp`); after the
very first purchase ever (save flag `firstPurchaseSeen`), ASSIST follows with `shop-first-purchase`.

## Opening (`Scenes/Opening.unity`, `OpeningSequence`)

Night tint -> `opening-intro` -> the Java editor opens on Three Sum -> one branch (dialogue only):

| Branch | When |
| --- | --- |
| `opening-passed` | a Submit is accepted (the editor closes itself after 2 s) |
| `opening-failed` | closed after at least one failed Submit, or the 3rd failed Submit (closes itself) |
| `opening-gave-up` | closed with no Submit |
| `opening-couldnt-run` | the JDK is missing, or a Run/Submit came back "could not run" |

Then `opening-mute` ("ASSIST, mute."), sets `openingSeen` and loads the Workplace.

## Day cycle (`DayCycle`, `Scenes/Workplace.unity`, `WorkplaceSequence`)

Every run is one night. New game: the Opening (night at home) -> the **first morning** at work (`work-first-morning`,
then Cyberjunk's title flickers onto his monitor, `work-first-archive`: he copies the archive to his implant; sets
`archiveFound`) -> the **first evening** at home (`hub-first-evening`) -> the Hub.

After every run (death, quit_to_hub(), or sleep() on the run-end screen) he sleeps and works the next day: the
`work-next-day` card, then one line from ASSIST, home with `hub-evening`, then the Hub. ASSIST's line comes from a tier
(`WorkplaceSequence.TierFor`, rotating with the save's `workDays`): **polite** (`work-polite-*`), **firm**
(`work-firm-*`, from run 4 or once a run reached Elden Necklace) and **threatening** (`work-threat-*`, from run 8 or
once a run reached the Core). The thresholds are on the WorkplaceSequence (`MetaSceneBuilder.WorkTiers`). Before it,
sometimes (`Detail Chance`) a small detail (`work-detail-*`; the dragon line only once a run reached Elden Necklace).
After a death in the Core (save flag `diedInCore`, set by the RunManager) ASSIST says `work-after-core-death` instead.
Once note 9 has been found, the next work day ends with `work-empty-chair` and the desk next to his stays empty after
(`emptyChairCardSeen`). A work day after the first can be skipped with Esc (still counts as a day).

continue() on the title picks up where the save left off (`DayCycle.ContinueScene`): the Opening, the first morning, or
the Hub. Saves from before the day cycle that already have runs count as having found the archive.

## Level select (#42)

Beating a level's boss once (in any run) unlocks starting at the next level (`highestUnlockedLevel` in the save).
Once Level 2 is unlocked, the desk opens a level select (`level_1()`, `level_2()`). The Core is never on it (script
v2: ASSIST forces him in after Godrick; `HubDirector.deskMaxLevel` = 2); `-unlockAll` still offers `level_3()`. Inside
the Core, quit_to_hub() shows "// logout disabled" and does nothing (`PauseMenu`). A run that starts
later gets `Free Picks Per Skipped Level` (4, `Progression.asset`) upgrade picks per level skipped, one after another
on the normal upgrade screen as the level starts (`FreePicksGranter`). Level-select runs never show the tutorial.

## Ending (#49, `Scenes/Ending.unity`, `EndingSequence`)

After ASSIST dies, the victory screen's button is `continue()` (`RunStats.FinalBossDefeated`), which loads the
Ending (script v2): the 6:00 AM card (`ending-dawn`); four notifications stack up one at a time on a black screen
(`ending-notifications`); the lobby card (`ending-lobby`), the badge reader beeps red (ACCESS DENIED) and through the
glass someone clears his desk into a box; with all nine of 4472's notes found, the empty chair two desks down and
`ending-4472`; he walks back out under the skyline (`ending-line`); the final card (`ending-card`); the credits
(`credits`); then the **Epilogue** (`Scenes/Epilogue.unity`, `EpilogueSequence`): some years later Employee 5119 at his
old desk (the dragon scratched into its corner), ASSIST's good morning, the untagged daniel_cho/frog_game, the frog
game's title screen and his note.txt, "Is something wrong with the labels?", hold, cut to black, the Title. Sets
`gameBeaten`. Esc skips ahead (ending â†’ epilogue â†’ Title). The lobby is built above the street in the Ending scene;
the camera moves between them.

## Debug menu (Editor only)

**Tools > Unprompted Debug**: Skip the Opening, Add 500 Credits, Unlock All Levels, Set Suspicion Tier (Play mode),
Jump to the Ending (Play mode). It works on the active save (the real one outside Play mode).

## Tutorial room (#50, `TutorialPrompts`)

The first room of the first run only: Level 1's start room, while the save's `tutorialDone` is false and the run
wasn't started from the level select. One prompt at a time (`tutorial-prompts` in docs/story.md), each gone once
done: move (WASD), shoot (`PlayerAttacked`), dash (`PlayerDashed`), special (right click), swap (`PlayerWeaponChanged`),
flask (E), build screen (Tab), pause (Esc). Doing the last one, or leaving the room, ends it and saves `tutorialDone`.

## Debug

- Smoke test (`-smoketest`): see `docs/playtest-scene.md`.

## archive.index, the bestiary (stretch #6)

`archive.index` lists every enemy (with the summoners' minions and Adam's turret), elite, boss and imagination fragment:
one `BestiaryEntryData` each (`Data/Meta/Bestiary/`, listed in `Data/Meta/Bestiary.asset`, made by `BestiaryBuilder`):
sprite and tint from the art library, name, area, and four lines of text from docs/story.md (`bestiary-<id>`):
**archived from** (the parody game), **inspired by** (the real game or thing, in words, never its name), **ASSIST's
note** and **his note**. Elites show their base enemy's first two lines and the shared `bestiary-elite` notes.
Fragments (script v2) are traces real people left in the archived games' files: **archived from** says what the trace
is, and **reminds him of** (shown as `reminds_him_of`) takes the place of "inspired by"; their area is "unindexed
files". Taking one in a run plays his line for it (`fragment-<id>`, `FragmentLines` in each level scene), and the
fragment card's line says what the trace is (`StarterUpgradeBuilder.FragmentTrace`).

- **Unlocking**: the `BestiaryTracker` in each level scene unlocks an entry the first time the run meets it, through
  GameEvents: an enemy, elite or boss when the player hits it, it hits the player or it dies; a fragment when it's taken.
  Saved straight away (`SaveData.bestiary`, entry ids). A new game starts empty.
- **Reading**: from the Hub desk's menu (`archive.index();`) and from the pause menu in the Hub and every level
  (`archive.index();`, after `settings();`). Tabs: enemies, elites, bosses, fragments. Locked entries show as
  `???  not archived yet` and can't be opened. Esc or back returns to the menu it came from (`BestiaryScreen`).

## Heat (stretch #9)

`heat.config();` on the Hub desk's menu lists the Heat modifiers (`Data/Meta/Heat.asset`, one `HeatModifierData`
each in `Data/Meta/Heat/`, made by `HeatBuilder`). Click a row to switch it on or off; it's saved straight away
(`SaveData.heat`, modifier ids) and applies to every run until switched off. Each one that's on adds its credits
bonus to everything the `CreditsAwarder` pays (rooms, elite bonus, bosses), capped at `Max Credits Bonus` (+130%, S12).
The desk's button shows how many are on and the total bonus.

| Modifier | Code line | Effect | Credits |
|---|---|---|---|
| Bloated Weights | `enemies.hp *= 1.4;` | enemies and bosses spawn with 40% more HP (`WaveSpawner`) | +25% |
| Strict Mode | `damage.taken *= 1.4;` | the player takes 40% more damage (`RunManager`, the player's damage filter) | +30% |
| Extra Epoch | `waves += 1;` | one more wave in every combat room (`WaveSpawner`) | +25% |
| Memory Leak | `maxHP *= 0.65;` | -35% max HP (`RunManager`, a stat modifier) | +30% |
| Throttled | `dash.cooldown += 1;` | +1 s dash cooldown (`RunManager`, a stat modifier) | +20% |

S12 (docs/difficulty.md, fix 5): retuned after the S11 playthrough barely noticed all five.


Tune them on the assets: `Credits Bonus`, `Effect`, `Value` (multipliers are `1 + Value`), and for player stats
`Stat` and `Modifier Type`. The builder only fills in new assets, so edits made in the Inspector stay.
