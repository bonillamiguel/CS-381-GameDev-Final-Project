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
| **Summoner** | `SummonerEnemy` | hangs back at `PreferredDistance`, spawns `Minions Per Summon` minions up to `Max Minions` alive; its minions die with it | red circles where the minions will appear, body pulses | minion prefab, per summon, max alive, summon distance |
| **Exploder** | `ExploderEnemy` | sprints at you; in `AttackRange` it stops and lights a fuse, then explodes (`AttackDamage` inside `Blast Radius`) and dies | red circle the size of the blast + the body flashes faster and faster | blast radius/knockback, explode when killed (off) |

The tank's shield uses `Health.IncomingDamageFilter` (a hook added to the shared `Health` for #33): a script on the
same object can change or block a hit before it lands. Hits with no direction (e.g. damage over time) are never
blocked.

## Level 1 (Cyberjunk 2177)

| Enemy | Role | Shape / colour |
| --- | --- | --- |
| Junk Drone | melee | purple square |
| Arasucka Security | ranged | orange triangle |
| Mild-strom Brawler | rusher | pink diamond |
| MinTac Officer | tank | steel-blue square with a pale shield bar |
| Netstroller | summoner | green circle; spawns **Pop-up Ads** (small yellow squares) |
| Flatbread | exploder | tan circle |

## Tuning

Numbers live in `EnemyAssetBuilder` (so they survive a re-run); for quick tests change the `EnemyData` asset or the
prefab, then copy the value into the builder.
