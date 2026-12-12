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
| TitleMenu | Title | `TitleScreen` (menu + controls and settings panels) | 10 |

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

`HudController` listens to GameEvents, with no scene references to the player. The one thing it reads off the player
is its `PlayerLoadout`, taken from `GameEvents.PlayerSpawned`, for the weapons line.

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
| `PlayerSpawned` + `PlayerLoadout.LoadoutChanged` | weapons line above it: every weapon carried, the one in hand in brackets, `[Debugger]  Mantis Butter Knives  // [Q] swap` |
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

## Build screen (#108)

**Tab** opens it, **Tab** or **Esc** closes it, and the game is paused (`GamePause`) while it's open. It doesn't open
while something else has paused the game (upgrade screen, later the code editor and dialogue), while a text field has
focus, or after the run ended.

`BuildScreen` (Tab, pause) covers the game and the HUD with the editor-dark background (theme `background`), so
nothing shows through on any floor, and hosts a `BuildPanel`, which draws three columns, each on a HUD-style dark
panel (theme `hudBacking`):

- **weapons**: every weapon carried, the one in hand marked `>` and `// in hand`, with damage, rate (attacks per
  second and seconds between), ammo and reload (ranged) or reach and combo (melee), and the special's damage and
  cooldown. Each number is the `WeaponData` value after the player's stats (`Damage` x `RangedDamage` / `MeleeDamage`,
  `FireRate`, `ReloadTime`, `SpecialDamage`), shown `10 -> 12.5` (highlighted) when a modifier changed it.
- **upgrades**: every owned upgrade once, in the order taken: name (rarity colour; imagination ones orange), stacks
  `2/3` (bright at max) or `unique`, and its **whole** description (wrapped, never cut). Past `Upgrades Per Column` (10)
  different upgrades, the list is split over two halves of the column.
- **stats**: every `StatType` as `base -> current`; changed ones are highlighted.

Nothing is copied: it reads `PlayerLocator.Player` (its `PlayerStatsHolder` and `PlayerLoadout`), each `WeaponData`,
and `RunStats.Current.Upgrades`, and refreshes on `UpgradePicked`, `PlayerWeaponChanged` and `PlayerHealthChanged`.

**Reusing it** (e.g. the pause menu, #51): `PlaytestUiBuilder.BuildBuildPanel(parent, theme)` builds the panel into
any canvas. Switching it on refreshes it; `Refresh()` does it by hand. Column widths are constants in the
"Build screen" section of `PlaytestUiBuilder`; wording is on `BuildPanel`.

Note for #51: when the build screen is open, Esc closes it, so the pause menu should not also open on that press.

## Title and controls (#22)

`Title.unity` is the first scene in the build. `TitleScreen` wires **continue();** (shown when a save exists),
**new_game();** (starts the Opening, with confirmation when replacing a save), **controls();**, **settings();** and
**quit();**. **Esc** or **< back** closes the controls or settings panel. The controls text comes from `docs/story.md`; the scene builder imports it.
Layout: `BuildTitle` in `PlaytestUiBuilder`.

## First-run help (S22): the controls card and the desk line

- **Controls card** (`ControlsCard`, Level 1 only, built by `BuildControlsCard` in `PlaytestUiBuilder`): on the run
  that shows the tutorial (`TutorialPrompts.ShouldRun`: first run, from the desk, at Level 1), it opens in the start room
  once the level's opening beat has played (or after **Wait For Intro Seconds**, 3, if none starts), pauses, and lists
  the basics from `controls-card` / `controls-card-gamepad` in docs/story.md (switching live). Space / Enter / click /
  Esc or A / B / Start closes it, after **Input Delay** (0.4 s) so the key that ended the dialogue doesn't. Shown once
  per save (`SaveData.controlsCardSeen`). The tutorial prompts still run after it; every key stays in the pause menu.
- **Desk line** (`DeskHint`, Hub, under the credits; built in `MetaSceneBuilder.BuildHub`): "// the archive is on
  your desk. [E] desk.open();" (`hub-desk-hint`, `hub-desk-hint-gamepad`), shown whenever nothing pauses until the desk
  menu has been opened once (`SaveData.deskOpened`, set on `DeskMenu.Opened`).

## Death and win screens (#23)

`RunEndScreen` shows a `run_log.txt` window on `GameEvents.RunEnded`. The final results and available actions are
described under Victory and defeat screens below. Titles and subtitles are serialized on `RunEndScreen` (Wording).
Layout: `BuildRunEndScreen` in `PlaytestUiBuilder`.

## Pause menu (#51, `PauseMenu`)

Every level scene, and the Hub (there without `build()` and `quit_to_hub()`). **Esc** opens it, but never on the same press that closed the build screen, the Java editor or a
dialogue (it only opens when the game wasn't paused on the previous frame either). Built by `PauseMenuBuilder`.

| Button | Does |
| --- | --- |
| `resume();` | closes it (Esc too) |
| `build();` | opens the build screen (the same panel as Tab) |
| `controls();` | every key, from the `controls` section of docs/story.md (shared with the Title screen) |
| `settings();` | master, music and sound-effects volume sliders and a fullscreen toggle (`SettingsPanel`, the same window as the Title's; `GameSettings`, saved in PlayerPrefs per machine and applied on startup) |
| `quit_to_hub();` | ends the run (`RunResult.Quit`) and loads the Hub; credits are already saved |
| `quit_to_title();` | the same, to the Title |

## Victory and defeat screens (#52, `RunEndScreen`)

Shown on `RunEnded`, with the run's stats from `RunStats.Current`: level reached, time, rooms cleared, kills, damage
dealt, damage taken, upgrades taken (names), fragments, suspicion (with its tier from `Data/Meta/Suspicion.asset`),
credits earned (already in the save) and, on a death, what killed you (the enemy that dealt the last hit, or
"ASSIST (vitals timer)"). `return_to_hub()` goes back to the Hub; `main_menu()` to the Title.
Every stats line fits the window on one line (`Max Stats Line Chars`, 70): the upgrades line shows the count, then
whole names (stacks as `x3`) while they fit, then `+N more`.

## Door icons and minimap (#43)

- **Door icons** (`DoorIcons`, one per level scene): a small shape just inside every connected door showing what is
  behind it: red square = combat, cyan diamond = fragment room, purple triangle (bigger) = boss. Placeholder shapes.
- **Minimap** (`MinimapView`, bottom-left on a dark panel): one square per room on the floor grid. Shows the rooms
  you've visited, the current one (highlighted) and the known neighbours of visited rooms; boss and fragment rooms
  are coloured once known. The **Hand-Drawn Map** imagination upgrade (`RevealFloor`) shows every room.
  The panel is small (240 x 180 at 1920 x 1080, 18 px cells) and fades to `Faded Alpha` (25%) while the player or an
  enemy is behind it on screen (`Fade Group`, checked with a physics overlap of the panel's area in the world), so it
  never hides the fight. It also fades out (`Dialogue Alpha`, 0) while a conversation is open, because the dialogue box covers
  part of that corner.

## Gamepad (stretch #10, `Scripts/Controls`)

- **Bindings** are in the project-wide actions (`Assets/Settings/InputSystem_Actions.inputactions`, Gamepad group):
  Attack `rightTrigger`, Special `leftTrigger`, Dash `buttonSouth`, Reload `buttonWest`, Interact `buttonNorth`,
  Next / Previous `rightShoulder` / `leftShoulder` (and the d-pad), Move `leftStick`. Aiming reads the right stick
  in `PlayerAim` (`Stick Dead Zone`, `Aim Where Moving`, `Stick Aim Distance`).
- **`ControlScheme`** (static) knows whether the gamepad or the keyboard and mouse was used last, and raises `Changed`.
- **`MenuInput`** (static) is the menu keys from either: Pause (Esc / Start), Back (Esc / B / Start), Build (Tab /
  View), Reroll (R / Y), Advance (Space / Enter / click / A). Every screen that closed on Esc uses it.
- **Menus** move and click through the EventSystem (the Input System UI module's default actions: stick / d-pad, A,
  B). Every EventSystem (`UiFactory.EventSystem`) has a `GamepadSelection`: with the gamepad in use and nothing
  selected, it selects the top-left button of the window on top, and it scrolls the selection into view in lists.
- **Prompts**: every EventSystem also has an `InputPrompts` with `Data/UI/InputPrompts.asset` (keyboard label ->
  gamepad label pairs, e.g. `[E]` -> `[Y]`, `[Esc]` -> `[B]`). With the gamepad in use it shows every UI label converted
  (the code editor's text is never touched). Write UI text with keyboard labels; add a pair for a new one. The
  tutorial and the controls lists have gamepad versions in docs/story.md (`tutorial-prompts-gamepad`,
  `controls-gamepad`), and so do the first-run controls card and the Hub's desk line (`controls-card-gamepad`,
  `hub-desk-hint-gamepad`).
