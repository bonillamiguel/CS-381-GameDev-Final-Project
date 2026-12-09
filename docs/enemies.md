# Enemies

Scripts live in `Assets/_Project/Scripts/Enemies/` (namespace `Game.Enemies`). Every enemy is an `EnemyBase`
(state machine Idle → Chase → Telegraph → Attack → Recover) with its numbers in an `EnemyData` asset
(`Data/Enemies/`). Every attack is telegraphed in red before it lands. Prefabs are built by
**Tools > Playtest > Create Enemy Assets** (`EnemyAssetBuilder`) into `Prefabs/Enemies/`; the wave spawner picks
from the floor's **Enemy Pool**.

## Roles

| Role | Script | Behaviour | Telegraph | Tunables (besides EnemyData) |
| --- | --- | --- | --- | --- |
| Melee | `MeleeEnemy` | walks at you, slams around itself | red circle grows around it | slam knockback |
| Ranged | `RangedEnemy` | keeps `PreferredDistance`, strafes, shoots | aim line follows you, then locks | bullet speed, shots per attack, track fraction |
| Rusher | `RusherEnemy` | runs in, crouches, lunges | crouch + lunge path line | lunge distance/speed, hit radius |
| **Tank** | `TankEnemy` | slow; **shield in front** blocks 90% of damage and 80% of knockback from inside its `Shield Arc` (120°); turns toward you at `Turn Speed`, so get round it | shield-bash path bar | shield arc, front damage/knockback multiplier, turn speed, bash distance/speed/width |
| **Summoner** | `SummonerEnemy` | hangs back at `PreferredDistance`, spawns `Minions Per Summon` minions up to `Max Minions` alive; its minions keep fighting after it dies | red circles where the minions will appear, body pulses | minion prefab, per summon, max alive, summon distance |
| **Exploder** | `ExploderEnemy` | sprints at you; in `AttackRange` it stops and lights a fuse, then explodes (`AttackDamage` inside `Blast Radius`) and dies | red circle the size of the blast + the body flashes faster and faster | blast radius/knockback, explode when killed (off) |

**The tank's shield breaks, but not easily.** It has its own HP, `Shield Health Fraction` (6) × the tank's max HP,
so it scales with the level, elites and the enemy mix. Every front hit takes its full damage off the shield (the tank
itself still only takes 10%). Breaking it therefore costs far more than killing the tank from the side or back (MinTac
Officer: 540 shield HP vs 90 body HP; about 580 damage to kill it head-on vs 90 from behind), so getting round it stays
the best answer and breaking the shield is the slow fallback.

**Summoned minions outlive their summoner.** Killing the summoner doesn't remove its minions; they keep fighting
until the player kills them. The WaveSpawner counts every living enemy in the room before ending a wave, so the room
stays locked until the minions are dead too. Tick `Minions Die With Summoner` on a summoner to go back to the old
behaviour. The shield fades toward dark red as it wears down; at 0 it flashes and disappears, and from then on
the tank takes full damage from every side. `Shield Regen Time` (0 = never) brings it back after that many seconds;
`Shield Health Fraction` 0 makes it unbreakable again.

**Speeds** (player: 6): Junk Drone (melee) **2.2**; exploders Flatbread **4.6**, Leaky Jar **3.8**, Fork Bomb **5**.
#128 tried faster values (4.6, 5.2, 4.4, 5.6) only in the builders; the game kept these, and the builders now match
(see `docs/difficulty.md`).

The tank's shield uses `Health.IncomingDamageFilter` (a hook added to the shared `Health` for #33): a script on the
same object can change or block a hit before it lands. Hits with no direction (e.g. damage over time) are never
blocked.

**Walls**: area attacks (`EnemyBase.DamagePlayerInRadius`: melee slam, rusher lunge, tank bash, Godrick's slam and
sweep, Adam's charge) need a clear line from the attack's centre to the player (`LineOfSight`); explosions
(`ExploderEnemy`) still go through walls on purpose.

**Pathing: flow field (#129)**: while chasing, enemies walk along `EnemyBase.ChaseDirection`, which asks the scene's
`EnemyNavigator`:

- **Walkable grid per room**, built from the room's wall tilemap the first time the player enters it
  (`RoomFlowField`). A node is a free square of `Clearance Tiles` x `Clearance Tiles` (2 = the room validator's 2x2
  footprint), so enemies only route through gaps the player fits through.
- **Flow field toward the player's tile**, only for the active room (the last `RoomEntered`), recomputed every
  `Refresh Interval` (0.2 s) when the player changed tile: Dijkstra, 8 directions, diagonals only when both straight
  neighbours are free (no corner cutting). Each enemy walks to the neighbouring node with the lowest distance.
- **Line of sight**: with a clear `Linecast` to the player (plus two lines along the edges of its body, `Body Width
  Line Of Sight`) the enemy walks straight at the player instead.
- **Separation**: enemies whose bodies are closer than `Separation Gap` push apart a little (`Separation Strength`
  x move speed), so groups don't stack or plug a doorway.
- **Stuck fallback**: an enemy walking toward the player that moves less than `Stuck Distance` in `Stuck Time` (1 s) is
  nudged sideways (toward the side without a wall) for `Nudge Time`, then follows the field again (resampled at once).
  Every fallback is counted (`EnemyNavigator.StuckFallbacks`); the smoke test prints the total at the end.
- **Behaviours**: rushers still only lunge with line of sight; ranged enemies keep their preferred distance and strafe
  when they can see you, and follow the field when they can't (to get a shot); exploders, summoners, minions and elites
  use the same field. **Bosses are unchanged**: they keep the A* path below (`UsesFlowField` is false), as does any
  enemy outside the active room.

Tunables: `Data/Enemies/EnemyNavigation.asset` (`EnemyNavigationData`; Tools > Playtest > Create Enemy Navigation
Settings, also made by Build Playable Scenes, which puts an `EnemyNavigator` in each level scene). Debug: **Tools >
Enemies > Show Flow Field (Scene view)** (Editor only) draws the active field during Play: an arrow per node toward
where enemies walk, a circle on the player's node, small red squares where a 2x2 body can't stand. Turn on Gizmos in
the Scene view.

Smoke test (`PathingSmokeChecks`, every level): every room template (start, combat templates, fragment, boss room) is
placed far from the floor, the player stands where most of the room is behind walls or pillars, and every enemy type
of the level (enemy pool, the summoners' minions, the elite pool) is spawned out of sight. Each must reach the player
(in attack range with a line of sight; summoners: in range) within about 2.5x its path length at its speed.

**A\* fallback (bosses)**: every `Path Refresh Interval` (0.3 s) a boss checks whether a circle its size can slide
straight to the player (`EnemyPathfinder.PathClear`, a CircleCast against walls). If a wall, obstacle or closed door is
in the way, it finds a path around it with A* on a half-tile grid of its room (`EnemyPathfinder.FindPath`; the grid is
cached per room and enemy size for 1.5 s, so ASSIST's walls are picked up) and follows the waypoints. If there's no way
through it walks straight at the player. Turn all pathing off per prefab with **Avoid Walls**.

**Colour effects are per enemy**: shield flash (`TankEnemy`), hit flash (`DamageFlash`), fuse flash and phase tints
all set `SpriteRenderer.color` on that enemy's own renderers; nothing uses a shared material or static colour. Two
shields lighting up at once means both tanks were really hit (a wide swing, the Noonlight wave, or a Mono-Wi-Fi chain
hit that reaches the second tank's front).

## Level 1 (Cyberjunk 2177)

| Enemy | Role | Shape / colour |
| --- | --- | --- |
| Junk Drone | melee | purple square |
| Arasucka Security | ranged | orange triangle |
| Mild-strom Brawler | rusher | pink diamond |
| MinTac Officer | tank | steel-blue square with a pale shield bar |
| Netstroller | summoner | green circle; spawns **Pop-up Ads** (small yellow squares, melee) and **Pop-up Banners** (small yellow triangles, ranged), alternating |
| Flatbread | exploder | tan circle |

## Levels 2 and 3: Prefab Variants

**Tools > Playtest > Create Enemy Variants (Levels 2-3)** (`EnemyVariantBuilder`, also run by Build Playable Scenes).
Each Level 2/3 enemy is a **Prefab Variant** of the Cyberjunk enemy with the same role: same AI script and hierarchy;
the variant overrides its `EnemyData` (its own asset in `Data/Enemies/Level2|Level3/`, a copy of the base enemy's data
with the stat changes), the body colour and size, and a few AI numbers. Prefabs: `Prefabs/Enemies/Level2|Level3/`.

| Role | Level 1: Cyberjunk 2177 | Level 2: Elden Necklace | Level 3: the Core |
| --- | --- | --- | --- |
| Rusher | Mild-strom Brawler | **Rotten Stray** (brown-red; longer lunge) | **Autocomplete** (blue; short wind-up, fast lunge) |
| Ranged | Arasucka Security | **Lord-Sworn-At Archer** (ivory; fast arrows) | **Suggestion Bot** (magenta; 3-shot bursts) |
| Tank | MinTac Officer | **Crucible Night-Shift Knight** (bronze, gold shield) | **Firewall** (red-orange, dark red shield, 150° shield) |
| Summoner | Netstroller → Pop-up Ad + Pop-up Banner | **Spirit Mailer Snail** (lavender, very slow, 5 minions) → Spirit Letter + Spirit Postcard (arrows) | **Content Farm** (green, 3 per summon, 6 max) → Listicle + Clickbait |

Summoners alternate their minions: melee (`Minion Prefab`, small square), ranged (`Ranged Minion Prefab`, small
triangle that keeps its distance and shoots), melee, ... counted across summons. The ranged minions are a
`RangedEnemy` (`Enemy_PopupBanner`, 8 HP, 5 damage, range 8) and its Level 2-3 Prefab Variants. Build Playable Scenes
creates them and fills `Ranged Minion Prefab` on summoners that don't have one yet.
| Exploder | Flatbread | **Leaky Jar** (murky yellow-green; bigger blast, **also goes off when broken**, at half strength) | **Fork Bomb** (dark purple; fastest) |

Roughly: Level 2 enemies have ~1.3× the HP and ~1.25× the damage of Level 1, Level 3 ~1.6× and ~1.45×. The archer and
Suggestion Bot shoot their own bullet variants (`Projectile_Arrow`, `Projectile_Suggestion`).

The Level 1 enemy pool is the six Cyberjunk enemies (Junk Drone is the only plain melee enemy); the Level 2 and 3
pools are their five variants.

Changing a variant: edit its line in `EnemyVariantBuilder` (stat changes go in the `new[] { F(...) }` data list,
AI numbers after it) and run the menu item again. A change to the base prefab (e.g. a new component) reaches every
variant automatically.

## Tuning

Tune the `EnemyData` asset or the prefab directly: re-running the builders keeps existing assets as they are.
`EnemyAssetBuilder` / `EnemyVariantBuilder` hold the defaults (used for new assets and by Reset Assets to Defaults),
so copy a tuning there if it should survive a reset.

## Difficulty curve (#35)

Each level has an **enemy mix**, `Data/Enemies/Mix/EnemyMix_L1..L3.asset` (`EnemyMixData`), which the level's
`WaveSpawner` uses (its **Mix** field; Build Playable Scenes sets it). Tune a level by editing its mix in the Inspector:
no code changes, and re-running the builders keeps your values.

| Field | What it does |
| --- | --- |
| Entries → **Enemy** | An enemy from the floor's Enemy Pool (keep it in the pool, so its elite can still swap in) |
| Entries → **Weight** | How often it's picked compared to the others (3 vs 1.5 = twice as often; 0 = never) |
| Entries → **From Combat Room** | First combat room of the level where it can appear (1 = the first) |
| Entries → **Max Per Wave** | At most this many in one wave (0 = no limit). If every allowed enemy is at its limit, the limits are ignored |
| **Extra Waves** / **Extra Enemies Per Wave** | Added on top of the room's own wave numbers (`RoomWaves`, or the spawner's defaults) |
| **Health Multiplier** | Multiplies the max HP of every enemy the spawner places on the level (not bosses, not summoned minions) |

Default curve (`EnemyMixBuilder`, **Tools > Playtest > Create Enemy Mixes (Levels 1-3)**):

| Level | Room 1 | Later | Waves / stats |
| --- | --- | --- | --- |
| 1 Cyberjunk | melee, rusher, ranged (weight 3 each) | 1 tank from room 2 (1.5); 1 summoner (1) and up to 2 exploders (1.5) from room 3 | room numbers; HP ×1 |
| 2 Elden Necklace | rusher, ranged (3), up to 2 tanks (2) | 1 summoner (1.5) and up to 2 exploders (2) from room 2 | rooms have 2-3 waves; HP ×1 (variants already ~1.3×) |
| 3 Core | everything: rusher, ranged (3), up to 2 tanks (2), up to 2 summoners (1.5), up to 3 exploders (2.5) | — | +1 enemy per wave; HP ×1 (variants already ~1.6×) |

The Dec 8 review (smoke-test numbers per level, and why only the Level 2 and 3 bosses' Attack Cooldown changed) is in
[`docs/difficulty.md`](difficulty.md).

Without a mix (or with the spawner's Enemy Pool Override, for test scenes) every pool enemy is equally likely, as
before. The smoke test checks each level's mix: it's set, its enemies are in the pool, room 1 only gets room-1 enemies,
later rooms get all of them, and Max Per Wave holds.

## Suspicion and elites (#36)

Suspicion is per run (`RunStats.Suspicion`), raised by fragments, shown on the HUD under the credits. Tiers and their
effects come from `Data/Meta/Suspicion.asset` (`SuspicionData`):

| Tier | At suspicion | Effect |
| --- | --- | --- |
| 1 | 1 | ASSIST's warning line `suspicion-tier-1`; the ASSIST boss gets **Spiral** |
| 2 | 3 | `suspicion-tier-2`; elites from the 2nd combat room of a level (25% of spawns); ASSIST gets **Fan** |
| 3 | 5 | "Employee 4471, your behavior no longer matches your profile."; elites at 50%; ASSIST gets **Double Ring** |

Elites are data: `Prefabs/Enemies/Elite/Elite_*.prefab` (variants of each level's enemies, made by
`EliteVariantBuilder`) with their own `Data/Enemies/Elite/Elite_*.asset` (x1.6 HP, x1.35 contact and attack damage,
Elite Trait set) and a gold ring marker. They're in `FloorData.Elite Enemy Pool`, in the same order as the Enemy
Pool; the `WaveSpawner` swaps one in at the tier's chance. The ASSIST boss reads the tier from `SuspicionTracker`.
