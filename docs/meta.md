# Meta progression: title, opening, Hub, saves (#46, #41)

Everything outside a run. Code: `Scripts/Meta`, `Scripts/Hub`, `Scripts/Story/OpeningSequence.cs`, `Scripts/Playtest`.
Lines: `docs/story.md` (see the top of that file for how it becomes `DialogueData` assets).

## Flow

```
Title --continue()--> Hub                (or Opening if it was never finished)
      --new_game()--> confirm (wipes the save) --> Opening --> Hub
      --playtest()--> (playtest save, wiped) --> Opening (skippable) --> Hub     PLAYTEST ONLY
Hub   --desk--> Level 1 --> Level 2 --> Level 3 --> win screen
             \-> death screen --return_to_hub()--> Hub (credits kept)
```

## Save (`SaveSystem`, `SaveData`)

- JSON at `Application.persistentDataPath/save.json` (Windows: `%USERPROFILE%\AppData\LocalLow\<company>\<product>\`).
  The playtest uses `playtest.json` in the same folder. With `-smoketest`, both live in a `smoketest` subfolder.
- Fields: `credits`, `upgradeLevels` (permanent upgrade id -> level), `highestUnlockedLevel`, `runCount`,
  `hubReturns`, flags `openingSeen`, `tutorialDone`, `firstHubReturnSeen`, `gameBeaten`, `firstPurchaseSeen`.
- Every change is written straight away (`SaveSystem.Save()`), so quitting never loses credits.

## Credits

- `CreditsAwarder` (one per level scene) pays `Credits Per Room Cleared` (10) on every `RoomCleared` and
  `Credits Per Boss` (50) on every `BossDefeated`, into the save immediately, so they are **kept on death**.
- `GameEvents.CreditsChanged(total, delta)` updates the HUD (`credits = N;`, top-right under the level) and the Hub.
- Tunables: `Data/Meta/Progression.asset`.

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
Walk with WASD (`HubWalker`); stand at the **desk** (starts a run) or the **terminal** (upgrade shop) and press **E**.
**Esc** opens the Hub's menu (`PauseMenu` without `build()` and `quit_to_hub()`): `resume()`, `controls()`,
`settings()`, `quit_to_title()`.
Coming back from a run, ASSIST says `hub-first-return` once per save, then rotates `hub-return-1..4`.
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

Then the "next morning" card, the tint lifts, `opening-morning`, the archive folder appears, `opening-archive`, the
Hub. Sets `openingSeen`.

## Level select (#42)

Beating a level's boss once (in any run) unlocks starting at the next level (`highestUnlockedLevel` in the save).
Once Level 2 is unlocked, the desk opens a level select (`level_1()`, `level_2()`, `level_3()`). A run that starts
later gets `Free Picks Per Skipped Level` (4, `Progression.asset`) upgrade picks per level skipped, one after another
on the normal upgrade screen as the level starts (`FreePicksGranter`). Level-select runs never show the tutorial.

## Ending (#49, `Scenes/Ending.unity`, `EndingSequence`)

After ASSIST dies, the victory screen's button is `continue()` (`RunStats.FinalBossDefeated`), which loads the
Ending: HR notifications (`ending-notifications`) pop up faster and faster until they fill the screen; he walks out
under a skyline of data centers and says `ending-line`; the final card (`ending-card`: "Daniel Cho", then "Former
Employee 4471"); the credits roll (`credits`: team names and roles, Eclipse Temurin); then the Title. Sets
`gameBeaten`. Esc skips to the Title.

## Debug menu (Editor only)

**Tools > Unprompted Debug**: Skip the Opening, Add 500 Credits, Unlock All Levels, Set Suspicion Tier (Play mode),
Jump to the Ending (Play mode). It works on the active save (the real one outside Play mode).

## Tutorial room (#50, `TutorialPrompts`)

The first room of the first run only: Level 1's start room, while the save's `tutorialDone` is false and the run
wasn't started from the level select. One prompt at a time (`tutorial-prompts` in docs/story.md), each gone once
done: move (WASD), shoot (`PlayerAttacked`), dash (`PlayerDashed`), special (right click), swap (`PlayerWeaponChanged`),
flask (E), build screen (Tab), pause (Esc). Doing the last one, or leaving the room, ends it and saves `tutorialDone`.

## Playtest mode (remove after the Dec 1 playtest)

Everything is in `Scripts/Playtest` (`PlaytestMode`, `PlaytestConfig`) and `Data/Meta/PlaytestConfig.asset`
(**Enabled** is the one toggle). `playtest()` switches to the playtest save (wiped each time; the real save file is
never opened for writing), plays the same flow as a new game with a `skip_opening()` button, and wins the run after
the Level 1 boss with the `playtest-thanks` card and the run's stats; its button goes back to the Hub. In the Hub the desk
only starts Level 1: once the playtest's boss is beaten, the level select shows `level_2()` and `level_3()` locked
("// full game only", `PlaytestConfig.Locked Level Note`) and won't start them. The playtest save is its own file, so
nothing it unlocks ever reaches the real save.

## Debug

- Smoke test (`-smoketest`): see `docs/playtest-scene.md`.
