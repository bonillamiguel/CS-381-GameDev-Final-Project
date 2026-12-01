# Weapons

Weapon numbers live in `WeaponData` assets (`Data/Weapon_*.asset`), built by **Tools > Playtest > Create Weapon Assets**
(`WeaponAssetBuilder` creates them if missing; re-running keeps tuned assets, and Reset Assets to Defaults writes the
builder's values back). Scripts: `Scripts/Player/`.
The player swaps with **1 / 2 / Q** (`PlayerLoadout`); left click attacks (`PlayerWeapon` for ranged, `PlayerMelee` for
melee), right click is the weapon's special (`PlayerSpecial`, shared cooldown).

**Special cooldowns** (`WeaponData` > **Special Cooldown**, seconds): Debugger **3**, Mantis Butter Knives **3.5**,
Noonveil **4.5**. Tune them on the `WeaponData` assets: Build Playable Scenes keeps them. Change `specialCooldown`
in `WeaponAssetBuilder` (`BuildDebugger`, `BuildKnives`, `BuildNoonveil`) too if the new value should also be the default
after a Reset Assets to Defaults. The HUD shows the
cooldown next to the weapon name (`special = 2.4s`).

**Walls**: melee swings, the Pounce landing and the Step Over path don't hit enemies behind a wall (`LineOfSight`,
a `Physics2D.Linecast` from the player to each target).

**Slow motion** (Sandwichvistan): the player's movement, dash, fire rate, bursts, swings, reload, special cooldowns
and bullets run on `PlayerClock`, so they keep full speed while the rest of the game is slowed.

| Weapon | Kind | Primary | Special (right click) | How you get it |
| --- | --- | --- | --- | --- |
| Debugger | ranged | 3-round burst, 12-shot magazine | **Step Over** (`Blink`): teleport toward the cursor, hurting enemies on the path | start |
| Mantis Butter Knives | melee | 3-hit combo, the 3rd knocks back | **Pounce** (`Leap`): jump to the cursor, damage where you land | start |
| **Noonveil** | melee | **wide katana slash**: 210° arc, 2.6 range, 20 damage, slow (2.2/s), single hit | **Transient Noonlight** (`Wave`): a glowing crescent flies toward the cursor (15 u/s, 12 units), **passing through every enemy** (32 damage each, can crit) and stopping at walls. 4.5 s cooldown. | **pickup** in the Level 2 start room |

## Noonveil (#29)

- `WeaponData.SpecialType = Wave` (new). For a Wave special the weapon's **Projectile Prefab** is the wave and
  **Projectile Speed** its speed; **Special Range** is how far it goes. Damage = Special Damage × Damage × Special Damage
  stats, like the other specials.
- The wave is `Prefabs/Projectile_NoonlightWave.prefab`: a `Projectile` with **Pierce** 99. `Projectile.Pierce`
  (new, default 0) is how many targets a shot passes through after the first; each target is hit once.
- The pickup is `Prefabs/Pickup_Noonveil.prefab` (`WeaponPickup`: trigger, bobbing crescent on a ring). Walking over it
  adds Noonveil to the loadout and puts it in hand. `Level2RoomBuilder` places it in `Room_L2_Start`. The RunManager
  carries the loadout into Level 3.
- The HUD's melee ammo line now names the weapon: `ammo = null; // noonveil`.
