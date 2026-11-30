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
`ammo = {0}/{1}`, `reloading...`, `ammo = null; // knives`, `level {0} // {1}`. These survive a theme change but
not a rebuild of the scene; change the default in the script to make it permanent.

### Swapping in real art

Bars are plain `Image`s with no sprite; give the `Image` a sprite (Image Type Sliced) for a framed bar. The fill
works by moving its right anchor, so any sprite works.

## HUD (#21)

`HudController` listens to GameEvents only, with no references to the player:

| Event | Shows |
| --- | --- |
| `PlayerHealthChanged` | HP bar + `hp = 87/100` |
| `PlayerDashCooldownChanged` | `dash = 1/2` + recharge bar (full when every charge is ready) |
| `PlayerAmmoChanged` | `ammo = 9/12` (red at 25% or less), `reloading...`, or the melee text when magazine size is 0 |
| `PlayerWeaponChanged` | weapon name + `[RMB] Special` |
| `FloorStarted` | `level 1 // Cyberjunk 2177` |
