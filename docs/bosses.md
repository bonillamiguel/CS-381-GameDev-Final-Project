# Bosses

Scripts live in `Assets/_Project/Scripts/Bosses/` (namespace `Game.Bosses`). Prefabs are built by
**Tools > Playtest > Create Boss Assets** (`BossAssetBuilder`) into `Prefabs/Enemies/`, data in `Data/Enemies/`.
The wave spawner spawns the floor's **Boss Prefab** in the middle of the boss room (after a red warning circle).

Every boss is an `EnemyBase`, so its telegraphs are the same red lines and circles as the enemies'. On death a boss
raises `GameEvents.BossDefeated` and `RoomCleared` for its room; the RunManager then loads the next level, or ends the
run on Level 3.

## BossBase

Godrick and ASSIST derive from `BossBase` (Adam Smashed predates it and has the same logic inline):

- Always busy: attacks whenever its cooldown is over; walks toward you but stops at `Keep Distance`.
- **Phase 2** at `Phase 2 Threshold` of max HP (50%): the current attack is interrupted, `Phase Change Invincibility`
  (1.2 s), red tint, screen shake, telegraphs × `Phase 2 Telegraph Multiplier` and cooldowns × `Phase 2 Cooldown
  Multiplier`, then the boss's own phase-2 changes.
- Never the same attack twice in a row.
- `IPhasedBoss` (`InPhase2`, `Phase2Threshold`) lets tools ask any boss about its phase (the smoke test uses it).

## Level 1: Adam Smashed (`AdamSmashedBoss`)

Shotgun fan, charge, turret summon; phase 2 adds a radial burst. Big gold square.

**650 HP**, **Attack Cooldown 1.1 s**. After the Dec 1 playtest, #128 tried 1300 HP and 0.7 s, but only in the builder;
the game kept 650 / 1.1, and the builder now matches it (see `docs/difficulty.md`). **Charge is a 3-charge combo** (`Charge Count`): after each charge it stops, re-aims at the
player behind a shorter red line (`Charge Retarget Telegraph`, 0.45 s, shortened in phase 2), and charges again; each
charge can hit once. During the **third** charge it also fires a bullet at the player every
`Final Charge Shot Interval` (0.12 s) (`Shoot During Final Charge`).

## Level 2: Godrick the Glued (`GodrickBoss`)

Big olive circle with mismatched limbs glued on. 950 HP.

| Attack | Telegraph | What happens |
| --- | --- | --- |
| **Delayed axe slam** | red circle follows you (60% of the telegraph), locks and fills, then **stays full for `Slam Delay` (0.4 s)** | the axe lands a beat later than it looks: 1.6× damage, big knockback, flash and shake. Dodge on the late beat. |
| **Circular sweep** | red circle grows around Godrick (only chosen when you're fairly close) | everything inside is hit and knocked outward |
| **Orbiting necklaces** | red circles where 4 necklaces appear | they orbit Godrick for 7 s and fire at you in turn; each shot has its own thin aim line (tracks, then locks, 0.5 s). They keep going while Godrick does other attacks; one set at a time. |
| **Fire breath** (phase 2 only, twice as likely) | red fan (3 lines) marks a 55° cone toward you, aim locks halfway | a stream of fire bullets fills the cone for 1.4 s |

Tuning: every number above is a serialized field on `GodrickBoss` (set in `BossAssetBuilder.BuildGodrick`, or on the
prefab for quick tests); HP, damage, speed and cooldown are in `Data/Enemies/Enemy_GodrickTheGlued`.

## Level 3: ASSIST (`AssistBoss`)

Big near-black diamond with a cyan eye, 1100 HP. Keeps its distance (6 units).

| Attack | Telegraph | What happens |
| --- | --- | --- |
| **Predictive shots** (twice as likely) | red aim line at **where you're going**: your position + your velocity × the bullet's flight time (`Lead Factor` 1). It follows you for 75% of the telegraph, then locks. | a 3-bullet volley along the line. Change direction after the lock and it misses. |
| **Partition walls** | red bars where the walls will go: a line across the arena with one 3.2-unit gap, never within 1.8 units of you or ASSIST | solid walls for 6 s (they fade out at the end) that close off part of the arena and block bullets both ways. If one appears on you anyway, you're pushed out to the nearer side. **Phase 2: two lines at once** (one each way). One set at a time. |
| **Token ring** | red circle grows around it | a ring of 22 bullets with a 40° gap aimed at you: the gap is the safe spot |

**Phase 2** (50% HP): ASSIST **copies up to 3 of your upgrades** (picked at random from `RunStats.Current.Upgrades`) and
turns their stat changes into its own: damage bonuses → more bullet damage, crit chance → its bullets can crit (×2),
speed/dash → faster movement, fire rate/reload/dash cooldown → shorter cooldowns, max HP → it heals 4 HP per point.
Its bullets switch to the player's pale-yellow look, and it raises **`GameEvents.BossCopiedUpgrades`**: the HUD shows
`// ASSIST.copy("Ruin Arc", "Hot-Swap Holster");` for 4 s (or "Nothing here worth copying." with no upgrades).
A killing blow never starts phase 2 (so the copied HP can't save it).

Defeating ASSIST raises `BossDefeated`; Level 3 is the last floor, so the run ends as a win.

## Vitals timer (final fight)

While you're in the archive, your body is still in the chair. During the ASSIST fight a **vitals timer** counts down
at the top of the screen: `vitals = 2:59;`. It turns red and blinks under 30 s (`Vitals Warning Seconds` on the HUD).

- `VitalsTimer` is on the ASSIST prefab: it **starts when ASSIST spawns** and **stops when ASSIST dies** (or you die).
  It counts game time, so it stops while the game is paused (upgrade screen, hit-stop).
- **Data**: `Data/Bosses/Vitals_Assist.asset` (`VitalsTimerData`, Create > Unprompted > Vitals Timer):
  `Duration Seconds` (180), `On Expiry` (**Kill Player**, or **Damage Over Time** at `Damage Per Second`).
  Tune it on the asset: re-running the builders keeps it. `BossAssetBuilder.BuildVitalsData` holds the defaults
  (used for a new asset and by Reset Assets to Defaults).
- **Events**: `GameEvents.VitalsTimerChanged(secondsLeft, totalSeconds, running)` ~10 times a second (the HUD listens),
  and `GameEvents.VitalsExpired` once at zero. The death screen then says `Unhandled exception: VitalsExpired`.
- Editor only: **F11** during the fight sets the timer to 10 s, to test the ending.
