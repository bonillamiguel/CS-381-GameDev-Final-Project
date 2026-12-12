# Playtest response: what we heard, what we changed, and why

Unprompted got feedback from six sources between Dec 1 and Dec 12. For each one below: what we saw, what we changed
(with the PR), and why. A table at the end lists the suggestions we chose not to act on. The numbers come from the smoke
test's measurements; the details of every balance pass are in [`difficulty.md`](difficulty.md).

| # | Source | Date | Who played | Recorded in |
| --- | --- | --- | --- | --- |
| 1 | Class playtest | Dec 1 | Classmates, playtest build (fresh save, Level 1 and its boss) | [`feedback-log.md`](feedback-log.md), #129, [Devlog 4](devlog/devlog-4.md) |
| 2 | #128's balance changes | Dec 1 | Qizhang, from the same playtest | PR #128, [`difficulty.md`](difficulty.md) |
| 3 | S5 playtest | Dec 9 | Harrison, the stretch-goal build | [`stretch-progress.md`](stretch-progress.md) "S5 build, smoke and playtest" |
| 4 | Story review | Dec 9 | The team, rereading every line | [`script-v2.md`](script-v2.md) |
| 5 | S11 playthrough | Dec 10 | Harrison, new save, all five Heat modifiers | [`difficulty.md`](difficulty.md) "S12 balance pass" |
| 6 | S18 playtest | Dec 11 | Harrison, skilled run, all Heat | [`difficulty.md`](difficulty.md) "S19" |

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

**Looking back.** The S11 playthrough (section 5) showed #128 was right about Adam: he died in about 20 seconds. S12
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

**What we saw.** After the stretch goals we reread every line in the game:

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

## 5. S11 playthrough (Dec 10): too easy, and the curve ran backwards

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
player**: a first run usually ends in Elden Necklace or the Core. **Full Heat is the challenge for skilled players.**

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

## 6. S18 playtest (Dec 11): bosses never hit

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
