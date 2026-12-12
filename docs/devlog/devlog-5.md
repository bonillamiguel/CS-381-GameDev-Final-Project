# Devlog 5: the story rewrite, the look, the balance, and the final build (2026-12-12)

**Author:** Harrison (hmin6). Written by Harrison with Claude Code.
**Milestone:** M2 Final

Covers Dec 9 to Dec 12: the stretch goals, a rewrite of the story (script v2) and everything it changed, a look pass
on every scene, nine balance passes, Santiago's final audio, and the smoke test that checked all of it. Issue #60.

## The story rewrite (script v2)

After the stretch goals we reread every line in the game. Almost every line was a punchline, and Daniel explained the
point out loud instead of letting the player feel it. [`docs/script-v2.md`](../script-v2.md) rewrites it with voice
rules: Daniel is tired and mostly reacts, ASSIST sounds like a real product assistant (upbeat, eager, never joking on
purpose), and 4472 writes like texts to a coworker. One or two lines per beat; cards, file names and system notices
carry the rest.

- **A world (PR #154).** It's 2241. One company, Prompt, runs nearly everything through one AI, ASSIST, which lives in
  everyone's implant. Nobody makes anything on their own anymore: in Prompt's world, nothing happens *unprompted*.
  The player is **Daniel Cho, Employee 4471**, who tags old files in the Archive Division before they're purged.
- **Levels 1 and 2 (#157).** Fewer voices compete with Daniel. In Elden Necklace, **Melinda** offers to guide him and
  waits for an answer: the only voice in the game that asks permission, which makes her ASSIST's opposite.
- **Fragments are traces of real people (#158).** Each imagination fragment is something a person left in the game
  files (a kid's scanned drawing, a dice mod made for a grandpa, a developer's "3am. cold pizza. ship it." comment),
  and each reminds Daniel of something from his own life. That's his arc: curious, then remembering, then defiant.
- **The ending and the epilogue (#160).** He beats ASSIST and loses everything else: notifications at 6:00 AM, ACCESS
  DENIED at the lobby, his desk being cleared through the glass, the walk out under the data centers, then "Daniel
  Cho / Former Employee 4471" and the credits. After them, years later, **Employee 5119** at his old desk finds the
  one file nobody tagged: his college frog game, "made for fun. just for fun."
- **The Hub (#156)** got apartment objects, ASSIST at home, and lines when you buy upgrades.

## The day cycle and the forced Core

The game now runs on days: work by day, the archive by night (#155).

1. **Night (first time only):** the Three Sum opening at home.
2. **Morning at work (first time only):** he finds the archive and copies it.
3. **Evening:** the Hub. Every run is one night.
4. **After a death:** he sleeps, then a short scene at work the next day, then the Hub again. The work scenes get
   worse as you go: polite (runs 1-3), firm (runs 4-7 or after reaching Elden Necklace), threatening (runs 8+ or after
   reaching the Core).

**The Core is forced (#159).** You can't pick it at the desk: the level select stops at Level 2. Beating Godrick
doesn't end the night. The screen tears, the music cuts out, and ASSIST pulls him into the Core ("Looking was fine. I
let you look."). There's no quitting to the Hub from there. The `-unlockAll` flag still offers every level for
grading.

## The look passes

Each is data-driven (one data asset per level, floor or place, made once by a builder and tuned in the Inspector),
decoration only, and checked by the smoke test. Details in [`docs/art.md`](../art.md).

- **Lighting (#161).** Each level has its own mood: Cyberjunk neon night with strong bloom, Elden Necklace warm gold
  dusk, the Core cold and desaturated. The player and every telegraph stay unlit, so they're always the brightest
  things on screen.
- **Maps (#162).** Every room is dressed with props, decals and cover sprites, and every floor has a landmark room:
  the neon bar, the penthouse, the helipad, Godrick's courtyard, the Training Set's wall of title screens. No new
  colliders, and its own random seed, so gameplay is untouched.
- **Atmosphere (#163).** Cyberjunk rain, Elden embers and leaves, floating letters and ripples in the Data Lake,
  glitching sprites in the Training Set, and parallax backdrops (data-center skyline, golden tree, white void).
- **Game feel (#164).** Death bursts in the enemy's colour, hit sparks, muzzle flash, dash afterimages, scene fades,
  a camera that leads where you move, and a smoother screen shake that no longer touches gameplay randomness.
- **Story scenes and UI (#165).** Lights and motes for the opening, the office, the Hub, the lobby, the walk-out and
  the epilogue; dialogue box colours per speaker; a skyline with rain behind the title menu. The last fix before the
  release candidate was the Opening itself, which was still a flat placeholder: it's now his room at night (desk,
  monitor glow, window, bed).

## The balance passes

The S11 playthrough (new save, all five Heat modifiers on) beat the whole game first try in about 22 minutes without
dying. A series of passes followed (S12 to S21), each one measured by the smoke test before and after. Everything is in
[`docs/difficulty.md`](../difficulty.md).

- **A balance sim (S12).** The smoke test models three kinds of player (low, mid and high builds) on the real assets,
  calibrated against the S11 kill times, and reports each boss's time to kill and the vitals left against ASSIST.
- **Bosses (S12-S14).** Far more HP (Adam Smashed 650 → 2200, Godrick 950 → 3800), a phase 2 that can't be skipped,
  and ASSIST **copies your build**: its HP (base 1500) grows with your offense and its damage with your upgrade
  count, and in phase 2 it copies the Tech upgrades you hold most. The vitals timer is 165 s.
- **The difficulty curve (S12-S17).** Later levels get fewer, more dangerous enemies instead of more of the same.
  The curve check became "time to die standing still in the first wave", run three times per level with the median
  taken. No single enemy is the spike. Elite rooms pay credits instead of extra picks, and shop upgrades cost more.
- **Heat (S12).** The first version barely changed a run. Each modifier now clearly does (enemies x1.4 HP, x1.4
  damage taken, +1 wave, -35% max HP, +1 s dash cooldown), for +20-30% credits each, capped at +130%.
- **Bosses are the most dangerous thing on their floor (S19-S21).** The S18 playtest: no boss landed a hit. Each boss
  got new patterns built on red circles that follow the player and lock just before they land (Adam's mortar
  barrage, Godrick's second swing and shockwave rings, ASSIST's cursor clicks and gridlock lanes), and their hits now
  match their level's enemies. Dash upgrades got diminishing returns when chained, bosses lose track of a hidden
  player only briefly, and ASSIST never does (it's in your implant). The target: standing still costs at least 1.1x
  the level's reference wave in phase 1 and 1.3x in phase 2. S21 measured 2.15x / 2.38x for Adam Smashed, 1.32x /
  1.56x for Godrick and 1.40x / 1.80x for ASSIST.

## The smoke test

The smoke test plays the whole game alone, title to epilogue, about 15-20 minutes. At the S21 release candidate it
logged **1,241 passing checks, 0 failed, 0 errors** and took 72 screenshots. What it grew this week:

- **A watchdog** fails any step that goes 60 s without a log line, after the S16 run hung (an enemy's knockback pushed
  the standing-still player through a doorway into another room).
- **Medians instead of single samples** for anything random: the curve (3 runs per level) and the boss threat (3
  windows of 8 s per phase). Single samples swung by a third between identical builds. Even the boss median still
  swung by ~30% (Godrick's phase 1: 1.32x in S21, 0.99x in the final run, with no change to him), so the boss threat
  became a `BALANCE` report with a warning under the target instead of a pass/fail check. Whether the aimed strikes
  land and whether the boss screenshots are framed are still real checks.
- **Look checks** for lighting, dressing, atmosphere, feel and every story place, plus framed boss screenshots that
  keep both the boss and the player in view.
- **Aimed strikes.** Every boss line said "0 hit", because the test player never takes damage. Strikes now record
  whether the player was inside the circle when they landed, and at least half must be on a player who stands still.
- **Audio and credits.** Every sound in the bank, the title music, the melee swing, and the exact credit lines.

## Done since last entry

- **Stretch goals (PRs #142-#153), Dec 9.** Three floors per level with a boss floor; area storylines and players'
  messages in Elden Necklace; Employee 4472's nine notes, reread at the desk; ASSIST's escalating lines; each area's
  own enemies; `archive.index`, a bestiary; the LeetGrind workstation in the Hub; **Python** and **C++** in the code
  editor (bundled CPython and g++, same timeout and kill rules as Java); shop rooms, elite rooms and Heat; full
  gamepad support.
- **Final audio mix and credits (#53, PR #166, Santiago).** Melee swing (Kenney RPG Audio knife slices) and dash
  sounds replace the last generated placeholders, the title screen plays *Cybershaman*, hits and kills are rebalanced,
  and the credits list every sound and music source. Level music, the Core's hum and the final fight's heartbeat
  stay as they were.
- **Script v2 and its look and balance passes (PRs #154-#165)**, above. All merged into `main` on Dec 12 with merge
  commits, in order.
- **README** updated for the new story, the day cycle, Heat and the credits.

## What went wrong

- **The game was too easy, and we found out late.** Before S11 nobody had played start to finish with everything on.
  Balance then took a pass after every smoke run for the last two days.
- **Measuring the test instead of the game.** Several "balance problems" were the test: one sample of a random boss,
  an i-frame window eating a lunge, a player pushed out of the room, strikes counted only when damage went through.
  Each fix to the test came before any fix to the game.
- **Create-only builders.** Builders never overwrite an existing asset, so Inspector tuning is safe, but a changed
  default in code doesn't reach an asset that already exists. One-time migrations (a field moves only while it still
  holds the old shipped value) fixed that for numbers; a look change to an existing asset was reverted instead.
- **A merge conflict at the end.** #166 and the S8 stack both changed the sound bank builder, the title scene and the
  credits. We merged `main` into the last S8 branch, kept both sets of sound changes and both sides of the credits, and
  updated the smoke test's credit lines.

## In progress

- The final build and smoke run, then tag v1.0 and submit (#55).

## Blockers / risks

- None known. The release candidate (S21) passed the smoke test with 0 failed checks, 0 errors and no watchdog
  failures. The final build adds this README, this devlog, the credits and audio smoke checks, and the boss threat
  as a report. No game values changed.

## Decisions made

- **The Core is never a choice.** ASSIST forcing you in is the story, so the desk stops at Level 2.
- **The game values are final after S21.** The boss threat targets were set to what the bosses measure (1.1x /
  1.3x) rather than tuning the bosses again. After the final run, the boss threat is reported, not checked: a
  random attack mix can't be held to a fixed line.
- **Credits in the game are about the game.** The in-game roll credits what each person made; the README and the
  devlogs say how (including that Harrison's parts were written with Claude Code).

## Play-test highlights

- S11 playthrough (new save, all Heat): beat the game first try in ~22 min, no deaths → the S12-S14 balance passes.
- S18 playtest (skilled, all Heat): no boss landed a hit → the S19 boss patterns.

## Next up

- Final build, smoke, v1.0 tag and submission (#55).

## Screenshot / GIF

From the S21 smoke run's `-smokeshots` (images in [`images/devlog-5/`](images/devlog-5/)).

**The Opening:** his room at night, the code editor on the monitor.

![The Opening: Daniel's room at night](images/devlog-5/opening_room.png)

**A work scene after a death:** the Archive Division the next morning. ASSIST already knows.

![The office after a death](images/devlog-5/workday_work_day_2.png)

**Elden Necklace 2-3:** Godrick's courtyard, a landmark room.

![Godrick's courtyard](images/devlog-5/landmark_L2-3.png)

**The Core:** ASSIST's phase 2.

![ASSIST, phase 2](images/devlog-5/level3_boss_phase2.png)

**The ending:** the walk out under the data centers.

![The ending walk](images/devlog-5/ending_walk.png)
