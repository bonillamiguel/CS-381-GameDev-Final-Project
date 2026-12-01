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
