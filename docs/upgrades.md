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
upgrades.TakeFallback();              // nothing left to offer: heal instead (see "When the pool runs out")

upgrades.IsEligible(u)    // could u be offered now (in the pool, below its max)?
upgrades.EligibleUpgrades() / EligibleCount() / PoolUpgrades()
upgrades.HasFallback      // true when nothing in the pool can be offered
upgrades.ChoicesPerOffer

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

### When the pool runs out (#108)

- An upgrade at its **Max Stacks** (or a unique one already owned) is **never offered**: its weight is 0, so the
  roller skips it. A reroll only tops up with choices from the same offer, which were eligible.
- **Fewer left than card slots**: the offer has fewer choices and the screen shows only that many cards.
- **None left**: the offer is empty and `HasFallback` is true. The screen shows one **fallback card**
  (`hp = maxHP;` "Restore Defaults"). Taking it calls `TakeFallback()`, which heals `Fallback Heal Fraction` (1 = to
  full) of max HP. It isn't an upgrade: no `UpgradePicked`, nothing added to the run. Turn it off with
  `Offer Fallback`; the card's wording is on `UpgradeScreen` (`Fallback Code / Name / Description`).

Who calls it: the upgrade screen (#20) calls `CreateOffer()` when a combat room is cleared, `Reroll()` from its
button and `Pick()` when a choice is clicked. After an elite room it opens `1 + Bonus Picks` times, one after another
(`UpgradeScreen.PicksLeft`). The shop (`ShopScreen`, stretch #9) stocks from `EligibleUpgrades()` and buys with
`Apply()`, so it never sells an upgrade the run can't take.

## Stat math

Each `StatModifier` is `stat`, `type`, `value`. Final value = `(base + all Flat) * (1 + sum of PercentAdd) * each (1 + PercentMult)`.
Damage-type stats are multipliers with base 1. Lower `ReloadTime` is faster (a PercentAdd of -0.25 reloads 25% faster).

## What the screen shows

- **Tech**: `CodeLine` is a line of code, e.g. `maxHP += 15;`.
- **Imagination**: `CodeLine` is a short human line, e.g. *"You've done this route a hundred times. Go faster."*
- `Description` is the plain effect text, e.g. "+15 max HP (and heals 15)."

## The upgrade pool (23)

**Tools > Upgrades > Create Upgrades** creates the missing ones (the defaults live in `StarterUpgradeBuilder`;
existing, possibly tuned, upgrade assets are kept; Reset Assets to Defaults writes the defaults back). Build Playable Scenes puts every Tech upgrade in each floor's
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
| **Sandwichvistan** | Tech | Epic | `if (dashed) Time.scale = 0.5f;` | **dashing slows time** to 50% for 1.5 s; you don't slow down: movement, attacks, reload, specials and your bullets keep full speed (`PlayerClock`); less if chained (S19: past 3 s of slow in the last 12 s each dash gets less, none at 5 s) (`DashSlowTime`, value = time scale, duration) |
| **Mono-Wi-Fi** | Tech | Rare | `hit.Chain(targets: 2);` | **hits chain** to 2 more enemies within 4 units for 50% damage (`ChainHit`, value = targets) |
| **Smart-ish Link** | Tech | Rare | `bullets.homing += 0.5;` | **bullets home** in on the nearest enemy (`ProjectileHoming` stat) |
| Overclocked Trigger Finger | Tech | Common | `attackSpeed *= 1.2;` | +20% attack speed |
| Discount Synapse Booster | Tech | Common | `dash.cooldown *= 0.75;` | dash charges refill 25% faster |
| **Flask of Mild Sadness** | Tech | Common | `flask.charges += 1;` | **+1 flask charge**: press **E** to heal 35% of max HP; refills every level (`HealCharges` stat, `PlayerFlask`) |
| **Bloodhound's Shuffle** | Tech | Rare | `if (dashed) enemies.Forget(1f);` | after a dash **enemies lose track of you** for 1 s (you fade out), +0.5 dash distance; S19: bosses only for 0.3 s, ASSIST never, and less if chained (same falloff as Sandwichvistan) (`DashHidden`, duration = first copy's seconds, value = +seconds per extra copy) |
| **Creeks of Ketchup** | Tech | Rare | `hit.Bleed(4, stacks: 5);` | **hits make enemies bleed**: 4 damage/s per stack for 3 s, up to 5 stacks (`BuildBleed`, value = max stacks, duration) |
| **Assassin's Crimson Spork** | Tech | Rare | `if (crit) hp += 3;` | **critical hits heal 3 HP**, +5% crit chance (`HealOnCrit`, value = HP) |
| Twinblade Coupon | Tech | Common | `ranged.damage *= 1.25;` | +25% ranged damage |
| Great Rune of the Unemployed | Tech | Epic | `maxHP += 25; knockback *= 1.3;` | +25 max HP, +30% knockback |
| Speedrunner's Notes | Imagination | Rare | "You've done this route a hundred times. Go faster." | +20% speed, 1 suspicion |
| Grandpa's Lucky Dice | Imagination | Epic | "He swore the dice remembered him." | +5% crit chance, +0.5 crit multiplier, 1 suspicion |
| Mom's Fridge Drawing | Imagination | Rare | "You drew it in second grade. It's still on the fridge." | +20 max HP, 1 suspicion |
| Cold Pizza at 3 A.M. | Imagination | Rare | "The best code you ever wrote, you wrote at 3 a.m." | +15% attack speed, +10% speed, 1 suspicion |

## Stacking (playtest fixes)

Every upgrade is either **stackable** (up to **Max Stacks** copies; each copy adds its modifiers again, so `PercentAdd`
values add up) or **unique** (Max Stacks 1: once owned it's never offered again). `UpgradeData.maxStacks` (Core,
default 1) holds it; `StarterUpgradeBuilder` sets it with `.Stacks(n)`. `UpgradeManager` never offers an upgrade the
run already holds Max Stacks copies of, and `Apply` refuses it. The card shows `// owned: 1 -> 2 (max 3)` for a
stackable upgrade and `// unique` for a unique one.

| Upgrade | Max | Stacking rule (per extra copy) |
| --- | --- | --- |
| Gorilla Grip Arms | 2 (S12, was 3) | +30% melee damage (2: +60%) |
| Kiro-shy Optics | 2 (S12, was 3) | +10% crit chance (2: +20%) |
| Subdermal Bubble Wrap | 5 | +15 max HP and heals 15 (5: +75) |
| Overstretched Tendons | 2 | +1 dash charge (2: 3 charges) |
| Nerdtree's Favor | **unique** | |
| Ruin Arc | 2 | +15% damage (2: +30%) |
| Shard of the Jar Guy | 2 (S12, was 3) | +30% special damage (2: +60%) |
| Hot-Swap Holster | 2 | reload another 25% faster (2: 50% of the time) |
| Sandwichvistan | **unique** | (a second copy wouldn't slow time further) |
| Mono-Wi-Fi | 2 | +2 chain targets (2: 4 targets) |
| Smart-ish Link | **unique** (S12, was 2) | |
| Overclocked Trigger Finger | 2 (S12, was 3) | +20% attack speed (2: +40%) |
| Discount Synapse Booster | 2 | dash refills another 25% faster (2: 50% of the time) |
| Flask of Mild Sadness | 3 | +1 flask charge (3: 3 charges, `flask = 3/3`) |
| Bloodhound's Shuffle | 3 | +0.5 dash distance and +0.5 s hidden (1: 1 s, 2: 1.5 s, 3: 2 s). Effect Duration = first copy's seconds, Effect Value = seconds per extra copy |
| Creeks of Ketchup | **unique** (S12, was 2) | (up to 5 bleed stacks) |
| Assassin's Crimson Spork | 2 (S12, was 3) | +3 HP healed per crit and +5% crit chance (2: 6 HP, +10%) |
| Twinblade Coupon | 2 (S12, was 3) | +25% ranged damage (2: +50%) |

| Great Rune of the Unemployed | **unique** | |
| Speedrunner's Notes | **unique** | (every Imagination upgrade is unique) |
| Grandpa's Lucky Dice | **unique** | |
| Mom's Fridge Drawing | **unique** | |
| Cold Pizza at 3 A.M. | **unique** | |

## Special effects (#39)

Upgrades with an `Effect` are run by the system they belong to; the numbers are the upgrade asset's **Effect Value**
and **Effect Duration** (meaning per effect in the table above). Taking the same Tech upgrade again stacks: values add
up (e.g. two Mono-Wi-Fi = 4 chain targets); Sandwichvistan uses the strongest single copy.

| Effect | Run by | How |
| --- | --- | --- |
| `ChainHit`, `BuildBleed`, `HealOnCrit` | `PlayerUpgradeEffects` (on the player) | **on-hit**: listens to `GameEvents.EnemyDamaged` for hits whose Source is the player, so it works with every weapon and special. Chain hits and bleed ticks use another Source, so they never set off more effects. Bleed is a `BleedStatus` added to the enemy. |
| `DashSlowTime`, `DashHidden` | `PlayerUpgradeEffects` | on `PlayerDash.Dashed`. Slow motion goes through `GamePause.SetNormalTimeScale` (hit-stop and pausing return to it); player scripts and the player's bullets run on `PlayerClock` (1 / time scale faster), so only the world slows down. Hiding goes through `PlayerLocator.HideFor` (enemies only target the player when `PlayerTargetable`). |
| `HealCharges` stat | `PlayerFlask` (on the player) | Interact (E) drinks a charge, unless the player stands on something to read (`InteractFocus.Taken`, claimed by a `Readable`). |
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

**Tools > Upgrades > Grant Upgrades (Play mode)** (Editor only, `UpgradeGrantWindow`): every upgrade in the project
with owned / max and whether it can be offered now. **+1** and **Max** grant copies through `UpgradeManager.Apply`
(same rules as picking). **Max every upgrade in the pool** empties the pool; **Open upgrade screen** shows an offer
right away, to check fewer cards and the fallback.
