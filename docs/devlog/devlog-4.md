# Devlog 4: the playtest, the rest of M2, and a release candidate (2026-12-08)

**Author:** Harrison (hmin6). Written by Harrison with Claude Code.
**Milestone:** M2 Final

Covers Dec 1 to Dec 8: the class playtest, everything M2 still needed after Phase A (Devlog 3), the Kenney art, and
the last batch of fixes before the final build.

## The playtest (Dec 1)

Testers played the playtest build: the title screen's `playtest()` option, a fresh save, Level 1 and its boss, then a
thanks card.

**Feedback:** one problem was reported. **Enemies sometimes got stuck on walls and pillars** instead of coming round
them. Nobody said the game was too hard or too easy. It's logged in [`docs/feedback-log.md`](../feedback-log.md) and
became #129.

**What we changed:**

- **Flow-field pathing (#129, PR #131).** Each room gets a walkable grid from its wall tilemap, with the same 2x2
  clearance the room validator uses, so enemies only take gaps the player fits through. Every 0.2 s a flow field toward
  the player's tile is updated. An enemy with a clear line to the player walks straight at them. Enemies push apart a
  little so groups don't block doorways, and one that makes no progress for 1 s is nudged sideways. Bosses keep their
  A* path. The smoke test spawns every enemy type out of sight in every room template and checks it reaches the player.
  Across all runs: 0 stuck fallbacks.
- Qizhang had already added A* wall avoidance and per-level enemy mixes on the day (PR #128). The flow field replaces the
  regular enemies' A* chase.
- **Playtest mode removed (#116, PR #130, Santiago).** The title button, its config and save slot, the Opening skip and
  the thanks card are gone. The `-unlockAll` launch flag stays as a demo / grading shortcut.

## Done since last entry

**M2: the game around the levels (PRs #109-#126)**

- **Opening and Hub (#46, #41).** Night at his desk, the Java editor on Three Sum, the next morning, ASSIST, then the
  Hub, his apartment. The desk starts a run; the terminal sells permanent upgrades for credits. The save is JSON with
  credits, permanent upgrades, unlocked levels and flags.
- **Java coding (#26, #44, #45).** A bundled JDK runs off the main thread with a timeout that kills the whole process
  tree. Problems and hidden tests live in data. The editor has run/submit and pauses the game.
- **Story and dialogue (#47, #48).** Every line is in `docs/story.md`, imported into data. There's a typewriter dialogue
  box, and ASSIST has level and boss intros.
- **Tutorial room (#50)**, **pause menu (#51)**, **victory and defeat screens with run stats (#52)**, **build screen
  (Tab, #108)**.
- **Door reward icons and a minimap (#43).** The minimap fades when something is behind it.
- **Fragment rooms and suspicion (#40, #36).** Pick 1 of 2 imagination upgrades, written as human lines instead of code.
  Each one raises suspicion. At higher tiers, elites appear and ASSIST gets extra attack patterns.
- **Level select (#42).** The desk offers every level you've unlocked; starting later gives free upgrade picks.
- **Ending (#49).** HR notifications pile up, he walks out under the data centers, a final card, then the credits.

**Art**

- **Kenney 1-Bit Pack for every placeholder (PR #127).** All world sprites come from one data asset
  (`Data/Art/ArtLibrary.asset`), tinted per place: neon Cyberjunk, mossy Elden Necklace, white and blue Core, brown Hub.
  The player is outlined neon green, and every telegraph uses the same red. Swapping in other art is a data change.
- Santiago's art-direction PR (#75) merged on Dec 2 with packs for the later art swap.

**This week's batch (a stack of PRs on top of #131)**

- **Builds no longer leave git diffs.** Build Playable Scenes compares each rebuilt scene with the file on disk, ignoring
  Unity's random object IDs, and keeps the old file if nothing else changed. The player build puts back the URP settings
  it rewrites. Before, every build showed tens of thousands of changed lines.
- **A flaky smoke check fixed.** The slow-motion fire-rate check compared two single real-time samples, and hit-stop
  once stretched one. It now uses the median of 3 bursts on the player's clock, plus a check that the clock itself runs
  at real-time speed in slow motion.
- **Difficulty review (#35).** The smoke test logs enemy HP per room and the damage a player standing still would take
  in each level. Rooms already get harder level by level, but the Level 2 and 3 bosses put about half of Adam
  Smashed's pressure on the player. Godrick and ASSIST now wait a little less between attacks (1.0 → 0.8 s and
  1.1 → 0.85 s). Level 1 is unchanged. Details: [`docs/difficulty.md`](../difficulty.md).
- **Bug bash (#54).** Smoke runs headless and windowed, all 32 screenshots checked, and a review of every pause and
  resume. Fixed: the title's confirm window let the menu show through, the empty fragment room showed "take one?", the
  dialogue box covered the minimap, and the ending's walk was hidden behind the dialogue box. Details:
  [`docs/bug-bash.md`](../bug-bash.md).
- **Sound (#24).** Kenney's Impact, Interface and Sci-Fi Sounds packs (CC0) replace most of the generated placeholders:
  shots, hits, deaths, upgrades, doors, UI clicks and dialogue. Level 1 plays *Cybershaman* and Level 2 *Whispers in
  the Fog* (both CC0). Volumes come from measuring each clip against the placeholder mix, not from listening, so
  they're in one data asset that's easy to adjust. Details: [`docs/audio.md`](../audio.md).
- **The Core has no music, on purpose.** ASSIST can't create, so its domain has no soundtrack: Level 3 plays only a
  low server hum. In the final fight a heartbeat plays while the vitals timer runs, speeding up from 60 to about
  140 bpm as it runs out: the only pulse in the room is his. Reasoning in [`docs/story.md`](../story.md).
- **README final pass** and **release candidate 1** (`Builds/Unprompted-RC1.zip`).

## In progress

- Merging the stack, then the final build, tag v1.0 and submission (#55).
- Devlog 5 (#60).

## Blockers / risks

- **Audio (#53).** Melee swing and dash are still generated placeholders (the packs have no whoosh), the title still
  uses the generated music loop, and the mix (including the new hum and heartbeat) hasn't been checked by ear yet. #53's in-game credits screen
  isn't done: credits are in the README and `docs/CREDITS.md`.
- **Builder defaults vs assets.** Some of #128's balance values (Adam Smashed 1300 HP, faster Junk Drone and exploders)
  only changed the builders, and builders don't overwrite existing assets, so they never shipped. **Reset Assets to
  Defaults** would apply them all at once. The team needs to decide (see `docs/difficulty.md`).

## Decisions made

- **Keep Level 1 as it is.** Playtesters had no difficulty complaints, and an experienced run clears Level 1 in about 2
  minutes. New players come first, so only the later bosses got harder.
- **Measure, then tune.** Difficulty changes come with numbers from the smoke test, not guesses.
- **No music in the Core.** Level 3 gets a hum and a heartbeat instead of a track, as part of the story.
- **Generated files must stay quiet.** A build that changes nothing must leave `git status` clean, or real changes get
  lost in the noise.

## Play-test highlights

- 2026-12-01, playtest build: "Enemies sometimes get stuck on walls and pillars" → #129, fixed by the flow field (PR #131).
  See [`docs/feedback-log.md`](../feedback-log.md).

## Next up

- Final build, v1.0 tag and submission (#55).
- Devlog 5 (#60).
- If time allows: swing and dash sounds, title music, a credits screen (#53).

## Screenshot / GIF

- Release candidate screenshots come from the smoke test's `-smokeshots` run (title, Hub, each level, each boss,
  ending).
