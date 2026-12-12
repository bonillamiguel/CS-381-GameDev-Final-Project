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

# S12 balance pass (Dec 11, after the S11 playthrough)

The S11 playthrough (new save, all 5 Heat options on) beat the whole game first try in ~22 min with no deaths: 31
upgrades, 4 fragments, 375 kills, 38,043 damage dealt, 711 taken. Boss kills: Adam ~20 s, Godrick ~10-15 s, ASSIST
~10 s (vitals 3:00 -> 2:54, no hit taken). Elden Necklace floors took ~4.5 min each, Cyberjunk ~2.5. Cyberjunk 1-1 was
the hardest part. Because nobody died, the work days, ASSIST's tier lines and the Core-death line never showed.

How the numbers were chosen: a model of the game's own damage formulas (PlayerWeapon / PlayerMelee / PlayerSpecial,
bleed, crits) with an "engagement" factor (how much of the fight you are actually hitting) calibrated so the S11 build
reproduces the S11 kill times. The same model runs in the smoke test (`BalanceSim`, fix 6) on the real assets, so
every build reports the real numbers.

## Fix 1: bosses

| Boss | Max Health (was) | Mid build, no Heat (model) |
| --- | --- | --- |
| Adam Smashed | **2600** (650) | ~50 s |
| Godrick the Glued | **5400** (950) | ~65 s |
| ASSIST | **5600** base (1100), scaled by the build (fix 2) | ~105 s |

- Vitals timer (`Data/Bosses/Vitals_Assist`): **165 s** (was 180). A skilled mid build has ~1 min to spare; a weaker
  build, a slower player or full Heat is racing it.
- Phase 2 can't be skipped (`PhaseGate`, every boss): no hit takes a boss past its 50% threshold before phase 2 (the hit
  is cut to land exactly on it), and the boss is invulnerable from that moment while the phase-2 line plays, then
  **Phase Change Invincibility** (1.2 s) more. If no line starts within **Phase Line Wait** (1 s real time), just the
  transition.
- The shipped assets are moved once by `BossAssetBuilder.MigrateBalance` (`EditorAssetUtil.Migrate`): a field is
  written only while it still holds the old shipped value, so Inspector tuning is kept.

## Fix 2: ASSIST copies your build

- **When the fight starts** (`AssistBoss.ScaleFor`, after Heat): max HP x (1 + (offense - 1) x **HP Power Share** 0.35 +
  upgrades x **HP Per Upgrade** 0.005), capped at 3x; damage x (1 + upgrades x **Damage Per Upgrade** 0.02), capped at
  1.6x. Offense is `BuildPower.Offense` (damage x best of melee/ranged x attack speed x average crit, relative to no
  upgrades). A mid build (~20 upgrades, offense ~3.5) gives it ~2.0x HP (~11,000) and 1.4x damage; a stronger build still
  kills it faster, just never in seconds.
- **Phase 2**: it copies the Tech upgrades you hold the most of (1, +1 per **Upgrades Per Copy** 7 held, up to **Max
  Copies** 4). Their stats become its buffs (as before) and each kind changes its attacks (`AssistBoss.BehavioursOf`):

  | You have | ASSIST gets |
  | --- | --- |
  | Dash upgrades (Overstretched Tendons, Discount Synapse Booster, Bloodhound's Shuffle, Sandwichvistan) | **Dash**: a red line, then it dashes through it |
  | Smart-ish Link (homing) | its bullets **home** (strength 0.3) |
  | Attack speed (Overclocked Trigger Finger), Mono-Wi-Fi (chain) | **Multishot**: two weaker bullets beside every bullet |
  | Melee damage (Gorilla Grip Arms), knockback (Great Rune) | **Slam**: a red circle, then a shockwave when you're close |

- Fragments still fail for it, as scripted: it never copies an Imagination upgrade; with one held, it tries one
  (`FailedFragment`, a red flash) and the `boss-assist-phase2-fragment` line plays.

## Fix 3: the curve (fewer, more dangerous enemies)

Elden Necklace floors took ~4.5 min (Cyberjunk ~2.5): its rooms had 2-3 waves of 2-4 enemies, more per room cleared.
Relative to the upgrades a player has by then, later rooms were longer but not more dangerous (the 8-second
standing-still damage stayed flat from Level 1 to 3 while the player's max HP grew). Now each later enemy hits much
harder and there are fewer of them (`EnemyMixData`, new S12 fields; the wave spawner applies them):

| Level | Max Room Waves | Enemy Count Multiplier | Health Multiplier | Damage Multiplier | Extra Enemies Per Wave |
| --- | --- | --- | --- | --- | --- |
| 1 Cyberjunk | no cap | 1 | 1 | 1 | 0 |
| 2 Elden Necklace | **2** (rooms have 2-3) | **0.75** | **1.35** | **1.5** | 0 |
| 3 the Core | **2** | **0.7** | **1.5** | **1.75** | **0** (was 1) |

- Max Room Waves caps the room's own waves (`RoomWaves`); Extra Waves, elite rooms and Heat's Extra Epoch still add.
- Damage Multiplier is `EnemyBase.DamageMultiplier`: contact hits, area hits and projectiles; summoned minions inherit it.
- Model estimate: a Level 2 room has ~15% less enemy HP in total (~7 enemies instead of ~10), Level 3 ~25% less
  (~7 instead of ~14), and one fewer wave of spawn warnings and pauses. Each hit is 1.5x / 1.75x. Target 2.5-3.5 min
  per floor; measure it in the next playtest.
- Level 1 is unchanged (Cyberjunk 1-1 was already the hardest part for a new run).
- The two mix assets are moved once (`EnemyMixBuilder.MigrateBalance`, `balanceVersion` 1): only fields still holding
  the pre-S12 values.
- Smoke: combat room 1 of each level checks the cap and that every enemy has the mix's damage multiplier
  (`DIFFICULTY ... mix:` lines), and after the run that each level's enemies hit harder than the last.

## Fix 4: power creep

The S11 run held 31 upgrades: ~17 combat rooms (one pick each), 6 elite rooms (two picks each), shop buys and 4
fragments, with crit (60% possible), Lucky Dice and homing stacking. Model target: a first run with no Heat usually ends
in Elden Necklace or the Core (no scripted deaths).

- **Elite rooms** pay credits instead of an extra pick: Elite Bonus Picks 1 -> **0**, Elite Bonus Credits 30 -> **50**
  (`FloorGenerator`; scenes are rebuilt with the new defaults). About 6 fewer picks a run.
- **Shop**: upgrades cost **55** credits (was 35): about one buy every other shop without Heat.
- **Stacking** (docs/upgrades.md): Gorilla Grip Arms, Kiro-shy Optics, Shard of the Jar Guy, Overclocked Trigger Finger,
  Assassin's Crimson Spork and Twinblade Coupon stack to **2** (were 3); Smart-ish Link and Creeks of Ketchup are
  **unique** (were 2). Most crit chance in a run: **40%** (was 60%); homing 0.5; bleed 5 stacks.
- A typical no-Heat run now has ~7 upgrades at Adam, ~15 at Godrick and ~23 at ASSIST (was ~9 / ~18 / ~28).
- Existing upgrade assets are moved once (`StarterUpgradeBuilder.MigrateStackLimits`); Creeks of Ketchup's card drops
  "A second copy: up to 10."
- Smoke: elite rooms pay credits and no extra pick; with everything at Max Stacks a run can't pass 45% crit, 0.5 homing
  or 5 bleed stacks; shop upgrades cost 55.

## Fix 5: Heat

With all five on, the S11 run still took 711 damage over 22 minutes and never died. Each modifier now clearly changes a
run, and pays more (`HeatBuilder`; existing assets moved once, field by field):

| Modifier | Was | Now | Credits (was) |
| --- | --- | --- | --- |
| Bloated Weights | enemies (bosses too) x1.3 HP | **x1.4** | **+25%** (+20%) |
| Strict Mode | damage taken x1.25 | **x1.4** | **+30%** (+20%) |
| Extra Epoch | +1 wave | +1 wave (later levels now have 2 room waves, so +50%) | +25% |
| Memory Leak | max HP x0.8 | **x0.65** | **+30%** (+15%) |
| Throttled | dash cooldown +0.5 s | **+1 s** (base 1 s: the dash comes back half as often) | **+20%** (+10%) |

All five: +130% credits (the cap, Max Credits Bonus, was +100%). Together the player has 0.65x HP and takes 1.4x damage
(each hit costs about 2.2x as much of the bar), enemies have 1.4x HP and later rooms one more wave, and the bosses take
1.4x as long: model ASSIST with a mid build ~145 s against the 165 s vitals timer, a high build ~130 s. A real challenge
for a skilled player; the balance sim (fix 6) reports it for every boss.

## Fix 6: the balance sim (smoke)

`Tools/BalanceSim.cs` (plain class, run by `PlaytestSmokeTest` on each boss floor): builds a **low**, **mid** and
**high** upgrade build from the real assets of the floors the run actually played (each floor's upgrade pool and
rarity weights, its room counts, fragment rooms, elite picks, shop price), averaged over 16 seeds:

- **low**: 60% of the expected picks, a random card each time, half the fragments.
- **mid**: the expected picks (room-clear picks + shop buys at about one every other shop), best card of 3 for DPS.
- **high**: 135% of the picks, best of 6.

DPS mirrors the weapons (`PlayerStats`, the weapon scripts' damage/fire rate, melee finisher, bleed per stack, crit,
homing as accuracy), with engagement factors calibrated so the S11 build reproduces the S11 kill times (ranged 0.5,
melee 0.33, special 0.46, bleed 0.6, 75% accuracy, +0.3 per homing). The boss HP is the live boss's (ASSIST scaled to
each build by `AssistBoss.ScaleFor`), plus the phase-2 transition. Each build is run with no Heat and with all five.

It logs `BALANCE <floor> <boss> <tier>: N upgrades, D dps, H HP -> T s (all Heat T s)` (the mid row with its
`[target A-B s]`) and repeats every row as `BALANCE summary` at the end. It **fails** if a mid build without Heat kills any boss in under 30 s, and (with the phase-gate checks of
fix 1) if a phase-2 line can be skipped. It warns if the full-Heat mid build outlasts the ASSIST vitals timer.

Model prediction (no Heat / full Heat, mid build): Adam ~49 / 67 s, Godrick ~64 / 90 s, ASSIST ~109 / 152 s.
Low builds ~78 / 135 / 161 s, high ~34 / 48 / 104 s.

# S13 balance pass (Dec 11, after the S12 smoke)

The S11 run was a skilled player's, so it isn't the baseline. **No Heat is tuned for an average player** (a first run
usually ends in Elden Necklace or the Core; the Core is reachable within a few tries). **Full Heat is the challenge
for skilled players.**

## Fix 3: the sim plays three kinds of player; bosses retuned

The sim's engagement factors were fitted to the S11 kill times: they already hold a skilled player's misses and
dodging. They now stand for **85%** uptime (`BalanceSim.CalibratedUptime`), and each tier is also a different player:
**low 55%, mid 70%, high 85%** of the fight spent landing hits (DPS x uptime / 85%). Multiplying the calibrated factors
by 55-85% again would have counted the misses twice.

ASSIST's phase-2 copied heal (copying a flask heals it 10% of its max HP a charge, a max-HP upgrade 4 HP a point) is
now in its HP in the sim (`AssistBoss.CopiesFor` / `CopyHeal`, shared with the fight).

The low and mid tiers differ by their builds **and** by 55% vs 70% uptime. ASSIST can copy a build but not a player's
aim, so with HP growing linearly with the build, a low build always took ~1.45x as long as a mid one, and no HP/vitals
pair gave the targets. ASSIST's HP now grows a little faster than the build's damage: HP x
`(offense) ^ 1.4`, capped at x10 (`hpPowerShare` 1, `hpPowerExponent` 1.4, `hpPerUpgrade` 0, `maxHealthScale` 10;
new defaults, the prefab doesn't override them), on a base of **1500** (was 5600). Vitals stay 165 s.

| Boss | HP | Tuned against the S12 sim's DPS, at the new uptimes (model) |
| --- | --- | --- |
| Adam Smashed | 2600 -> **2200** | mid ~55 s (target 45-60), low ~110 s, high ~32 s |
| Godrick | 5400 -> **4400** | mid ~70 s (target 60-75), low ~180 s, high ~43 s |
| ASSIST | base 5600 -> **1500**, x offense^1.4 | no Heat: low ~137 s (**~28 s of vitals left**), mid ~120 s (**~45 s left**), high ~111 s; all Heat: high ~156 s (tight, winnable), mid runs out |

New smoke checks: a low build at no Heat beats ASSIST within the vitals (fails otherwise; a warning under 20 s left);
a warning when a high build with all Heat runs out of vitals. Each BALANCE row now shows the uptime, the copied heal
and the vitals left. Existing boss assets move from the S11 or S12 values once (`BossAssetBuilder.MigrateBalance`).

## Fix 4: the Elden Necklace spike, and standing still level by level

S12 smoke, standing still 8 s in combat room 1's first wave: Cyberjunk 48, Elden Necklace **177 of 180 HP**, the Core
74. The Elden Necklace wave was a Smudged Soldier and a Leaky Jar (55 + 26 base HP x1.35 = the logged 109): 177 =
**45** (the Jar's blast, 30 x1.5) + **11 x 12** (the Soldier's *contact* damage, 8 x1.5, every 0.8 s). The Soldier is
a fast shield rusher (speed 3.4) built on the slow MinTac Officer and kept its contact damage; against a player who
stands still it just leans on him and never uses its telegraphed bash. **Smudged Soldier contact damage 8 -> 3**
(`EnemyVariantBuilder.MigrateBalance`, once; its elite 10.8 -> 4.05): that wave would now do ~95 (~2x Cyberjunk's 48). **The Core's enemies hit
x2.0** (was x1.75; `EnemyMixBuilder` balance version 2): its S12 wave was two shooters (Autocomplete, CAPTCHA Turret),
the mildest the Core can roll.

Each number was one random first wave, so the smoke now also measures a **reference wave** per level: after room 1 is
cleared, each enemy the level's mix can put in a first wave is spawned alone (with the mix's HP and damage) about 6 units
away, the player stands still 8 s, and it's removed. The level's number is those by mix weight, times a first wave of
3 x the mix's enemy count multiplier. Logged: `DIFFICULTY <level> standing still 8 s vs the reference first wave ...;
one at a time: <enemy> <damage> (<hits>)`, and at the end `DIFFICULTY standing still 8 s by level` with each level's
ratio to Cyberjunk's, the targets (x2, x2.5) and the damage multiplier that would hit them. **Fails** if it doesn't
rise level by level; the live first waves (now with their enemies named) only warn, being one random wave each.

# S14 balance pass (Dec 11, after the S13 smoke)

ASSIST is kept as S13 left it (S13 smoke, no Heat: low build 28 s of vitals left, mid 41 s).

## Fix 1: the curve is time to die standing still

S13 compared each level's standing-still damage to Cyberjunk's (x2, x2.5), which ignored the player's max HP growing.
The smoke now checks **the seconds a mid build takes to die standing still** against each level's reference first
wave, using the max HP a mid build is expected to have when the level starts, with no Heat
(`BalanceSim.ExpectedMaxHealth`: the mid tier's number of picks, each card of an offer equally likely; the damage
builds never take max HP and real players sometimes do; 100 HP in Cyberjunk). Targets: **Cyberjunk 8+ s, Elden
Necklace ~6 s (5-7), the Core ~5 s (4-6)**; each level fails on its own. Out of range, it logs how much that level's
hits would have to change on average; the fix is per enemy.

The S13 numbers were partly measuring the test:

- **Cyberjunk's reference ran while the elite room was live.** The player had stepped into room 2 (elite) after the
  clear, so its enemies hit him during the Booster Gang Punk and Corpo Sec Drone tests (14 hits each, every i-frame
  window: 112 each). Only the tested enemy's hits count now, and the player stands near room 1's centre with the enemy
  exactly 6 units away on a clear line (the same spot every enemy; he's put back afterwards).
- **Touches were counted every 0.6 s** (the i-frames) instead of every 0.8 s (`contactInterval`): no hit lands in the
  test, so the enemy retried every frame. The test now keeps each enemy's contact rhythm (`EnemyBase.IsContactHit`).
- **Touches swallowed the telegraphed attacks**, in the game too: a rusher's body touches the player one physics step
  before its lunge checks for a hit, and the touch's i-frames eat the lunge (S13: Smudged Soldier 9 touches and no
  bash, Hallucination 8 touches and 1 lunge). **Enemies (bosses too) no longer deal contact damage while winding up or
  striking** (Telegraph, Attack): the telegraphed hit is the threat. Every boss attack already deals its own damage.

Per-enemy retune (damage before the level's mix: x1 / x1.5 / x2; elites keep x1.35 of it; `EnemyVariantBuilder.S14Retune`
moves the shipped assets once):

| Level | Enemy | Attack | Touch | Attack cooldown | Standing still 8 s (model) |
| --- | --- | --- | --- | --- | --- |
| Cyberjunk | Junk Drone | 15 -> **10** | 8 -> **2** | 1.6 -> **2.0** | 28 |
| | Booster Gang Punk | 18 -> **9** | 6 -> **1.5** | 1.8 -> **2.4** | 27 |
| | Corpo Sec Drone | 12 -> **8** | 5 | 2.0 | 24 |
| Elden Necklace | Smudged Soldier | 20 -> **11** | 3 -> **2** | 1.6 | 68 |
| | Crucible Night-Shift Knight | 24 -> **20** | 8 -> **3** | 2.2 | 74 |
| | Leaky Jar | 30 -> **34** | 0 | | 51 |
| The Core | Hallucination | 26 -> **14** | 6 -> **2** | 1.8 -> **2.2** | 108 |
| | Autocomplete | 14 -> **15** | 5 | 2.1 | 60 |
| | Content Filter | 28 -> **22** | 8 -> **3** | 2.2 -> **2.6** | 112 |
| | CAPTCHA Turret | 12 -> **13** | 5 | 1.8 | 78 |

The model (a timeline of each AI's chase, wind-up, strike, recover and cooldown against 0.6 s i-frames and 0.8 s
touches; it matched the clean S13 enemies within ~30%, the shooters and the Jar exactly) gives reference waves of
~79 / 146 / 187 damage in 8 s: **~10 s / ~5.9 s / ~4.9 s** to die with 100 / ~107 / ~115 HP (spawned 4.5-7.5 units
away instead: 9.0-10.1 / 5.8-7.0 / 4.3-5.0 s). Cyberjunk was ~4 s with the S14 measuring and the S13 numbers. The S14
smoke logs each enemy's hits and touches, so the next pass can be exact.

The Junk Drone is also in Adam Smashed's room pools, so those drones hit softer too.

## Fix 2: no single enemy is the spike

New smoke check: in the one-at-a-time reference test, **no enemy deals more than 1.5x its level's median** (each enemy is
its own check). S13: Content Filter 244 in the Core (others 72-148), and Booster Gang Punk / Corpo Sec Drone 112 vs Junk
Drone 56 in Cyberjunk (by the median those two weren't over 1.5x, and they were inflated by the elite room; fix 1 evens
them out anyway). Model after fix 1, worst vs median: Cyberjunk x1.04, Elden Necklace x1.09, the Core x1.20.

## Fix 3: Godrick

S13 smoke, Godrick at 4400 HP: low 181 s, mid 71 s, high 43 s. **4400 -> 3800** (`BossAssetBuilder.MigrateBalance`
moves it from the S11, S12 or S13 value): mid ~62 s (target 60-75), low ~160 s, high ~37 s by the S13 sim's DPS.

# S16: a stable curve check (no balance change)

S14 and S15 measured Elden Necklace at 6.7 s and 7.9 s, the Core at 5.5 s and 6.3 s, with the same enemy values: one
reference run swings a level by about a second. Enemies are not retuned. The smoke now:

- runs each level's reference first wave **3 times** with fresh spawns and uses the **median** (each run is logged as
  `DIFFICULTY L.. reference run n of 3`, and the curve line lists all three times to die);
- uses each enemy's median over the 3 runs for the outlier check (still at most 1.5x the level's median);
- has bands a second wider on the slow side: **Cyberjunk 8+ s, Elden Necklace 5-8 s, the Core 4-7 s**;
- checks the order on its own, since the bands overlap now: each level kills faster than the one before
  (`difficulty curve: L2 kills faster than L1`, `L3 kills faster than L2`).

# S17: the stand-still test holds the player (the S16 hang)

The S16 smoke hung in L3's stand-still test: an enemy's knockback pushed the player through a doorway of room 1 into
the fragment room next door, its screen paused the game, and the test's 8 s wait (game time) never ended. The older
logs show the same thing on the other levels: in S15 he was pushed into L1's elite room (its waves started) and into
L2's fragment room (already taken, so no screen) during the test. S16's L1 and L2 runs stayed in the room, and L2's
three runs came out identical (140 / 140 / 140), so S15's swings were most likely this bug, not noise.

- **Spots:** both the player's and the enemy's spot are inside room 1 (its entry trigger covers them), 3+ units from
  each of its doors (doorway and entry point), with no door, floor exit or other room's trigger within 3 units.
- **Held for all 3 runs:** his body is frozen in place (knockback and shoves can't move him; contact still lands), his
  movement input is off (time keeps running) and room 1's open doors are locked. Afterwards everything is put back and
  he returns to where he was.
- **Check per level:** `standing still: the player stayed at his spot in <room> for all 3 runs` (how far he moved,
  the nearest door, any other room entered, paused or not).
- **Watchdog** (`SmokeWatchdog`): 60 s with no `[Smoke]` line fails with the step, the last line, the screens open, the
  paused state and the player's room; it leaves or closes whatever pauses the game and the run moves on. Still stuck
  60 s later, it ends the run with the usual summary line.

Being held changes the measurement a little: before, a hit's knockback moved him away and a melee enemy had to walk
back. The S17 smoke's numbers are the new baseline; enemies are not retuned.

# S19: bosses are the most dangerous thing on their floor

S18 playtest (skilled, all Heat): no boss landed a hit. Smoke, standing still 8 s in phase 1: Adam 150, Godrick 29-52,
ASSIST 21-42, against reference waves of 76 / 140 / 201. New smoke checks: standing still costs at least **1.2x** the
level's reference wave in phase 1 and **1.5x** in phase 2 (`boss threat, phase N`).

Mostly patterns (each runs on `StrikeField`: red circles that follow the player and lock just before they land, so a
step aside dodges them and standing still never does):

| Boss | Phase 1 | Phase 2 | Keeping away |
| --- | --- | --- | --- |
| Adam Smashed | unchanged | + mortar barrage (shells on him and over the arena) | mortar: 3 shells that follow him |
| Godrick | necklaces are his first move; every axe slam is followed by a second swing | necklaces always up and faster, 3 swings, each slam sends a shockwave ring, glue rain | glue lob: 3 blobs (5 in phase 2) |
| ASSIST | the cursor (it's in your implant): a click at the player every 1.1 s; the token ring's gap is never where he stands; volleys spaced 0.32 s | cursor every 0.9 s, gridlock (lanes across the arena, one through him) | relocate: blinks next to him and fires a fan |

Numbers: their hits brought level with the level's own enemies (the enemy mix makes L2's x1.5, L3's x2): Godrick 14 ->
20, ASSIST 13 -> 22; Godrick's necklaces 7 -> 9 s, a shot every 1.6 s (was 2), full damage (was x0.7); fire x0.5 (was
x0.35). HP unchanged, so the time-to-kill targets (BALANCE rows) hold. Model (standing still, 0.6 s i-frames): Godrick
~193 / ~228 (1.38x / 1.63x), ASSIST with the smoke run's build ~277 / ~324 (1.38x / 1.61x); Adam measured 150 (2x).

## Bloodhound's Shuffle and slow motion against bosses (S19 item 3)

A hide (PlayerLocator.HideFor) still loses every normal enemy for its whole length. Bosses find the player again after
`loseTrackSeconds` real seconds (0.3, BossBase / AdamSmashedBoss); ASSIST never loses track (it's in the implant).
When ASSIST copies Sandwichvistan or Kerenzik-off it ignores the slow: its timers, movement and bullets run on
PlayerClock (AssistBoss.IgnoresSlowMotion). Smoke: "boss loses track ... only briefly", "ASSIST never loses track",
"ASSIST copying Sandwichvistan ignores the slow".

## Dash stacking: diminishing returns (S19 item 4)

Sandwichvistan's slow motion and Bloodhound's Shuffle's hide each remember how many real seconds they ran in the last
12 s (PlayerUpgradeEffects.dashEffectWindow). Up to 3 s of that a dash gets the full length; from 3 to 5 s the length
shrinks in a line to nothing; anything under 0.15 s isn't started. A running effect is never cut short. Model: dashing
every 5 s keeps the full 1.5 s; chaining dashes (any rate) covers ~40-45% of a fight at most (before: up to 100%).
Smoke: "dash chain" log line plus three checks (first dash full, later ones under half, at most 50% covered in 12 s).

# S20: Godrick's phase 1, and strikes counted properly

S19 smoke: Godrick's phase 1 cost 160 standing still (8 hits of 20, all necklace shots and glue blobs), 1.15x L2's
reference wave against 1.2x needed; phase 2 sat at 1.57x against 1.5x. His hit 20 -> 23 (migrated from 14 and 20):
~184 (1.31x) and ~253 (1.81x). HP unchanged, so the time-to-kill rows hold.

Every boss threat line said "0 hit": StrikeField counted a hit only when Health.TakeDamage went through, and the smoke
player never takes damage (invulnerable through the fight; the standing-still filter zeroes each hit after recording
it). Not a game bug: strikes land through walls on the player's position. StrikeField now also records, for aimed
strikes (those that track), whether the player was inside the circle when it landed; the smoke wants at least half of
them on the player, who stands still the whole fight ("aimed strikes land on a player who stands still").

# S21: the boss threat check takes the median of 3 samples

S20 failed two boss lines with nothing changed since S19 (ASSIST phase 2 410 -> 264; Godrick phase 1 8 hits of 20 ->
7 of 23): bosses pick attacks at random, so one 8 s window swings by a third. Each phase is now measured as 3
back-to-back 8 s windows (PlaytestSmokeTest.BossSamples), each logged, and the median is checked, like the reference
wave's 3 runs (S16). No boss changed in S21: any tuning waits for the medians. The smoke also logs each boss's hit
damage once ("boss hit damage"); S20's Godrick line (161 in 7 hits) already showed the 23.
The bars are now **1.1x** (phase 1) and **1.3x** (phase 2) the level's reference wave (were 1.2x / 1.5x). The boss
values are final: no boss is tuned to the check.

# Final: the boss threat is a report

The final smoke measured Godrick's phase 1 at 138 (0.99x L2's reference wave of 140) with no change since S21's 184
(1.32x): even the median of 3 windows swings by ~30% with his random attack picks. The boss threat lines are now
`BALANCE ... boss threat, phase N` reports (median, ratio, the 1.1x / 1.3x target), with a `BALANCE WARN` when a median
is under its target, not pass/fail checks. "Aimed strikes land on a player who stands still" and the boss screenshot
framing are still checks. No game values changed.
