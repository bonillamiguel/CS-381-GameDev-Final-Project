# Art: Kenney 1-Bit Pack, tinted per place

Everything in the world is drawn with sprites from the **Kenney 1-Bit Pack** (CC0, `Assets/ThirdParty/kenney_1-bit-pack`),
tinted with each place's palette. The pack's files aren't changed; we only reference its sprites. Santiago's art
(#3, PR #75) can replace any of them later without code changes (see [Swapping in other art](#swapping-in-other-art)).

## How it fits together

| Step | Menu item | What it does |
| --- | --- | --- |
| Import | Tools > Art > Import Kenney 1-Bit Pack | Import settings of every texture in the pack: Pixels Per Unit 16, Point filter, no compression, no mipmaps, Full Rect. Slices `Tilesheet/monochrome-transparent_packed.png` (white on transparent, 49 x 22 cells of 16 px) into one sprite per non-empty cell, named `kenney_cCC_rRR` (column, row from the top-left). (`KenneyPack`) |
| Library | Tools > Art > Create Art Library | `Data/Art/ArtLibrary.asset`: one entry per key below (sprite, tint, flip, note). Create-only: missing keys are added, existing entries are kept. (`ArtLibraryBuilder`) |
| Apply | Tools > Art > Apply Art Library | Copies the library onto the tiles, room prefabs (locked/sealed doors, the fragment in fragment rooms), player, enemies, bosses, projectiles and pickups. (`ArtApplier`) |
| Reset | Tools > Art > Reset Art Library to Defaults | Puts every entry back to the defaults below (asks first), then Applies. Touches nothing but the library and the looks. Command line: `-executeMethod Game.Art.EditorTools.ArtLibraryBuilder.ResetFromCommandLine`. |
| Scenes | Tools > Playtest > Build Playable Scenes | Runs all three, then builds the scenes; the Hub props, door icons, camera backgrounds and spawn-warning colour are read from the library. |

**Looks are tuned on the ArtLibrary, not on prefabs.** Apply only writes looks (sprites, tints, flips, the outline / glow
/ aim-flip / per-level tint / held-weapon components, each weapon's Held Sprite, the visual "Aim" pivot of ranged enemies, the floating fragment) and the telegraph colour. It never
touches gameplay numbers, but a sprite or tint set by hand on a prefab is replaced on the next Apply. Code:
`Scripts/Art/` (runtime: `ArtLibrary`, `SpriteOutline`, `GlowBob`, `AimFlip`, `FragmentVisual`) and `Scripts/Art/Editor/`.

## Camera

Level cameras and the Hub camera have a **Pixel Perfect Camera** (URP): 16 assets PPU, reference 480 x 270 in the levels
(orthographic size 8.44, about the old 8.5) and 320 x 180 in the Hub (5.63). Crop Frame is Stretch Fill: the world renders
at a whole multiple of the reference resolution (4x at 1920 x 1080) and is stretched to the window, so the view is the
same size at every resolution. Pixel Snapping is on. The HUD and every menu are Screen Space Overlay canvases, drawn on
top at full resolution, so the HUD is unaffected. The Opening and Ending scenes keep their plain camera.

## Lighting and post-processing (S8)

Each level has a look asset, `Data/Art/Look/LevelLook_L1..L3` (`LevelLookData`, made create-only by
`LevelLookBuilder`: tune it in the Inspector). `LevelLighting` (in each level scene, object "Lighting") applies it at
runtime: the global 2D light's colour and intensity, a point light parented to the player, coloured accent lights in
each room's corners (cycling the look's colours; optional neon flicker), and a global Volume whose profile (bloom,
vignette, colour adjustments) is built from the look. The level camera renders post-processing.

| Level | Global light | Accents | Post |
| --- | --- | --- | --- |
| 1 Cyberjunk | cold blue, 0.75 | magenta / cyan, flickering | bloom 1.2, purple-black vignette, +contrast, +saturation |
| 2 Elden Necklace | warm gold, 0.8 | gold / ember | bloom 0.8, brown vignette, warm filter |
| 3 the Core | pale blue-white, 0.95; no player light | pale blue, faint | bloom 0.1 at threshold 1.5 (nothing on the floor blooms), desaturated (-30), contrast from dark line art |

Readability: the player's sprites and every telegraph use URP's `Sprite-Unlit-Default` material (lights never darken
them; `Telegraph.DefaultMaterial` is set by the lighting), and the player carries the strongest light, except in the
Core (look pass 2): on its off-white floor any light around him read as a big white halo, so he has none there and
stands out by colour against the pale floor.

Look, dressing and atmosphere assets carry a `builderVersion`: an asset made by an older pass of its builder is rebuilt
once (`EditorAssetUtil.RebuildIfOlder`), then it is create-only again. Look pass 2 is version 2; look pass 3 is
dressing version 4 and atmosphere version 3.

## Room sets and landmarks (S8)

Each floor has a dressing asset, `Data/Art/Dressing/Dressing_L{level}-{floor}` (`FloorDressingData`, made create-only
by `FloorDressingBuilder` from Kenney cells: tune it in the Inspector), following docs/script-v2.md "Maps and
landmarks". The room layouts stay the level's (docs/rooms.md); the dressing is what fills them on that floor, placed
at runtime by `RoomDressing` (object "RoomDressing" in each level scene) a frame after the floor is generated:

- **Calm floor** (look pass 2): every floor cell is redrawn at runtime with one plain solid tile in the floor's colour
  (about a third of the walls' brightness, so props, notes, pickups and enemies stand out; the Core is off-white under
  dark blue-grey line art instead), with ~10% sparse variants (grit, grass, pebbles, wet tiles) over a solid underlay,
  optionally a subtle checker (Konbini marble, Godrick flagstones) or, in the Training Set, a stitched second floor with
  a glitch seam. Only the floor tilemap changes; the walls (which carry the collider) are never touched.
- **Groups** (look pass 2): pieces placed together, in the open or as a row along the north / south wall: campfire
  camps, neon signs, vending rows, food stalls, parked cars, ramparts, glued statues, floating words. Obstacle blocks
  get a solid backing under their cover sprite, so they read as one thing.
- **Wall props** on the tiles along the outer walls, **open props** (small, so they never read as cover) on the
  open floor, **decals** snapped to tiles (translucent: cracks, puddles, other tiles), **cover** sprites drawn over the
  obstacle blocks (which already block movement and shots), and per-floor floor / wall tile tints.
- Kept clear: doorways, enemy spawn points, the middle of start / exit / fragment / shop rooms, the Site of Lace.
- Every room gets at least the floor's minimum number of pieces (no empty rooms). Nothing added has a collider, and it
  uses its own random numbers (seeded from the floor's seed), so play and the run's randomness are unchanged.
- Readability: no prop uses red, orange, bright green or the level's enemy hue (see the rules below).

| Floor | Room set | Landmark room |
| --- | --- | --- |
| 1-1 streets | neon signs (RAMEN, HOTEL, OPEN, 24H) with small lights, vending rows, food stalls, parked cars along walls; cars, vans, crates over obstacles; puddles with neon reflections | start: the neon bar (BAR sign, counter, stools, booths, jukebox) |
| 1-2 Konbini Plaza | subtle marble checker, front desks, elevator banks with a floor number, lounges; pulsing red alarm lamps in combat rooms | exit: the penthouse suite with the chip case |
| 1-3 Arasnacka Tower | glass panels, company sign, scanners, turnstiles, security desks, barriers over obstacles | boss: the rooftop helipad (H, ring, edge lights) |
| 2-1 Limpgrave | a grass field: broken arches, ruins, trees, campfire camps (two tents, a pack, a fire with logs and a flame, stumps) against a wall; boulders and ruin blocks over obstacles | start: the Site of Lace (a soft pulsing ring, arch, pillars, a camp in the corner) |
| 2-2 Stormfail Castle | stone floor, ramparts (battlements and torches), banners, barrels, crates, rubble | landing: the sealed front gate (towers, arch, portcullis, a glowing gold seal) and the side-path sign |
| 2-3 Godrick | statues with glued-on arms, bead strings, candelabras, banners | boss: the throne hall, turned to face the door you come in by: throne and crown on a wide dais at the far end, carpet and floor rings, four braziers with warm light pools, twenty big statues with glued arms along both walls |
| 3-1 Data Lake | off-white water with dark ripples, words floating in their own ripples along the walls (S12, lighter), floating files, deep water over obstacles | the room with 4472's note 7 (ripples, an office chair, a cup) |
| 3-2 Training Set | stitched floors with glitch seams; chunks of Cyberjunk (neon wall, BAR sign, vending machine) next to castle brick | exit: a wall of archived title screens, titles spelled out (CYBERJUNK 2177, ELDEN NECKLACE, SPACE ROCKS II, KART QUEST 64) |
| 3-3 ASSIST | a plain white floor and dark walls, almost nothing else | none |

Look pass 3: anything that looks solid (cars, stalls, desks, safes, vending machines, statues) stands against a wall or
in a corner; only floor-level pieces (puddles, rugs, cracks, pebbles) go in the open. `RoomDressing.SolidInOpen`
counts any that end up three or more cells from every wall (the smoke test wants none).

## Motion and characters (look pass 3)

- **Characters** (`CharacterLook`, added by `ArtApplier`): walk frames made at runtime from the Kenney cell
  (`WalkFrames`: left foot up, right foot up, a one-pixel idle breath), stepped by distance walked; enemies face where
  they walk (the player faces his aim); a soft shadow under the feet (under the telegraphs); enemies drop in through a
  short beam with a ring on the floor.
- **Bosses** (`BossPresence`): Adam Smashed drawn 1.3x (collider unchanged) with a glow of his own shape and a light,
  and at "Firmware update" a spinning cyan gear implant bolted to his temple; Godrick with a warm glow and, in phase
  2, a dragon head glued onto his arm; ASSIST with a slow pulse, a soft dark aura, and glitch flickers (sideways jumps,
  cyan / magenta slices) that come more often as its HP drops.
- **Idle motion** (`IdleMotion`): fires flicker with their light (campfires, braziers, torches, candelabras), neon
  letters stutter, the Site of Lace pulses, the Data Lake's words bob and soft rings spread and fade, ground messages
  and the apartment's things breathe a soft glow, 4472's notes and the fridge drawing sway.
- **Rewards**: fragments, the Noonveil pickup and the upgrade cards pop in (`PopIn`); credits fly in as coins with a
  "+N" in the sheet's digits and a chime, upgrades and fragments burst into sparkles (`RewardEffects`).

## Atmosphere (S8)

Each floor has `Data/Art/Atmosphere/Atmosphere_L{level}-{floor}` (`FloorAtmosphereData`, create-only via
`FloorAtmosphereBuilder`), played by `Atmosphere` (object "Atmosphere" in each level scene; runs after the camera
moves). Sprite particles live in a box around the camera and wrap (paused with the game); backdrops are parallax rows
drawn behind the rooms, and each room gets a backing in the void colour so they never show through the floor tiles'
gaps.

| Floor | Particles | Other | Backdrop |
| --- | --- | --- | --- |
| 1-1 / 1-2 / 1-3 | rain (150 / 60 indoors / 190 on the roof) | the dressing's neon lights cut out now and then | the data-center skyline with amber lights, two layers |
| 2-1 / 2-2 / 2-3 | embers and falling leaves (leaves fewer, embers more, floor by floor) | | the golden tree far back, partly behind the hills: a dark trunk and branches, a canopy of round crowns with a lit gold edge, over a line of far hills and a forest line |
| 3-1 Data Lake | whole words drifting slowly in the void around the rooms and along their walls; at most 3 near his path inside a room, lighter (S12: `Outside Rooms`, `Edge Band`, `Max In Room`) | soft rings spreading and fading (two at a time) in the room on screen | the white void (faint frames) |
| 3-2 Training Set | copied rain, embers and letters | dressing sprites glitch (jump, flip, cyan / gold) | a pale copied skyline and golden tree |
| 3-3 ASSIST | a few pale letters | | the white void |

## Game feel (S8)

| Effect | Where | Notes |
| --- | --- | --- |
| Hit flash | `DamageFlash` on the player, enemies and bosses | `FeelEffects` adds one at runtime to anything hit that has none |
| Hit spark | `FeelEffects` (`Data/Art/Feel.asset`) | 3 pale chunks on every enemy hit |
| Death burst | `FeelEffects` | chunks in the enemy's colour + a white ring; bosses 4x |
| Muzzle flash | `FeelEffects` | a starburst at `PlayerWeapon.Muzzle` on every shot (`PlayerWeapon.Fired`) |
| Dash trail | `FeelEffects` | green afterimages of the player's sprites while dashing |
| Camera | `CameraFollow` | smooth follow (0.12 s), aim lead 15%, movement lead 0.12 s of velocity (max 1.2 units, eased) |
| Screen shake | `ScreenShake` | Perlin wobble (no `UnityEngine.Random`, so gameplay randomness is untouched), squared falloff; tuned per event |
| Scene fades | `SceneFader` (made at startup, kept across scenes) | every scene fades in from black (0.35 s); `SceneFlow.Load` fades out first (0.18 s) and unpauses right before loading |

Effects use the unlit material (bright under any level light) and one pool. All tunables are on the Feel asset, the
camera components (written by the scene builder) or `SceneFader`'s fields.

## Story scenes and UI (S8)

- **Story places** (Opening, Workplace, Hub, Ending, Epilogue) get a look like the levels (`LevelLook_{place}`: global
  light, post-processing), their own point lights placed by `MetaSceneBuilder` (the office's window light and monitor
  glow, the apartment's orange window glow and screens, the data centers' orange glow on the walk-out, the badge
  reader's red in the lobby, morning light in the epilogue) and slow motes (`Atmosphere_{place}`: office dust, warm
  dust at home, ash on the walk-out, sunlit dust in the epilogue).
- **The Opening (S19)**: his corner of the apartment at 11:48 PM, seen from behind his chair, in the Hub's style
  (`MetaSceneBuilder.OpeningRoom`: Kenney cells, the Hub's brick wall and orange haze). A curtained window with the
  shared skyline, the desk with the monitor showing code (him a silhouette against it), a desk lamp and a floor lamp,
  a bookshelf, a poster, the bed's end and a wall clock at 11:48. Lit by the window glow, the monitor and the two
  lamps under `LevelLook_Opening` (unchanged); warm motes (`Atmosphere_Opening`); the night overlay is now light (0.15).
- **Dialogue box colours per speaker**: `Data/UI/SpeakerStyles.asset` (`SpeakerStyleData`, create-only via
  `SpeakerStyleBuilder`): box, side stripe and name colour. Daniel (4471) green, ASSIST violet, system text terminal
  green, 4472's notes and note.txt paper/amber, Cyberjunk voices cyan/pink, Elden voices stone/gold, the players'
  messages ("left by ...") warm orange. Unlisted speakers keep the theme's colours.
- **One skyline** (look pass 2): `Data/Art/Skyline.asset` (`SkylineData`, made by `SkylineBuilder`) is the city for the
  title, the opening's window, the ending's walk-out and the apartment window: varied building widths and heights,
  near-black silhouettes, sparse lit windows that blink, a soft orange gradient glow behind them. `SkylineLayout` lays
  it out; `TitleSkyline` draws it in the UI, `WorldSkyline` in the world (scaled from reference pixels, clipped to its
  window, unlit).
- **Apartment** (look pass 2): one warm plank colour with seams and staggered joints instead of a repeating tile, a rug,
  a floor lamp with a warm light by the bed, a desk lamp, a small light on every thing he can use.
- **Title screen**: `TitleSkyline` (UI) behind the menu: a low data-center skyline of near-black block silhouettes in
  two drifting layers (stepped tops, a few antennas), a few small lit windows that blink, a soft orange glow along the
  horizon, rain, and a short glitch on the title every few seconds. Everything is drawn behind the menu: the buildings
  stay under the lowest button (smoke-checked), the rain never crosses the title / menu column (**Rain Clear Zone**,
  faded over **Rain Soft Edge**), and a dark band at the bottom keeps the hint text readable.

## Readability rules

| Rule | How |
| --- | --- |
| The player is the brightest, most saturated thing on screen | Neon green (`player.body`), the same in every level. Every other tint is less saturated or darker. A dark 1 px outline (`SpriteOutline`, colour `outline`) is drawn around the player, enemies and bosses, so they also read on the Core's white floor. |
| Every enemy telegraph uses the same red | `telegraph` is written into every enemy's and boss's Telegraph Color and the WaveSpawner's spawn warnings. The smoke test checks that all live enemies share one colour. Nothing else on screen uses that red. |
| Enemies use a hue the walls don't | Each level has one enemy hue family that its walls and floor never use: magenta/pink in Cyberjunk (cyan walls), spectral blue in Elden Necklace (gold-gray walls, gray and moss floor), dark violet in the Core (gray-blue walls). Roles differ by sprite and lightness. Bosses and turrets too. Never red (telegraphs), orange (enemy shots) or green (the player). |
| Every projectile is outlined | A dark 1 px outline on every projectile, player and enemy (`SpriteOutline` with World Pixels on, so it stays one world pixel on tiny scaled sprites). S12: in the Core, enemy bullets get a solid near-black 2 px ring all the way round (`LevelLook_L3`'s Enemy Shot Outline; `LevelLighting` restyles every enemy shot as it launches). |
| Player and enemy projectiles use different colours | Player: pale lime (`player.bullet`, `player.wave`), darker green on the Core's white floor (`l3.player.bullet`, `l3.player.wave`, picked per level at runtime by `PlaceTint`). Enemies: orange (`enemy.bullet` and every other enemy projectile, including ASSIST's copies of your bullets, which keep your bullet's shape). |
| Pickups and fragments glow and bob | `GlowBob`: a bigger, translucent copy of the sprite behind it that pulses, plus a bob (weapon pickups already bob through `WeaponPickup`). Reward gold in every level. The fragment floats in the middle of each fragment room and goes away once a fragment is taken there or the player has left. |

## Palettes

| Place | Background (shows through the floor pattern) | Floor | Walls | Accent | Enemies |
| --- | --- | --- | --- | --- | --- |
| Level 1, Cyberjunk 2177 | near-black | metal grate, dim magenta | framed panels, cyan | locked bars bright cyan | neon magenta and pink |
| Level 2, Elden Necklace | dark gray | gray cobblestones | stone bricks, gray with a gold cast | moss patches (mossy green cobbles); locked bars muted gold | spectral blue |
| Level 3, the Core | pale gray | white slabs | solid pale gray blocks | pale cold-blue circuit chips; locked bars cold blue | dark violet (reads on the white floor) |
| Hub | hazy brown-gray | floorboards | dark bricks | orange glow through the window, orange haze | |

The floor sprites are white on transparent, so the camera background is the floor's base colour (and the void between
rooms).

## Mapping

Cells are `column, row` of `monochrome-transparent_packed.png`, counted from 0 at the top-left; the sprite is
`kenney_cCC_rRR`. Tints are RGB 0-1. "Placeholder" means a placeholder shape is kept on purpose (reason in the note).

### Every level

| Key | Used for | Cell | Tint |
| --- | --- | --- | --- |
| `player.body` | Player (and "Him" in the Hub, Opening and Ending): plain human | 25, 0 | 0.25, 1, 0.4 |
| `player.gun` | Tint of the held weapon on the aim pivot (`AimFlip` keeps it upright; `HeldWeaponView` swaps the sprite with the weapon) | 37, 9 | 0.8, 1, 0.85 |
| `weapon.debugger.held` | Debugger in hand: pistol (flipped to point right). Written to the weapon's Held Sprite | 37, 9 | sprite only |
| `weapon.knives.held` | Mantis Butter Knives in hand: knife | 35, 6 | sprite only |
| `weapon.noonveil.held` | Noonveil in hand: sword | 36, 9 | sprite only |
| `player.bullet` | Debugger bullets: bullet | 42, 2 | 0.7, 1, 0.45 |
| `player.wave` | Noonveil's Noonlight wave: placeholder crescent (the pack's crescents are diagonal, projectiles turn to face +X) | placeholder Slash | 0.75, 1, 0.6 |
| `outline` | Outline of the player, enemies, bosses | colour only | 0.03, 0.03, 0.05, a 0.85 |
| `telegraph` | Every enemy telegraph and spawn warning | colour only | 1, 0.12, 0.12, a 0.55 |
| `enemy.bullet` | Level 1 enemy bullets, Adam Smashed, turrets: orb | 43, 12 | 1, 0.55, 0.12 |
| `pickup.noonveil` | Noonveil pickup (Level 2 start room): sword | 36, 9 | 1, 0.9, 0.45 |
| `pickup.ring` | Ring under weapon pickups | 39, 13 | 1, 0.9, 0.45, a 0.5 |
| `pickup.glow` | Pickup halo | colour only | 1, 0.9, 0.45, a 0.5 |
| `fragment` | Fragment in fragment rooms: gem | 32, 10 | 1, 0.9, 0.45 |
| `fragment.glow` | Fragment halo | colour only | 1, 0.9, 0.45, a 0.55 |
| `door.icon.combat` | Door icon, combat room behind: crossed swords (off-white: orange is only for enemy shots) | 30, 11 | 0.92, 0.9, 0.85 |
| `door.icon.fragment` | Door icon, fragment room behind: gem | 32, 10 | 1, 0.9, 0.45 |
| `door.icon.boss` | Door icon, boss room behind: skull | 34, 12 | 0.85, 0.4, 1 |
| `door.icon.exit` | Door icon, exit room behind: stairs | 2, 6 | mint |
| `door.icon.shop` | Door icon, shop room behind: dollar sign | 35, 16 | gold |
| `door.icon.elite` | Door icon, elite combat room behind: crown | 43, 2 | gold (`DoorIcons.Elite Color`) |
| `shop.kiosk` | The shop's counter in shop rooms: coin stack | 40, 4 | gold |
| `floor.exit` / `floor.exit.glow` | The exit to the next floor (exit rooms): stairs, with a glow | 2, 6 | mint |
| `story.message` / `story.message.glow` | A message an old player left on the ground (Elden Necklace): scroll | 33, 15 | 1, 0.68, 0.3 |
| `story.note` / `story.note.glow` | One of Employee 4472's notes: folded receipt. In the game the `NoteSpawner`'s Look settings override this: vivid cyan (0.35, 0.95, 1), 1.35x size, a soft breathing glow 3.2 units wide (`NoteBeacon`), so it doesn't pass for a message | 34, 15 | 0.75, 0.95, 1 |
| `elite.marker` | Gold ring around elites | 39, 13 | 1, 0.82, 0.2 |
| `fx.blast` | Explosion and boss impact flash (colour comes from the attack) | 27, 12 | white |

Kept as placeholder shapes on purpose: telegraph lines and circles (clean red geometry reads best), boss health bars,
tank shield bars (tinted per level), the melee slash, ASSIST's partition walls (tinted `l3.boss.partition`), the Hub's
window glow and haze.

### Level 1: Cyberjunk 2177

| Key | Used for | Cell | Tint |
| --- | --- | --- | --- |
| `l1.void` | Background | colour only | 0.04, 0.03, 0.07 |
| `l1.floor` | Floor tile (`Art/Tiles/Floor`): metal grate | 19, 12 | 0.13, 0.06, 0.17 |
| `l1.wall` | Wall tile (`Art/Tiles/Wall`) and sealed doorways: framed panel | 5, 13 | 0.16, 0.5, 0.58 |
| `l1.locked` | Locked doors: bars (bright cyan: magenta is the enemies' hue) | 16, 5 | 0.45, 0.92, 1 |
| `l1.enemy.melee` | Junk Drone: boxy robot | 30, 6 | 0.92, 0.45, 0.82 |
| `l1.enemy.ranged` | Arasucka Security: masked guard | 28, 1 | 0.86, 0.3, 0.72 |
| `l1.enemy.ranged.weapon` | Arasucka's and the turret's gun: pistol (flipped) | 37, 9 | 0.98, 0.62, 0.88 |
| `l1.enemy.rusher` | Mild-strom Brawler: big brawler | 25, 9 | 0.95, 0.32, 0.58 |
| `l1.enemy.tank` | MinTac Officer: helmeted officer | 26, 4 | 0.72, 0.3, 0.88 |
| `l1.enemy.tank.shield` | MinTac's shield bar | colour only | 1, 0.75, 0.95 |
| `l1.enemy.summoner` | Netstroller: helmet with antenna | 31, 1 | 0.95, 0.55, 0.92 |
| `l1.enemy.minion` | Pop-up Ad: "!" pop-up | 36, 13 | 1, 0.78, 0.95 |
| `l1.enemy.minion.ranged` | Pop-up Banner (ranged minion): long banner bar | 24, 15 | 1, 0.7, 0.9 |
| `l1.enemy.exploder` | Flatbread: flat loaf | 34, 19 | 0.9, 0.48, 0.66 |
| `l1.boss` | Adam Smashed: hulking hooded heavy | 24, 9 | 0.88, 0.32, 0.72 |
| `l1.boss.turret` | Adam's turret: small sentry robot | 28, 9 | 0.8, 0.42, 0.86 |

### Level 2: Elden Necklace

| Key | Used for | Cell | Tint |
| --- | --- | --- | --- |
| `l2.void` | Background | colour only | 0.12, 0.12, 0.11 |
| `l2.floor` | Floor tile (`L2_Stone`): cobblestones | 4, 0 | 0.34, 0.34, 0.32 |
| `l2.accent` | Moss patches (`L2_Moss`): same cobbles | 4, 0 | 0.27, 0.39, 0.2 |
| `l2.wall` | Wall tile (`L2_Wall`) and sealed doorways: stone bricks | 10, 17 | 0.58, 0.56, 0.48 |
| `l2.locked` | Locked doors: bars | 16, 5 | 0.8, 0.66, 0.3 |
| `l2.enemy.rusher` | Rotten Stray: dog | 31, 7 | 0.45, 0.6, 0.92 |
| `l2.enemy.ranged` | Lord-Sworn-At Archer: skeleton | 29, 6 | 0.72, 0.82, 1 |
| `l2.enemy.ranged.weapon` | Archer's aim: arrow pointer | 29, 20 | 0.62, 0.74, 1 |
| `l2.enemy.tank` | Crucible Night-Shift Knight: knight | 27, 3 | 0.42, 0.52, 0.88 |
| `l2.enemy.tank.shield` | Knight's shield bar | colour only | 0.75, 0.85, 1 |
| `l2.enemy.summoner` | Spirit Mailer Snail: snail | 31, 8 | 0.55, 0.75, 0.98 |
| `l2.enemy.minion` | Spirit Letter: ghost | 27, 8 | 0.82, 0.9, 1 |
| `l2.enemy.minion.ranged` | Spirit Postcard (ranged minion): parchment | 32, 15 | 0.78, 0.86, 1 |
| `l2.enemy.exploder` | Leaky Jar: flask | 40, 11 | 0.5, 0.66, 1 |
| `l2.arrow` | Archer's arrows | 29, 21 | 1, 0.55, 0.12 |
| `l2.boss` | Godrick the Glued: ogre | 30, 8 | 0.55, 0.62, 0.95 |
| `l2.boss.limb.1`-`4` | Godrick's glued-on limbs: glove, other glove, greaves, boots | 41, 0 / 42, 0 / 39, 0 / 40, 1 | blues: 0.45, 0.55, 0.85 / 0.62, 0.72, 0.98 / 0.5, 0.58, 0.8 / 0.68, 0.78, 1 |
| `l2.boss.necklace` | Godrick's orbiting necklaces | 43, 7 | 1, 0.85, 0.35 |
| `l2.boss.bullet` | Necklace bullets: ring | 43, 6 | 1, 0.55, 0.12 |
| `l2.boss.fire` | Fire breath: burst | 27, 11 | 1, 0.55, 0.12 |

### Level 3: the Core

| Key | Used for | Cell | Tint |
| --- | --- | --- | --- |
| `l3.void` | Background | colour only | 0.7, 0.73, 0.78 |
| `l3.floor` | Floor tile (`L3_Floor`): white slabs (mostly solid) | 11, 1 | 0.93, 0.94, 0.96 |
| `l3.accent` | Circuit tile (`L3_Circuit`): chip, pale so it doesn't compete with the blue enemies | 13, 15 | 0.7, 0.79, 0.97 |
| `l3.wall` | Wall tile (`L3_Wall`) and sealed doorways: solid block | 11, 1 | 0.62, 0.66, 0.72 |
| `l3.locked` | Locked doors: bars | 16, 5 | 0.3, 0.5, 0.95 |
| `l3.enemy.rusher` | Autocomplete: mouse cursor | 35, 10 | 0.48, 0.22, 0.68 |
| `l3.enemy.ranged` | Suggestion Bot: robot | 27, 9 | 0.4, 0.2, 0.52 |
| `l3.enemy.ranged.weapon` | Suggestion Bot's aim: arrow pointer | 29, 20 | 0.65, 0.36, 0.85 |
| `l3.enemy.tank` | Firewall: grille-faced robot | 26, 3 | 0.32, 0.14, 0.42 |
| `l3.enemy.tank.shield` | Firewall's shield bar | colour only | 0.6, 0.32, 0.78 |
| `l3.enemy.summoner` | Content Farm: cow | 29, 7 | 0.44, 0.24, 0.58 |
| `l3.enemy.minion` | Listicle: list | 33, 15 | 0.58, 0.36, 0.75 |
| `l3.enemy.minion.ranged` | Clickbait (ranged minion): warning sign | 35, 21 | 0.62, 0.4, 0.8 |
| `l3.enemy.exploder` | Fork Bomb: bomb | 45, 9 | 0.28, 0.12, 0.34 |
| `l3.bullet` | Suggestion Bot's shots: ring | 39, 13 | 1, 0.55, 0.12 |
| `l3.boss` | ASSIST: smiling face (was the chat-bubble icon, whose thick square frame read as a dark box once tinted near-black) | 35, 14 | 0.15, 0.08, 0.2 |
| `l3.boss.eye` | ASSIST's status light (above the bubble) | 27, 20 | 0.9, 0.5, 1 |
| `l3.boss.bullet` | ASSIST's bullets: orb | 43, 12 | 1, 0.55, 0.12 |
| `l3.boss.copied` | ASSIST's copies of your bullets: your bullet's shape, enemy colour | 42, 2 | 1, 0.55, 0.12 |
| `l3.player.bullet` | Your Debugger bullets on the Core (darker so they read on white) | colour only | 0.1, 0.5, 0.16 |
| `l3.player.wave` | Noonveil's wave on the Core | colour only | 0.12, 0.55, 0.22, a 0.9 |
| `l3.boss.partition` | ASSIST's partition walls | colour only | 0.3, 0.5, 0.95 |

### Area rosters (stretch #5)

The new enemies of each area (`docs/enemies.md`). The Night-Shift Knight keeps `l2.enemy.tank`; Pop-up Ad, Junk Drone,
MinTac Officer and Leaky Jar keep their keys.

| Key | Used for | Cell | Tint |
| --- | --- | --- | --- |
| `l1.enemy.punk` | Booster Gang Punk: spiky-haired punk, arms up | 27, 2 | 1, 0.38, 0.62 |
| `l1.enemy.secdrone` | Corpo Sec Drone: camera-eye bot (aims with `l1.enemy.ranged.weapon`) | 47, 0 | 0.88, 0.5, 0.98 |
| `l2.enemy.soldier` / `.shield` | Smudged Soldier: helmeted foot soldier, pale shield bar | 25, 3 | 0.6, 0.68, 0.85 |
| `l2.enemy.jellyfish` | Spirit Jellyfish | 25, 8 | 0.7, 0.82, 1 |
| `l3.enemy.autocomplete` | Autocomplete: mouse cursor | 35, 10 | 0.4, 0.22, 0.66 |
| `l3.enemy.filter` / `.shield` | Content Filter: shield with a face | 37, 3 | 0.34, 0.14, 0.44 |
| `l3.enemy.hallucination` | Hallucination: the Cyberjunk punk in Core purple (it flickers) | 27, 2 | 0.62, 0.45, 0.85 |
| `l3.enemy.captcha` | CAPTCHA Turret: checkbox | 39, 15 | 0.42, 0.2, 0.55 |

### Hub

| Key | Used for | Cell | Tint |
| --- | --- | --- | --- |
| `hub.void` | Background | colour only | 0.3, 0.27, 0.25 |
| `hub.floor` | Floor (tiled): floorboards | 13, 16 | 0.47, 0.4, 0.35 |
| `hub.wall` | Walls (tiled): bricks | 10, 17 | 0.2, 0.17, 0.15 |
| `hub.window` | Window frames along the top wall (tiled; the glow shows through) | 17, 7 | 0.16, 0.12, 0.1 |
| `hub.glow` | Orange glow of the data centers | colour only | 1, 0.55, 0.18 |
| `hub.skyline` | Data-center silhouettes | 3, 21 | 0.1, 0.08, 0.08 |
| `hub.haze` | Orange haze over the room | colour only | 1, 0.55, 0.2, a 0.07 |
| `hub.desk` | Desk (starts a run) | 16, 10 | 0.55, 0.4, 0.28 |
| `hub.monitor` | Monitor on the desk | 17, 10 | 0.45, 0.65, 0.95 |
| `hub.terminal` | Terminal (permanent upgrades) | 11, 6 | 0.35, 0.7, 0.55 |
| `hub.bed` | Bed | 5, 8 | 0.6, 0.52, 0.55 |

## Swapping in other art

1. Import the art (e.g. Santiago's packs from PR #75 once merged) and slice it.
2. Select `Data/Art/ArtLibrary.asset`, find the key, drag the new sprite in. For a full-colour sprite set the tint to
   white; tick Flip X if it's drawn facing left.
3. Run **Tools > Art > Apply Art Library** (or Build Playable Scenes) and commit the library and the prefabs it changed.

Sizes stay as the builders set them (an enemy's Body is about one unit), so a sprite that is 16 px tall at 16 PPU
fills the same space. Upright character art: ranged enemies already turn only their "Aim" pivot, rushers don't turn
(`Turn To Lunge` off). Tools > Art > Reset Art Library to Defaults puts the Kenney defaults back (only the library and looks).

### What PR #75 has, role by role

PR #75 (`3-art-direction`) wasn't merged when this was done, so everything above is Kenney. When it is, these are the
candidates (all under `Assets/ThirdParty/` on that branch):

| Key(s) | PR #75 candidate | Notes |
| --- | --- | --- |
| `l1.enemy.ranged`, `l1.boss.turret` | `Cyberjunk/SteamRobots/Characters/PistolRobot-Sheet.png` | animated sheet: pick one frame; redistribution not yet confirmed (his CREDITS.md) |
| `l1.enemy.exploder` | `Cyberjunk/SteamRobots/Characters/ExplodingRobot-Sheet.png` or `EnemyDrone/mine_drone_idle.png` | 0.9, 0.48, 0.66 |
| `l1.enemy.melee`, `l1.enemy.summoner` | `Cyberjunk/EnemyDrone/elec_drone_idle.png` | same licence note |
| `l1.enemy.ranged.weapon`, `player.gun` | `Cyberjunk/SteamRobots/Weapons/Pistol-Sheet.png` | same licence note |
| `l1.floor`, `l1.wall` | `Cyberjunk/NeoZero/Envierment/neo_zero_tileset_03.png` | 16 x 16 tiles; same licence note |
| `player.body` | `Cyberjunk/NeoZero/Characters/neo_zero_char_01.png` | 32 x 32 frames: half-size at 16 PPU unless re-imported at 32 PPU |
| `l2.floor`, `l2.accent`, `l2.wall` | `EldenNecklace/DungeonTileset2/Environment/atlas_floor-16x16.png`, `atlas_walls_low-16x16.png` | CC0 |
| `l2.enemy.*`, `l2.boss` | `EldenNecklace/DungeonTileset2/Characters/*_idle_anim_f0.png` (e.g. `skelet` for the archer, `knight_m` for the knight, `slug` for the snail, `ogre` or `big_demon` for Godrick) | CC0, full colour: set tints to white |
| `l2.enemy.ranged.weapon`, `pickup.noonveil` | `EldenNecklace/DungeonTileset2/Weapons/` | CC0 |
| bosses (`l1.boss`, `l2.boss`, `l3.boss`) | none: his boss designs aren't in the PR yet | |
| Level 3 (Core) and Hub | none | |

## Credits

Kenney 1-Bit Pack (Kenney, CC0, [kenney.nl](https://kenney.nl/assets/1-bit-pack)) is credited in the README and in the
game's credits roll (`credits` in `docs/story.md`).
