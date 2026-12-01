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

## Starter upgrades

**Tools > Upgrades > Create Starter Upgrades** creates or updates these (values live in `StarterUpgradeBuilder`;
running it again resets the assets to them):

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
| Speedrunner's Notes | Imagination | Rare | "You've done this route a hundred times. Go faster." | +20% speed, 1 suspicion |
| Grandpa's Lucky Dice | Imagination | Epic | "He swore the dice remembered him." | +5% crit chance, +0.5 crit multiplier, 2 suspicion |

All are stat-only (`Effect = None`). Effects such as `DashSlowTime` are read by the system they belong to
(e.g. the dash script) and come later (#39).

## Adding an upgrade

1. Easiest: add a line to `StarterUpgradeBuilder.Specs()` and run the menu item again.
   Or: right-click in `Data/Upgrades/` > Create > Unprompted > Upgrade and fill it in.
2. Add it to the floor's **Tech Upgrades** or **Fragment Upgrades** list (`Data/Floors/Floor_L1_Cyberjunk`).
   Build Playable Scenes fills these lists with every upgrade the builder makes.

## Testing without the screen

In Play mode, right-click the `UpgradeManager` component: **Test: Create Offer**, **Test: Reroll**,
**Test: Pick First Choice**. The Console shows the choices.
