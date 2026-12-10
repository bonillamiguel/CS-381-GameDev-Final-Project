# Difficulty review (#35), December 8

## What we knew

- At the Dec 1 playtest, nobody reported the game being too hard or too easy. The only feedback was enemies getting stuck
  on walls (#129).
- An experienced run clears Level 1 in about 2 minutes and takes very little damage.
- Goal: each level is harder than the one before, **without making Level 1 harder for new players**. Changes must be
  small and in data.

## How we measured

The smoke test (`-smoketest`) makes the player invincible and kills enemies by script, so its own run time and damage
taken say nothing about difficulty. It now logs `DIFFICULTY` lines that put every level on the same terms:

- **Enemy HP per combat room**: the max HP of every enemy killed in the level's first combat room, all waves. This is the
  "time" side: at a given damage per second, clearing the room takes longer the more HP it has.
- **Pressure**: the player stands still for 8 s (no shooting, no dashing) and the smoke test adds up the damage they
  would take, counting the player's 0.6 s after-hit invincibility. It's measured twice per level: in the first wave of
  combat room 1 and in the boss's phase 1. This is the "damage taken" side. A real player dodges, so real damage is
  lower, but the levels can be compared.

Each run picks random room templates and spawns, so one run is one sample. The numbers below come from 3 headless runs.

## Results

Before the change (2 runs):

| | Level 1 | Level 2 | Level 3 |
| --- | --- | --- | --- |
| Combat room 1, enemy HP (all waves) | 110 / 200 | 406 / 532 | 610 / 1050 |
| Combat room 1, first wave, damage in 8 s | 120 / 90 | 76 / 79 | 98 / 60 |
| Boss phase 1, damage in 8 s | 80 / 114 (Adam + turrets) | 39 / 49 (Godrick) | 39 / 13 (ASSIST) |
| Boss HP | 650 | 950 | 1100 |

Reading:

- **Rooms already get harder.** Enemy HP per room grows about 2.5x from Level 1 to Level 2 and about 4x by Level 3. The
  mixes also add tanks, summoners and exploders sooner and give Level 3 one extra enemy per wave. The damage from a
  first wave stays about the same (60-126 in 8 s), so later rooms are harder because they last longer and hold more
  enemies at once, not because each hit hurts more. That fits the playtest (no complaints) and needs no change.
- **The bosses run the wrong way.** Godrick and ASSIST have more HP than Adam Smashed, but they put about half the
  pressure on the player (ASSIST as little as 13 damage in 8 s) because they wait longer between attack patterns. In
  phase 1 the Level 1 boss was the most dangerous boss in the game.

## Change

Only the pause between boss attack patterns (`EnemyData` → **Attack Cooldown**). The telegraphs, damage per hit, HP and
phase-2 speed-up stay the same, so each attack is as readable as before; they just come more often.

| Boss | Asset | Attack Cooldown |
| --- | --- | --- |
| Godrick the Glued (Level 2) | `Data/Enemies/Enemy_GodrickTheGlued.asset` | 1.0 → **0.8** |
| ASSIST (Level 3) | `Data/Enemies/Enemy_Assist.asset` | 1.1 → **0.85** |

The `BossAssetBuilder` defaults match, so **Reset Assets to Defaults** gives the same values.

After (1 run): Godrick 52, ASSIST 26 damage in 8 s standing still (up from 39-49 and 13-39). Level 1 and the combat
rooms are unchanged (95 and 92). The change is deliberately small: the later bosses still have 1.5-1.7x Adam's HP, so
their fights last longer, and the curve now rises through the levels instead of dropping after Level 1.

**Not changed:**

- Level 1: no Level 1 enemy, mix or boss value changed.
- Regular enemies in Levels 2 and 3: the room numbers already rise, and nobody asked for more.

## Decided: #128's stat changes stay out (builders match the shipped assets)

After the playtest, PR #128 changed these **builder defaults**. Builders only create missing assets, so the committed
assets kept their old values, and every build since has shipped those:

| Enemy | Field | #128's builder default (dropped) | Shipped asset = builder default now |
| --- | --- | --- | --- |
| Adam Smashed (Level 1 boss) | Max Health / Attack Cooldown | 1300 / 0.7 | **650 / 1.1** |
| Junk Drone (Level 1 melee) | Move Speed | 4.6 | **2.2** |
| Flatbread (Level 1 exploder) | Move Speed | 5.2 | **4.6** |
| Leaky Jar (Level 2 exploder) | Move Speed | 4.4 | **3.8** |
| Fork Bomb (Level 3 exploder) | Move Speed | 5.6 | **5** |

The code parts of #128 did ship: the enemy mixes, the tank shield that breaks, summoners alternating minions, and
Adam's 3-charge combo.

**Decision (Dec 8):** keep the shipped values. Level 1 isn't to get harder for new players, and nobody at the playtest
reported difficulty problems. The builder defaults (`BossAssetBuilder`, `EnemyAssetBuilder`, `EnemyVariantBuilder`)
were set back to the shipped values, so **Reset Assets to Defaults** no longer changes balance.

## Re-measuring

Build, run `Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log`, then look for the `DIFFICULTY` lines.
Run it 2-3 times, because rooms and spawns are random.

## Stretch #5: each area's own enemies

Each area now has its own roster (`docs/enemies.md`). To stay close to the numbers above, every new enemy takes the
numbers of the role it replaces, and the mixes keep the same weights per role:

- **Level 1**: the Booster Gang Punk and Corpo Sec Drone have the Brawler's and Arasucka's numbers. The summoner and
  exploders (from room 3) are replaced by up to 3 Pop-up Ads from room 2, which have less HP, so the late Level 1 rooms
  are, if anything, a little easier. Level 1 stays the gentlest.
- **Level 2**: the Smudged Soldier (55 HP, 20 damage) takes the rusher's and ranged enemy's weight; the Knight keeps
  130 HP and 24 damage but swings late instead of bashing; Leaky Jar unchanged; the Spirit Jellyfish has the Snail's
  numbers. Leaky Jars can now come from the first room (up to 2), in place of the archer.
- **Level 3**: Autocomplete (45 HP, 14 x2), Content Filter (150 HP, 28), Hallucination (60 HP, 26; 25% damage while
  faded) and the CAPTCHA Turret (70 HP, 12 x3) replace five enemies of about the same totals; +1 enemy per wave kept.

Not measured yet: run the smoke test 2-3 times and compare its `DIFFICULTY` lines with the tables above.
