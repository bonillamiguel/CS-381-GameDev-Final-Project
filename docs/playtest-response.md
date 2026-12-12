# Playtest response: what we heard, what we changed, and why

## Summary

- **Enemies got stuck on walls** (the class playtest). We rewrote how enemies find their way to you, so every enemy now
  walks around walls and pillars, and we test it in every room.
- **The game was far too easy, and got easier as it went.** Bosses now last much longer, the final boss copies your
  build, later levels have fewer but deadlier enemies, and upgrades stack less. The optional Heat modifiers became a
  real challenge for skilled players.
- **Bosses never landed a hit on a skilled player.** Each boss got new attacks that track you and lock in just before
  they land, so you have to keep moving. Bosses now hit as hard as their level's enemies
  and get more dangerous in phase 2, and their aimed attacks land on any player who stands still.
- **The story explained itself instead of letting you feel it.** We rewrote every line: Daniel says less, ASSIST is
  friendly and quietly menacing, and the final level became something ASSIST forces you into. There is a new ending
  and epilogue.
- **The game didn't look good.** Each level got its own lighting, decorated rooms with a landmark per floor, weather
  and particles, hit effects, and redesigned story scenes. The player and the red attack warnings stay the clearest
  things on screen.
- **A new player could miss the controls and the way into the game.** A one-time controls card now appears before the
  first fight, and a line in the apartment points to the desk where runs start.

## Sources

Unprompted got feedback from eight sources between Dec 1 and Dec 12. For each one below: what we saw, what we changed
(with the PR), and why. A table at the end lists the suggestions we chose not to act on. The numbers come from the smoke
test's measurements; the details of every balance pass are in [`difficulty.md`](difficulty.md).

| # | Source | Date | Who | Recorded in |
| --- | --- | --- | --- | --- |
| 1 | Class playtest | Dec 1 | Classmates, playtest build (fresh save, Level 1 and its boss) | [`feedback-log.md`](feedback-log.md), #129, [Devlog 4](devlog/devlog-4.md) |
| 2 | #128's balance changes | Dec 1 | Qizhang, from the same playtest | PR #128, [`difficulty.md`](difficulty.md) |
| 3 | S5 playtest | Dec 9 | Harrison, the stretch-goal build | [`stretch-progress.md`](stretch-progress.md) "S5 build, smoke and playtest" |
| 4 | Story review | Dec 9 | Harrison, rereading every line | [`script-v2.md`](script-v2.md) |
| 5 | Look review | Dec 9-10 | Harrison, reviewing screenshots of every scene, level and boss | [`stretch-progress.md`](stretch-progress.md) "Look pass 2" and "Look pass 3", [`art.md`](art.md) |
| 6 | S11 playthrough | Dec 10 | Harrison, new save, all five Heat modifiers | [`difficulty.md`](difficulty.md) "S12 balance pass" |
| 7 | S18 playtest | Dec 11 | Harrison, skilled run, all Heat | [`difficulty.md`](difficulty.md) "S19" |
| 8 | Instructions review | Dec 12 | Harrison, tracing a new save from the title to the first fight | PR #169, [`ui.md`](ui.md) "First-run help" |

## 1. Dec 1 class playtest: enemies stuck on walls

**What we saw.** The feedback log records one finding: enemies sometimes got stuck on walls and pillars instead of
coming round them. It was triaged under #28 into #129 (`playtest-feedback`, priority must). Nobody logged the game as too
hard or too easy.

**What we changed.**

- **Same day, PR #128 (Qizhang).** Every enemy's chase got A* wall avoidance on a half-tile grid of the room.
- **PR #131 (#129, Dec 8): flow-field pathing.** It replaces the regular enemies' A* chase; bosses keep A*:
  - Each room gets a walkable grid from its wall tilemap, with the same 2x2 clearance the room validator uses.
  - A flow field toward the player's tile is refreshed every 0.2 s for the active room.
  - An enemy with a clear line walks straight at the player.
  - Enemies push apart a little, and one that makes no progress for 1 s is nudged sideways.

**Why.**

- With the room validator's clearance, enemies only take gaps the player also fits through, so they never commit to a
  route they can't finish.
- One field per room serves every enemy in it, so it doesn't cost more per enemy.
- Separation stops groups from blocking doorways.

The smoke test spawns every enemy type out of sight in every room template of all three levels and checks that it
reaches the player. Across all runs it recorded 0 stuck fallbacks.

## 2. #128's balance changes: what we kept and what we left out

**What we saw.** PR #128's description cites the playtest for a balance pass:

- Adam Smashed, the Level 1 boss, was "too easy at the playtest": 650 → 1300 HP, attack cooldown 1.1 → 0.7 s.
- The Level 1 melee enemy got faster: Junk Drone speed 2.2 → 4.6.
- The exploders got faster: Flatbread 4.6 → 5.2, Leaky Jar 3.8 → 4.4, Fork Bomb 5 → 5.6.

These never shipped. The builders only create assets that don't exist yet, so the changes reached the builder defaults
but not the committed assets.

**What we changed.**

- **Kept** #128's code: per-level enemy mixes in data, a tank shield that breaks, summoners that alternate melee and
  ranged minions, minions that outlive their summoner, and Adam's 3-charge combo.
- **Left out** the stat changes. PR #141 (Dec 8) set the builder defaults back to the shipped values, so **Reset Assets
  to Defaults** can't change the balance without anyone noticing.

**Why.**

- Nobody logged a difficulty complaint.
- Our rule was not to make Level 1 harder for new players.
- We wanted measurements before tuning. The Dec 8 difficulty review (#35) measured the opposite problem: the *later*
  bosses put about half of Adam's pressure on the player. Only Godrick's and ASSIST's attack cooldowns changed
  (1.0 → 0.8 s and 1.1 → 0.85 s).

**Looking back.** The S11 playthrough (section 6) showed #128 was right about Adam: he died in about 20 seconds. S12
and S13 took him to 2200 HP, further than #128's 1300, with a balance model behind each number. Junk Drone and exploder
speeds are still the shipped values.

## 3. S5 playtest (Dec 9): the stretch-goal build

Harrison played the stretch-goal stack (PRs #142-#153) before it was merged. Six fixes:

| What we saw | What we changed | PR | Why |
| --- | --- | --- | --- |
| Once the shop screen closed, there was no way back to it in that room | E (gamepad Y) within 2.5 units of the kiosk reopens the shop with the same stock; the flask doesn't drink there | #151 (smoke on the gamepad: #152) | A purchase you put off shouldn't be gone for good |
| Leaving a fragment room without picking lost the offer | The room keeps its offer until one is taken; suspicion only rises on a pick | #143 | Walking out to think shouldn't count as a choice, or cost suspicion |
| Elden Necklace ground messages repeated within a run | A message never repeats in the same run | #144 | Repeated messages read as filler, not other players |
| Employee 4472's notes were easy to miss, and in Elden Necklace looked like ground messages | Vivid cyan, 1.35x size, a soft breathing glow; a different sprite and hue from the messages | #145 | The notes are the story's thread; nobody should pass one by |
| The code editor's tab close mark showed garbled characters | It's built from the character code; no other mis-encoded text in scripts, docs, data, scenes or prefabs | #150 | A visible encoding bug in the first thing the player sees |
| The CAPTCHA Turret's bestiary entry broke its own quoting | Single quotes inside; a smoke check covers every entry | #148 | A typo, and a check so it can't come back |

## 4. Story review (Dec 9): script v2

**What we saw.** After the stretch goals Harrison reread every line in the game:

- Almost every line was a punchline.
- Daniel said the theme out loud instead of letting the player feel it.
- ASSIST said "Employee 4471" so often it read as a tic, not a threat.
- Too many voices competed with Daniel.

**What we changed.** [`script-v2.md`](script-v2.md) rewrote the script with voice rules:

- Daniel is tired, speaks in short sentences, and mostly reacts.
- ASSIST sounds like a real, eager product assistant and never jokes on purpose.
- 4472 writes like texts to a coworker.
- Each beat gets one or two lines; cards, file names and system notices carry the rest.

The rewrite then went into the game, one PR per part:

| Part | PR |
| --- | --- |
| The world (2241, Prompt, ASSIST in every implant) and parody names | #154 |
| The day cycle: work by day, the archive by night, work scenes that escalate after each death | #155 |
| The Hub: apartment objects, ASSIST at home, purchase lines | #156 |
| Levels 1 and 2, and Melinda, the only voice that asks permission | #157 |
| Fragments as traces of real people, each reminding Daniel of his own life | #158 |
| The forced Core: the desk stops at Level 2 and ASSIST pulls him in after Godrick | #159 |
| The ending, the lobby, the epilogue and his college frog game | #160 |
| Story scenes and speaker colours | #165 |

**Why.** We wanted the player to work out the theme from the world and from what ASSIST *does*, said in the same
friendly tone, rather than be told it. Making the Core forced is the story: ASSIST decides, not you.

## 5. Look review (Dec 9-10): the game didn't look good

**What we saw.** Harrison reviewed screenshots of every scene, level and boss:

- The rooms were flat and empty: bare floors and walls with nothing in them.
- Much of the art still read as placeholder.
- Nothing was lit, so the three levels had no mood of their own.

**What we changed.** First one pass per area, one PR each:

| Area | What changed | PR |
| --- | --- | --- |
| Lighting and post-processing | Each level has its own mood: Cyberjunk is a neon night with strong bloom, Elden Necklace a warm gold dusk, the Core cold and desaturated. Rooms get accent lights. | #161 |
| Room sets and landmark rooms | Every room is dressed with props, decals and cover sprites. Every floor has a landmark room: the neon bar, the penthouse, the helipad, Godrick's courtyard, the Training Set's wall of title screens. | #162 |
| Atmosphere | Cyberjunk rain, Elden Necklace embers and leaves, floating words and ripples in the Data Lake, glitches in the Training Set, parallax backdrops. | #163 |
| Game feel | Death bursts in the enemy's colour, hit sparks, muzzle flash, dash afterimages, scene fades, a camera that leads where you move, smoother screen shake. | #164 |
| Story scenes and UI | Lights and floating motes in the office, the Hub, the lobby, the walk-out and the epilogue; dialogue colours per speaker; a skyline behind the title. | #165 |

Then two more passes after reviewing the new screenshots (both in #165):

- **Look pass 2.**
  - **Calm floors.** One plain tile in the floor's colour, about a third as bright as the walls, with a few sparse
    variants, so the floor no longer competes with what stands on it.
  - **Each level redrawn.** Elden Necklace: grass, ruins, camps, and the golden tree rebuilt as a silhouette. The
    Core: dark line art on off-white, with less bloom. Cyberjunk: puddles with neon reflections, signs and food stalls.
  - **One skyline** shared by the title, the Opening, the walk-out and the apartment window.
  - **The apartment:** plank floor, rug and warm lamps.
- **Look pass 3.**
  - **The golden tree** moved far back, behind a line of hills.
  - **Data Lake clutter cleared.** Whole words drift instead of single letters, soft rings replace dotted ripples, and
    the words stay outside the rooms, so at most a few float near the player.
  - **Props:** solid ones only along walls.
  - **Godrick's throne hall** faces the entrance.
  - **Characters** got a walk cycle, breathing, facing, shadows and a spawn-in.
  - **Bosses got presence:** Adam is bigger, with a glowing implant in phase 2; Godrick has a glued-on dragon head;
    ASSIST pulses and glitches as it loses HP.
  - **Rewards** pop in with coins, "+N" and sparkles, plus a chime.
- **The new Opening (Dec 11, #165).** The last flat placeholder became Daniel's room at night: a desk with the monitor's
  glow, a curtained window onto the skyline, lamps, a bookshelf, a bed, and a clock at 11:48.

**Why.** Every pass kept to the same readability rules:

- **The player, bullets and attack warnings are always the clearest things on screen.** The player and every telegraph
  are unlit, so lighting never dims them. Every telegraph is the same red. On the Core's pale floor, enemy bullets got a
  dark outline.
- **Decoration only.** No new colliders, and the decoration uses its own random seed, so gameplay and balance are
  untouched.
- **Redesign what looks bad** instead of making it smaller or fainter.
- **All of it is data** (one asset per level, floor or place), so it can be tuned in the Inspector without code.

## 6. S11 playthrough (Dec 10): too easy, and the curve ran backwards

**What we saw.** A new save with all five Heat modifiers on.

- The run beat the game on the first try in about 22 minutes, with no deaths.
- It finished with 31 upgrades and 4 fragments.
- Adam died in about 20 s, Godrick in 10-15 s, and ASSIST in about 10 s without landing a hit.
- Because nobody died, the work days, ASSIST's escalating lines and the Core-death line never played.
- **The curve ran backwards.** Cyberjunk 1-1 was the hardest part of the run. Elden Necklace floors took about 4.5
  minutes each against Cyberjunk's 2.5, longer but not more dangerous.

**What we changed** (S12, PR #165; every number is in [`difficulty.md`](difficulty.md)):

- **Bosses last.** Adam 2200 HP, Godrick 3800. A phase gate means no hit can skip phase 2 or its line.
- **ASSIST copies your build.** Its HP grows with your damage output (by the power 1.4) on a base of 1500, and its
  damage grows with your upgrade count. In phase 2 it copies the Tech upgrades you hold most, and each one changes its
  attacks.
- **Fewer, more dangerous enemies later.** Elden Necklace and the Core have at most 2 waves a room, fewer enemies, and
  hits x1.5 / x2.0.
- **Less power creep.** Elite rooms pay credits instead of an extra pick, shop upgrades cost 55, stacks are shorter
  (crit at most 40%).
- **Heat bites.** Every modifier changes a run noticeably and pays more (all five: +130% credits).
- **A balance model in the smoke test.** It plays low, mid and high builds against every boss on the real assets,
  calibrated to the S11 kill times.

**Why.** The S11 run was a skilled player's, so we didn't tune the base game to it. **No Heat is tuned for an average
player.** The target we tuned the balance model to is that a first run usually ends in Elden Necklace or the Core. That
is a design goal: no playtest after these changes measured it. **Full Heat is the challenge for skilled players.**

**Measuring the curve (S12-S17).** Each pass was measured by the smoke test before and after:

- **S13.** The Elden Necklace spike was one enemy: the Smudged Soldier leaned on a standing player for contact damage
  and never used its telegraphed bash (contact 8 → 3).
- **S14.** The curve check became "seconds for a mid build to die standing still in a reference first wave", with
  targets of 8+ / about 6 / about 5 s:
  - Enemies no longer deal contact damage while winding up or striking.
  - Ten first-wave enemies were retuned one by one.
  - No single enemy may deal more than 1.5x its level's median.
- **S16-S17.** The check takes the median of 3 runs. The player is held in place so knockback can't push him into the
  next room.

**Result (final smoke run).**

- Time to die standing still: Cyberjunk **10.3 s**, Elden Necklace **6.7 s**, the Core **5.6 s**. That rises level by
  level, all inside target, and the three runs per level agree.
- The balance model's mid-build boss kill times with no Heat: Adam **54 s**, Godrick **61 s**, ASSIST **124 s**,
  with 41 s left on the vitals timer.

## 7. S18 playtest (Dec 11): bosses never hit

**What we saw.**

- A skilled run with all Heat on: no boss landed a single hit.
- The smoke test agreed. Standing still for 8 s in phase 1 cost Adam 150 and Godrick 29-52, against reference waves of
  76 / 140 / 201. ASSIST cost 21-42. The bosses were the safest fights on their floors.

**What we changed** (S19-S21, PR #165; the final report, PR #168):

- **New boss patterns built on aimed strikes.** These are red circles that follow the player and lock just before they
  land, so stepping aside dodges them and standing still never does.
  - Adam: a mortar barrage.
  - Godrick: necklaces first, a second axe swing, shockwave rings and glue rain.
  - ASSIST: a cursor that clicks on you, a token ring whose gap is never where you stand, and gridlock lanes.
- **Boss hits match their level's enemies.** Godrick 14 → 23, ASSIST 13 → 22.
- **No hiding from bosses.**
  - Bosses lose a hidden player for only 0.3 s, and ASSIST never does (it's in your implant).
  - Chaining dash upgrades has diminishing returns, at most about 40% of a fight covered.
  - The vitals timer runs on real time, so slow motion doesn't stretch it.
- **Better measurements.**
  - Strikes are counted as on target by whether the player was inside the circle, not by damage. The smoke player is
    invincible, so every boss had logged "0 hit".
  - The threat is the median of 3 eight-second samples.

**Why.** We wanted the boss to be the most dangerous thing on its floor without becoming unfair. A tracked circle that
locks before it lands is readable, punishes standing still, and rewards moving.

**Result.** Standing still against each boss, as a multiple of its level's reference wave:

| Boss | Target | S21 | Final run |
| --- | --- | --- | --- |
| Adam Smashed | 1.1x / 1.3x | 2.15x / 2.38x | 1.70x / 1.91x |
| Godrick | 1.1x / 1.3x | 1.32x / 1.56x | 1.09x / 1.40x |
| ASSIST | 1.1x / 1.3x | 1.40x / 1.80x | 1.40x / 1.56x |

All but one aimed strike landed on the standing player (ASSIST's phase 2: 56 of 57). Godrick's phase 1 swings by about 30%
between runs with no change to him: 1.32x in S21, 0.99x in one final run, 1.09x in the last. So the boss threat is now
a `BALANCE` report with a warning under the target, not a pass/fail check.

## 8. Instructions review (Dec 12): could a new player learn the controls?

**What we saw.** Harrison traced a new save from the title screen to the first fight, listing every place the game
teaches its controls:

- **The tutorial could be skipped by accident.** The first room teaches the controls one prompt at a time, but the room
  never locks, and leaving it ends the tutorial for good. A new player could walk into the first fight having seen only
  "move", never dash, special, swap or the flask.
- **Nothing pointed to the desk.** In the apartment, the desk is where every run starts, but its prompt only appeared
  once you were standing next to it.

**What we changed (PR #169).**

- **A first-run controls card.** On the first run it opens in Level 1's first room, after the opening dialogue, and
  pauses the game. It lists move, aim, shoot, dash, special, swap, flask and pause, and says where the full list is.
  Any confirm or back key closes it (keyboard or gamepad). It shows once per save; the tutorial prompts still follow it.
- **A desk line in the apartment.** "// the archive is on your desk. [E] desk.open();" sits under the credits until the
  desk has been opened once, with `[Y]` on a gamepad.
- The pause menu already listed every control, for keyboard and gamepad, so it didn't change.

**Why.** A card can't be walked past, so nobody reaches a fight without the basics. Showing it once, with any key to
close it, costs returning players nothing. The prompts still teach by doing. The desk line answers the first question
a new player has in the apartment, then goes away for good. Both texts are in data, with gamepad versions.

## Suggestions we chose not to act on

| Suggestion | From | Why not |
| --- | --- | --- |
| Adam 1300 HP and a 0.7 s cooldown, faster Junk Drone and exploders | #128, Dec 1 | No logged difficulty complaint, and Level 1 shouldn't get harder for new players without measurements (Dec 8, PR #141). Adam did get tougher later, measured (section 2). |
| Make Level 1 harder after S11 | S11 | Cyberjunk 1-1 was already the hardest part of the run, and the problem was the later levels. Level 1's enemies stayed as they were; only its boss changed. |
| Tune the base game to the S11 run | S11 | It was a skilled player's run. No Heat is for an average player; full Heat is the skilled challenge (S13). |
| Retune enemies when S14 and S15 measured Elden Necklace 1.2 s apart | Smoke S14-S15 | Same values, different numbers: the test was noisy (one sample, the player pushed out of the room). We fixed the test (median of 3, player held in place) instead. |
| Retune Godrick when one final run measured his phase 1 at 0.99x | Final smoke | Boss values are final after S21. His median swings by ~30% between identical builds, so we report it rather than tune to one sample. |
| A small playable frog level in the epilogue | Story review | Out of time. The epilogue shows the frog game's title screen instead. |
| Rename "popup" in ids and file names to match "Pop-up Ad" | S4 review | Every name the player sees already says "Pop-up Ad". Renaming ids would break saved bestiary entries. |

## What we'd do differently

- **Play the whole game early, with everything on.** Before S11 nobody had played start to finish with all modifiers,
  so "too easy" arrived in the last three days instead of at the Dec 1 playtest.
- **Collect playtest feedback with a form.** We planned one (#25) but never made it, and only one Dec 1 finding was
  written down. A form would have caught more of what testers said.
- **Measure the test before the game.** Several "balance problems" turned out to be the smoke test (a single random
  sample, i-frames eating a lunge, a player pushed out of the room, strikes counted by damage). Each test fix came
  before any game change.
