# Devlog 2: Sprint 1, the M1 playtest build (2026-11-30)

**Author:** Harrison (hmin6). Written by Harrison with Claude Code.
**Milestone:** M1 Playtest

Covers everything merged after Devlog 1 up to the M1 playtest build freeze: Nov 24 to Nov 30.

## Done since last entry

By Nov 30 a full Level 1 run works from start to finish: title screen, Level 1 floor, combat rooms,
upgrade picks, the Adam Smashed boss, and a death or win screen. It's packed into a Windows build that
plays itself in a smoke test.

- **Project setup for everyone (#4, closed Nov 24).** We each cloned the repo and opened it in Unity
  6000.6.0f1. Harrison's sandbox scene is in main (with PR #70). Santiago's is in PR #69, which is
  still open.
- **Java runtime (#27, PR #68).** Temurin 21 is bundled in `StreamingAssets/jdk` for the coding part
  of the game, with README steps and the license.
- **Player (#5, #6; PRs #71, #72).** 8-direction movement, mouse aim, camera follow, and a dash with
  invincibility frames, charges and a cooldown.
- **Weapons (#7, #8; PRs #74, #76, #77).**
  - A data-driven weapon system: `WeaponData`, hold to fire, reload, and spread that blooms.
  - The **Debugger**: a 3-round burst, a 12-shot magazine, and pooled projectiles.
  - The **Mantis Butter Knives**: a 3-hit melee combo.
  - Weapon swap with 1 / 2 / Q.
  - Right-click specials: **Step Over**, a blink that damages enemies along its path, and **Pounce**,
    a leap that hits where you land.
- **Hit feedback (#9, PR #87).** Knockback, a damage flash, screen shake and hit-stop.
- **Enemies (#11-#14; PRs #78-#81).**
  - An enemy base with a state machine and red attack telegraphs.
  - **Arasucka Security** (ranged) and **Mild-strom Brawler** (rusher).
  - A wave spawner per room that raises `RoomCleared`.
- **Level 1 boss (#10, PR #86).** **Adam Smashed**: a shotgun, a charge and a turret, plus a radial
  burst in phase 2.
- **Rooms and floors (#15-#17; PRs #70, #82, #83).**
  - A room template format: doors lock when you walk in and open on `RoomCleared`.
  - A floor generator: a start room, 4-6 combat rooms and a boss room.
  - A Tools menu that builds the 8 Level 1 room prefabs, and the first playable scene.
- **Run and upgrades (#18, #19; PRs #84, #85).**
  - `RunManager`: starts a run, restarts on death, and wins after the Level 1 boss.
  - Upgrade logic: Tech and Imagination pools, rarity weights, 3-choice offers with a reroll, and the
    first 10 upgrades.
- **UI (#20-#23; PRs #88-#91).** All of it is styled like a code editor:
  - a HUD with HP, dash charges, ammo and the level;
  - the pick-1-of-3 upgrade screen with reroll;
  - the title and controls screens;
  - the death and win screens with run stats.
- **Placeholder audio and art (PRs #92, #93).**
  - Generated SFX and a music loop through one `AudioManager`.
  - A distinct coloured shape for every kind of thing on screen, until the real art (#3) arrives.
- **Playtest build (PR #94).**
  - **Tools > Playtest > Build Playable Scenes** generates every scene from the builders.
  - **Build Windows** and a command-line build produce the game.
  - A `-smoketest` mode plays a whole run by itself and reports PASS or FAIL for each step.
  - `docs/playtest-scene.md` explains all of it.
- **Build freeze (Nov 30).** After #94 merged, we made the M1 playtest build into `Builds/Windows/`
  (git-ignored) and froze it: no rebuilds over it while it's being tested. Later builds go to a
  different folder with `-buildOutput`.

## Problems and fixes

- **The Debugger fired single shots.** Its data asset still had `burstCount 1`. Instead of editing the
  `.asset` by hand, which `AGENTS.md` forbids, **Tools > Playtest > Create Weapon Assets** now writes
  the Debugger's numbers (PR #76).
- **The player's bullets were the same cyan as the player.** They're pale yellow now and drawn above
  everything else (PR #93).
- **The generated Level 1 scene had an empty floor.** Opening a new scene unloaded the floor data that
  was still in memory, so the scene saved `None` and the floor had 0 rooms. The smoke test caught it,
  and the builder now reloads the assets by path (PR #94).
- **PR wording closed issues that weren't finished.** PRs #92 and #94 contained "closes #24" and
  "closes #25", so GitHub closed both issues. We reopened them: only the placeholder audio (#24) and
  the build tooling (#25) are done. The real SFX and music, the lab-machine test and the feedback form
  are still to do.
- **Rebuilds are noisy in git.** Build Playable Scenes rewrites the scenes and prefabs with new internal
  IDs every time, even when nothing changed. `docs/playtest-scene.md` now says what to commit and what
  to discard after a rebuild.

## Who did what

**Harrison did the M1 work using Claude Code,** including issues that were first assigned to other
teammates:
- He picked the order, ran Claude Code and merged the PRs.
- His own issues: Java runtime setup (#27, PR #68), room templates (#15, PR #70), the floor generator
  (#16, PR #82), the Level 1 rooms (#17, PR #83), `RunManager` (#18, PR #84) and the upgrade logic
  (#19, PR #85).
- Issues first assigned to other teammates, all done by Harrison with Claude Code:

| Issue | Assigned to | PR |
| --- | --- | --- |
| #7 Weapon system: pooled projectiles, 3-round burst (on top of Miguel's #74) | Miguel | #76 |
| #8 Mantis Butter Knives, weapon swap, specials | Miguel | #77 |
| #9 Hit feedback | Miguel | #87 |
| #10 Level 1 boss: Adam Smashed | Miguel, Qizhang | #86 |
| #11 Enemy base | Qizhang | #78 |
| #12 Ranged enemy: Arasucka Security | Qizhang | #79 |
| #13 Rusher enemy: Mild-strom Brawler | Qizhang | #80 |
| #14 Wave spawner | Qizhang | #81 |
| #20 Upgrade screen | Santiago | #89 |
| #21 HUD | Santiago | #88 |
| #22 Title and controls screens | Santiago | #90 |
| #23 Death and win screens | Santiago | #91 |
| #24 Placeholder audio (issue reopened: real SFX and music still to do) | Santiago | #92 |
| #25 Playtest build tooling and smoke test (issue reopened: lab test and feedback form still to do) | Santiago | #94 |
| #3 Placeholder art (issue stays open for the real art) | Santiago | #93 |

**Miguel's own work:**
- Player movement (#5, PR #71), dash (#6, PR #72), and the weapon system with the first Debugger
  (#7, PR #74).
- These are his own branches, written with Claude Code. He merged #71, #72 and #74, and also merged
  Harrison's room templates PR (#70).

**Santiago:** his PRs #69 (sandbox scene) and #75 (art assets and visual direction, for #3) are still
open.

**Everyone:** project setup (#4).

## How we used coding agents

- **Claude Code wrote the M1 code.** Each PR follows `AGENTS.md`: Core contracts, `GameEvents`
  instead of direct references, tunables in data, and no hand-edited scenes or prefabs.
- **People chose the order, played the build and decided what to merge.**
- **Everything visual is built by Tools-menu builders.** An agent can't click around in Unity, so the
  scenes, prefabs and data are all generated by builders.
- **Unity stayed closed while the agent worked.** It ran in batchmode (`-batchmode -nographics`) for
  compiling, building and the smoke test, which made every PR checkable without a person pressing Play.

## In progress

- #24: real SFX and Level 1 music (Santiago).
- #25: testing the build on a lab machine, and a feedback form (Santiago).
- #26: Java runner prototype (Harrison).
- #3 and PR #75: art direction and the art assets (Santiago).

## Blockers / risks

- **Most PRs merged on the last day of the milestone (Nov 30),** so very little time was left for
  playtesting before the freeze.
- **The art is still placeholder shapes.** Real art (#3) has to land before the final build.

## Lessons learned

- **Review on GitHub, not only by playing.**
  - Harrison opened and merged most M1 PRs, with the issue owners requested as reviewers. No reviews
    were submitted on GitHub, so the history doesn't show who checked what.
  - **Action:** the issue owners will review their merged PRs after the fact and leave a review on
    each one:
    - Miguel: #76, #77, #86, #87;
    - Qizhang: #78, #79, #80, #81, #86;
    - Santiago: #88, #89, #90, #91, #92, #93, #94.

## Decisions made

- **Scenes, prefabs and data are generated by Tools-menu builders,** never edited by hand, so code
  review covers everything and an agent can rebuild the whole game in batchmode.
- **A smoke test in the build itself** (`-smoketest`) is our regression check for every PR.
- **The M1 playtest build is frozen** in `Builds/Windows/`. New work builds elsewhere with
  `-buildOutput`.
- **A win after the Level 1 boss is temporary.** Levels 2-3 come in M2.

## Play-test highlights

- No outside playtest yet. The M1 build is frozen and ready for the lab test (#25).
- The smoke test plays a full Level 1 run by itself in every build.
- `docs/feedback-log.md` is ready for the playtest notes.

## Next up

- **M2 Phase A (content):**
  - Levels 2 and 3 and switching between levels (#37, #38).
  - Enemy roles and level variants (#33, #34).
  - Godrick the Glued (#30), ASSIST (#31) and the vitals timer (#32).
  - Noonveil (#29) and the upgrade pool grown to 20-25 (#39).
- Finish #24, #25 and #26.

## Screenshot / GIF

- TODO: a screenshot of the Level 1 boss fight from the M1 build.
