# Upgrades: API and data

Scripts live in `Assets/_Project/Scripts/Upgrades/` (namespace `Game.Upgrades`). Upgrade assets live in
`Assets/_Project/Data/Upgrades/`. The data class is `UpgradeData` in `Scripts/Core/Data` (shared contract).

## The pieces

| Piece | What it does |
| --- | --- |
| `UpgradeData` (Core) | One upgrade: name, description, `CodeLine`, `Pool` (Tech / Imagination), `Rarity` (Common / Rare / Epic), `SuspicionCost`, a list of `StatModifier`s and an optional special `Effect`. |
| `UpgradeRoller` | Pure logic. `Roll(pool, count, weights, rng, weightOf)` picks `count` *different* upgrades, weighted by rarity. |
| `RarityWeights` | Weights per rarity. Default Common 60, Rare 30, Epic 10 (only the ratios matter). |
| `UpgradeManager` | One per level scene. Makes offers, rerolls, applies picks, raises the events. |
| `PlayerHealthSync` (Player) | Keeps `Health` max HP equal to the `MaxHealth` stat, so `maxHP += 15` works. |
| `RunManager` (Meta) | Records every pick in `RunStats.Current.Upgrades`, re-applies them when a player spawns, and clears them on a new run. |

## UpgradeManager API

```csharp
[SerializeField] private UpgradeManager upgrades;   // scene reference

IReadOnlyList<UpgradeData> choices = upgrades.CreateOffer(); // 3 choices, weighted by rarity; rerolls reset
bool ok = upgrades.Reroll();          // new choices (avoids the current ones); false when RerollsLeft == 0
bool picked = upgrades.Pick(choices[1]); // must be one of CurrentOffer
upgrades.Apply(someUpgrade);          // give an upgrade directly (rewards, debug); same events as Pick
upgrades.ClearOffer();                // drop the offer without picking

upgrades.CurrentOffer   // the current choices (empty after a pick)
upgrades.HasOffer
upgrades.RerollsLeft
upgrades.OfferChanged   // event: new offer, reroll, or cleared
```

**Picking** (`Pick` / `Apply`):
1. Adds the upgrade's `StatModifier`s to the player's `PlayerStats` (`PlayerStats.ApplyUpgrade`, tagged with the upgrade).
   The player is found through `GameEvents.PlayerSpawned`.
2. Raises `GameEvents.UpgradePicked(upgrade)`.
3. For **Imagination** upgrades, also raises `GameEvents.FragmentCollected(upgrade)`. The RunManager then adds
   `SuspicionCost` to the run's suspicion and raises `SuspicionChanged`.

**The pool** is the current floor's `TechUpgrades`, plus its `FragmentUpgrades` when `Include Imagination` is on
(on for the playtest so they can be tested; later only fragment rooms (#40) should offer them). The floor comes from
`GameEvents.FloorStarted`. If the floor has none, `Fallback Pool` is used.

**Rules**
- No duplicates inside one offer.
- Imagination upgrades never come back once taken, and are half as likely as their rarity says (`Imagination Weight Multiplier`).
- Tech upgrades can be offered again and stack (`Tech Can Repeat`).
- Settings on the component: `Choices Per Offer` (3), `Rerolls Per Offer` (1), `Rarity Weights`.

Who calls it: the upgrade screen (#20) calls `CreateOffer()` when a combat room is cleared, `Reroll()` from its
button and `Pick()` when a choice is clicked.

## Stat math

Each `StatModifier` is `stat`, `type`, `value`. Final value = `(base + all Flat) * (1 + sum of PercentAdd) * each (1 + PercentMult)`.
Damage-type stats are multipliers with base 1. Lower `ReloadTime` is faster (a PercentAdd of -0.25 reloads 25% faster).

## What the screen shows

- **Tech**: `CodeLine` is a line of code, e.g. `maxHP += 15;`.
- **Imagination**: `CodeLine` is a short human line, e.g. *"You've done this route a hundred times. Go faster."*
- `Description` is the plain effect text, e.g. "+15 max HP (and heals 15)."

## The upgrade pool (23)

**Tools > Upgrades > Create Upgrades** creates or updates all of them (values live in `StarterUpgradeBuilder`;
running it again resets the assets to them). Build Playable Scenes puts every Tech upgrade in each floor's
**Tech Upgrades** and every Imagination one in **Fragment Upgrades**.

| Upgrade | Pool | Rarity | Line | Effect |
| --- | --- | --- | --- | --- |
| Gorilla Grip Arms | Tech | Common | `melee.damage *= 1.3;` | +30% melee damage |
| Kiro-shy Optics | Tech | Rare | `critChance += 0.10;` | +10% crit chance |
| Subdermal Bubble Wrap | Tech | Common | `maxHP += 15;` | +15 max HP |
| Overstretched Tendons | Tech | Rare | `dash.charges += 1;` | +1 dash charge |
| Nerdtree's Favor | Tech | Rare | `maxHP += 10; speed *= 1.1;` | +10 max HP, +10% speed |
| Ruin Arc | Tech | Epic | `damage *= 1.15;` | +15% damage |
| Shard of the Jar Guy | Tech | Rare | `special.damage *= 1.3;` | +30% special damage |
| Hot-Swap Holster | Tech | Common | `reload.time *= 0.75;` | reload 25% faster |
| **Sandwichvistan** | Tech | Epic | `if (dashed) Time.scale = 0.5f;` | **dashing slows time** to 50% for 1.5 s; you don't slow down: movement, attacks, reload, specials and your bullets keep full speed (`PlayerClock`) (`DashSlowTime`, value = time scale, duration) |
| **Mono-Wi-Fi** | Tech | Rare | `hit.Chain(targets: 2);` | **hits chain** to 2 more enemies within 4 units for 50% damage (`ChainHit`, value = targets) |
| **Smart-ish Link** | Tech | Rare | `bullets.homing += 0.5;` | **bullets home** in on the nearest enemy (`ProjectileHoming` stat) |
| Overclocked Trigger Finger | Tech | Common | `attackSpeed *= 1.2;` | +20% attack speed |
| Discount Synapse Booster | Tech | Common | `dash.cooldown *= 0.75;` | dash charges refill 25% faster |
| **Flask of Mild Sadness** | Tech | Common | `flask.charges += 1;` | **+1 flask charge**: press **E** to heal 35% of max HP; refills every level (`HealCharges` stat, `PlayerFlask`) |
| **Bloodhound's Shuffle** | Tech | Rare | `if (dashed) enemies.Forget(1f);` | after a dash **enemies lose track of you** for 1 s (you fade out), +0.5 dash distance (`DashHidden`, duration) |
| **Creeks of Ketchup** | Tech | Rare | `hit.Bleed(4, stacks: 5);` | **hits make enemies bleed**: 4 damage/s per stack for 3 s, up to 5 stacks (`BuildBleed`, value = max stacks, duration) |
| **Assassin's Crimson Spork** | Tech | Rare | `if (crit) hp += 3;` | **critical hits heal 3 HP**, +5% crit chance (`HealOnCrit`, value = HP) |
| Twinblade Coupon | Tech | Common | `ranged.damage *= 1.25;` | +25% ranged damage |
| Great Rune of the Unemployed | Tech | Epic | `maxHP += 25; knockback *= 1.3;` | +25 max HP, +30% knockback |
| Speedrunner's Notes | Imagination | Rare | "You've done this route a hundred times. Go faster." | +20% speed, 1 suspicion |
| Grandpa's Lucky Dice | Imagination | Epic | "He swore the dice remembered him." | +5% crit chance, +0.5 crit multiplier, 2 suspicion |
| Mom's Fridge Drawing | Imagination | Rare | "You drew it in second grade. It's still on the fridge." | +20 max HP, 1 suspicion |
| Cold Pizza at 3 A.M. | Imagination | Rare | "The best code you ever wrote, you wrote at 3 a.m." | +15% attack speed, +10% speed, 1 suspicion |

## Special effects (#39)

Upgrades with an `Effect` are run by the system they belong to; the numbers are the upgrade asset's **Effect Value**
and **Effect Duration** (meaning per effect in the table above). Taking the same Tech upgrade again stacks: values add
up (e.g. two Mono-Wi-Fi = 4 chain targets); Sandwichvistan uses the strongest single copy.

| Effect | Run by | How |
| --- | --- | --- |
| `ChainHit`, `BuildBleed`, `HealOnCrit` | `PlayerUpgradeEffects` (on the player) | **on-hit**: listens to `GameEvents.EnemyDamaged` for hits whose Source is the player, so it works with every weapon and special. Chain hits and bleed ticks use another Source, so they never set off more effects. Bleed is a `BleedStatus` added to the enemy. |
| `DashSlowTime`, `DashHidden` | `PlayerUpgradeEffects` | on `PlayerDash.Dashed`. Slow motion goes through `GamePause.SetNormalTimeScale` (hit-stop and pausing return to it); player scripts and the player's bullets run on `PlayerClock` (1 / time scale faster), so only the world slows down. Hiding goes through `PlayerLocator.HideFor` (enemies only target the player when `PlayerTargetable`). |
| `HealCharges` stat | `PlayerFlask` (on the player) | Interact (E) drinks a charge. |
| `ProjectileHoming` stat | `PlayerWeapon` → `Projectile.SetHoming` | the bullet turns toward the nearest enemy within 7 units (360°/s × strength). |

Settings that aren't per-upgrade (chain range and damage fraction, bleed damage per stack, how faded a hidden player
is, flask heal amount) are on the `PlayerUpgradeEffects` / `PlayerFlask` components (set by `PlayerPrefabBuilder`).

The other `UpgradeEffect` values (Kerenzik-off, Lion's Paw, Hand-Drawn Map, Bottomless Mag, 200-Hour Save File, ...)
aren't used by any upgrade yet.

## Adding an upgrade

1. Easiest: add a line to `StarterUpgradeBuilder.Specs()` (`.With(effect, value, duration)` for a special effect) and
   run **Tools > Upgrades > Create Upgrades** again.
   Or: right-click in `Data/Upgrades/` > Create > Unprompted > Upgrade and fill it in.
2. Add it to the floors' **Tech Upgrades** or **Fragment Upgrades** lists (`Data/Floors/Floor_L*`).
   Build Playable Scenes fills these lists on all three floors with every upgrade the builder makes.

## Testing without the screen

In Play mode, right-click the `UpgradeManager` component: **Test: Create Offer**, **Test: Reroll**,
**Test: Pick First Choice**. The Console shows the choices.
