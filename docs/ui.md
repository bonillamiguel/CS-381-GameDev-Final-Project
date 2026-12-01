# UI: how it's built and how to restyle it

The project already has **UGUI** (`com.unity.ugui`), so every screen is a UGUI Canvas with legacy `Text`
and `Image` components. No TextMeshPro (it would need its essential resources imported first).
Scripts live in `Assets/_Project/Scripts/UI/` (namespace `Game.UI`).

## Where the UI comes from

**Tools > Playtest > Build Playable Scenes** builds every canvas from code (`UI/Editor/PlaytestUiBuilder.cs`,
helpers in `UI/Editor/UiFactory.cs`). Running it again **rebuilds the scenes**, so hand edits made to UI objects
in `Level1_Cyberjunk` or `Title` are lost. Restyle through the theme or the builder instead (below).

| Canvas | Scene | Script | Sort order |
| --- | --- | --- | --- |
| HUD | Level1_Cyberjunk | `HudController` | 0 |
| UpgradeScreen | Level1_Cyberjunk | `UpgradeScreen`, `UpgradeChoiceView` x3 | 10 |
| RunEndScreen | Level1_Cyberjunk | `RunEndScreen` (death + win) | 15 |
| TitleMenu | Title | `TitleScreen` (menu + controls panel) | 10 |

The level scene also has an `EventSystem` with the Input System UI module (the project uses the new Input
System only; the old `StandaloneInputModule` would throw errors).

All canvases are Screen Space Overlay with a Canvas Scaler (Scale With Screen Size, 1920x1080, match 0.5),
so layout numbers in the builder are 1920x1080 pixels.

## Restyling

### 1. Colours, font, sizes: the theme asset (no code)

`Assets/_Project/Data/UI/UiTheme.asset` (created by the builder; also Create > Unprompted > UI Theme).

- **Font Names**: installed OS fonts, the first one found is used (default Consolas, Cascadia Mono,
  Courier New). `UiFontApplier` on each canvas swaps them in at runtime, so no font file ships with the game.
  To ship a real font instead: import the .ttf, assign it to the Texts in `UiFactory.Label`, and clear Font Names.
- **Sizes**: small / body / heading / title.
- **Editor-style colours**: background, panel, gutter (line numbers), keyword (blue), function (yellow),
  string (orange), comment (green), text, dim text.
- **Game colours**: health, dash, bar back, danger, win; **rarity** colours for upgrade cards.

After changing it, run **Tools > Playtest > Build Playable Scenes** again.

### 2. Layout: the builder

Positions and sizes are in `PlaytestUiBuilder` (one method per screen, e.g. `BuildHud`). Change the numbers and
rebuild. Anchors: HP and dash top-left, level top-right, weapon and ammo bottom-right.

### 3. Wording: the components

Text formats are serialized on the components, e.g. `HudController`: `hp = {0}/{1}`, `dash = {0}/{1}`,
`ammo = {0}/{1}`, `reloading... {0:0.0}s`, `ammo = null; // {0}` (the melee weapon's name), `level {0} // {1}`,
`special = ready` / `special = {0:0.0}s`, and the cooldown rows (`{0} = {1}/{2}`, `{0} = ready`, `{0} = {1:0.0}s`,
`{0} = active {1:0.0}s`, key hint ` [{0}]`). These survive a theme change but
not a rebuild of the scene; change the default in the script to make it permanent.

### Swapping in real art

Bars are plain `Image`s with no sprite; give the `Image` a sprite (Image Type Sliced) for a framed bar. The fill
works by moving its right anchor, so any sprite works.

## HUD (#21)

`HudController` listens to GameEvents only, with no references to the player.

Every text group sits on a **semi-transparent dark panel** (UiTheme **Hud Backing**, code-editor dark at 72%) that
sizes itself to its text (layout groups + ContentSizeFitter), so the HUD reads on every floor, including Level 3's
pale one: status top-left (HP, dash, cooldown rows; hidden rows take no space), level top-right, vitals timer and
toast top centre (their panels hide with them), weapon / special / ammo / reload bottom-right. Layout:
`PlaytestUiBuilder.BuildHud`, helpers `UiFactory.Panel / Group / LayoutLabel / LayoutBar`.

| Event | Shows |
| --- | --- |
| `PlayerHealthChanged` | HP bar + `hp = 87/100` |
| `PlayerDashCooldownChanged` | `dash = 1/2` + recharge bar (full when every charge is ready) |
| `PlayerAmmoChanged` | `ammo = 9/12` (red at 25% or less), `reloading...`, or the melee text when magazine size is 0 |
| `PlayerWeaponChanged` | weapon name + `[RMB] Special` |
| `PlayerAbilityChanged` | cooldowns, charges and timers, see below |
| `FloorStarted` | `level 1 // Cyberjunk 2177` |
| `BossCopiedUpgrades` | toast (top centre, 4 s): `// ASSIST.copy("Ruin Arc", ...);` |

### Cooldowns and timers (playtest fixes)

Everything with a cooldown, charges or a running effect sends a `PlayerAbilityStatus` on
`GameEvents.PlayerAbilityChanged` (Id, key hint, visible, charges / max, seconds left / total, active), only when
what's shown changes. The HUD needs no reference to the player. Bright (`Ready Color`, theme `function`) = ready,
dim (`Cooling Color`, theme `dimText`) = waiting, cyan (`Active Color`, theme `dash`) = effect running.

| Id | Sent by | HUD |
| --- | --- | --- |
| `special` | `PlayerSpecial` | right of the weapon name: `special = ready` (bright) or `special = 2.4s` (dim), with a small bar that fills up; hidden for a weapon with no special |
| `reload` | `PlayerWeapon` | the ammo line reads `reloading... 0.6s`, with a bar under it that fills up |
| `flask` | `PlayerFlask` | a row under dash once you own it: `flask = 1/1 [E]`, dim at `0/1` |
| `sandwichvistan`, `bloodhoundsShuffle` | `PlayerUpgradeEffects` | a row under dash once owned: `= active 1.2s` (cyan, bar drains) while the effect runs, otherwise `= ready [Space]` when a dash charge is ready or the seconds until the next one |

Rows under dash (4, built by `PlaytestUiBuilder`) are given out in the order the abilities first appear. A new
ability only needs an `AbilityStatusSender` and a unique Id; no HUD change.

## Upgrade screen (#20)

A code-editor window: a tab bar (`upgrades.cs`), a gutter with line numbers, a header line of "code",
three choice cards and a `reroll();` button.

- **Opens** 0.6 s (real time) after `GameEvents.RoomCleared` for a **Combat** room (not Start/Boss rooms, not after
  the player died or the run ended).
- **Pauses gameplay** while open through `GamePause` (time scale 0 and the player's controls off).
- **Uses the #19 API**: `UpgradeManager.CreateOffer()` on open, `Reroll()` from the button or **R**,
  `Pick()` from a click, **1/2/3**, or arrows + Enter. Input is ignored for 0.35 s after opening, so a held fire
  button can't pick by accident.
- Each card (`UpgradeChoiceView`) shows: the **code line** (Tech, numbers highlighted) or the quoted **human line**
  (Imagination), the **name** with a rarity tag in the rarity colour (and `// imagination`), and the **effect** as a
  comment. The stripe on the left is the rarity colour.

Restyle: colours come from the theme (`background`, `panel`, `panelHover`, `gutter`, `keyword`, `number`,
`stringColor`, `comment`, rarity colours). Window and card sizes are constants at the top of the
"Upgrade screen" section in `PlaytestUiBuilder`. The reroll wording is on `UpgradeScreen` (`Reroll Format`).

## Title and controls (#22)

`Title.unity` is the first scene in the build. `TitleScreen` wires **play();** (loads `First Level Scene`,
`Level1_Cyberjunk`), **controls();** (opens the `controls.cfg` panel; **Esc** or **< back** closes it) and **quit();**.
The controls text is the serialized `Controls` field on `TitleScreen` (data, not code); edit it there, or change the
default in the script so a rebuild keeps it. Layout: `BuildTitle` in `PlaytestUiBuilder`.

## Death and win screens (#23)

`RunEndScreen` shows a `run_log.txt` window on `GameEvents.RunEnded`: **Died** gives `Unhandled exception: PlayerDied`
(danger colour), **Won** (after the Level 1 boss) gives `Build succeeded.` (win colour) with the temporary-ending line.
Below: level reached (+ name), time, enemies killed, rooms cleared, damage taken, upgrades (names), suspicion,
from `RunStats.Current`. **> restart();** reloads the level (a fresh run); **> main_menu();** loads `Title`.
The game stays paused behind it (the RunManager pauses on RunEnded; loading a scene unpauses).
Titles and subtitles are serialized on `RunEndScreen` (Wording); layout is `BuildRunEndScreen` in `PlaytestUiBuilder`.
