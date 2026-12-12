# Playtest scenes

All scenes (Title and the three levels) are **generated**. Don't edit them by hand: run **Tools > Playtest > Build Playable Scenes** again
after changing a builder, a data asset or the UI theme. (`Scripts/Tools/Editor/PlaytestSceneBuilder.cs`)

## What the menu item does

1. **Assets** (each builder is also its own menu item; all are safe to run again and keep GUIDs):

   | Step | Menu item | Output |
   | --- | --- | --- |
   | Placeholder shapes | Tools > Art > Generate Placeholder Sprites | `Art/Placeholders/*.png` |
   | Kenney pack + art library | Tools > Art > Import Kenney 1-Bit Pack, Tools > Art > Create Art Library | pack import settings and slicing, `Data/Art/ArtLibrary.asset` (see `docs/art.md`) |
   | Bullet colour | Tools > Art > Apply Placeholder Colors | `Prefabs/Projectile_Debugger.prefab` |
   | Weapons | Tools > Playtest > Create Weapon Assets | `Data/Weapon_Debugger`, `Data/Weapon_MantisButterKnives` |
   | Player | Tools > Playtest > Build Player Prefab | `Prefabs/Player_Playtest.prefab` (variant of `Player.prefab`) |
   | Rooms | Tools > Dungeon > Generate Level 1 Rooms | `Prefabs/Dungeon/Level1/Room_L1_*.prefab` (8) |
   | Floors | Tools > Dungeon > Create Floor Data (Levels 1-3) | the level assets `Data/Floors/Floor_L1_Cyberjunk`, `Floor_L2_EldenNecklace`, `Floor_L3_Core`, and the 9 floors `Floor_L<level>_<floor>_<Name>` (chained through Next Floor; made last, after the story and music) |
   | Enemies | Tools > Playtest > Create Enemy Assets | `Data/Enemies/*`, `Prefabs/Enemies/*` |
   | Enemy mixes (#35) | Tools > Playtest > Create Enemy Mixes (Levels 1-3) | `Data/Enemies/Mix/EnemyMix_L1..L3` (each level's WaveSpawner Mix) |
   | Boss | Tools > Playtest > Create Boss Assets | `Boss_AdamSmashed`, `Enemy_AdamTurret` |
   | Upgrades | Tools > Upgrades > Create Upgrades | `Data/Upgrades/Upgrade_*.asset` (23) |
   | UI theme | (created on first use) | `Data/UI/UiTheme.asset` |

   Each floor asset is then filled in: rooms, enemy pool, boss prefab, tech and fragment upgrades.
   Then **Tools > Art > Apply Art Library** puts the library's sprites and tints on the tiles, rooms, player, enemies,
   bosses, projectiles and pickups (looks only; see `docs/art.md`).

2. **`Scenes/Title.unity`**: Main Camera, `EventSystem` (Input System UI module), `AudioManager` (music),
   `TitleMenu` canvas (`TitleScreen`).

3. **`Scenes/Level1_Cyberjunk.unity`, `Level2_EldenNecklace.unity`, `Level3_Core.unity`** (same objects, each
   pointing at its own FloorData):

   | Object | Components | Job |
   | --- | --- | --- |
   | Player_Playtest | prefab variant | movement, dash, aim, weapons, melee, specials, health + hit feedback |
   | Main Camera | Camera (ortho 8.5), `CameraFollow`, `CameraRoomSnap`, `ScreenShake`, AudioListener | follows the player, snaps on room change |
   | Global Light 2D | `Light2D` (Global) | the URP 2D renderer needs a light |
   | Dungeon | `FloorGenerator` (Floor_L1_Cyberjunk), `FloorDebugKeys` | builds the floor in Awake; F10 jumps to the boss (Editor only) |
   | WaveSpawner | `WaveSpawner` | spawns waves on `RoomEntered`, raises `RoomCleared` |
   | RoomDebug | `RoomDebugClear` | F9 clears the current room (Editor only) |
   | RunManager | `RunManager` | run start (Level 1 only), stats, death, next level after a boss, win after the Level 3 boss |
   | HitStop | `HitStop` | short freeze on hits |
   | AudioManager | `AudioManager`, `UiClickSounds` | Kenney SFX from `Data/Audio/SoundBank`, the floor's music (docs/audio.md) |
   | UpgradeManager | `UpgradeManager` | upgrade offers (#19 API) |
   | EventSystem | Input System UI module | menu input |
   | HUD | `HudController` | HP, dash, ammo, weapon (and the weapons carried), level |
   | UpgradeScreen | `UpgradeScreen` | pick-1-of-3 after combat rooms (pauses); fewer cards or a heal when the pool runs out |
   | BuildScreen | `BuildScreen` + `BuildPanel` | Tab: weapons, upgrades, stats (pauses) |
   | LeetGrind | `ProblemCatalog` | the coding problems in `Data/LeetGrind` (also in Title) |
   | JavaEditor | `JavaEditorScreen` | the Java editor (pauses); F8 opens Three Sum (Editor only) |
   | DialogueBox | `DialogueRunner` | conversations from `DialogueData` (pauses); F7 plays the placeholder (Editor only) |
   | RunEndScreen | `RunEndScreen` | death / win screen |

   Nothing references anything else by name: systems talk through `GameEvents`. The only scene references are the
   ones set by the builder (camera → player, upgrade screen → upgrade manager, generator/spawner → floor data).

4. **`Scenes/Opening.unity`** (night at the desk, the Java editor, the branch lines) and **`Scenes/Hub.unity`** (his
   apartment: desk, terminal shop), built by `MetaSceneBuilder`. Every level scene also gets a `CreditsAwarder` and
   the RunManager's `Progression` asset. Lines come from `docs/story.md` (imported first). See `docs/meta.md`.

5. **Build settings** (File > Build Profiles): `Title` (0) → `Opening` (1) → `Hub` (2) → `Ending` (3) →
   `Level1_Cyberjunk` (4) → `Level2_EldenNecklace` (5) → `Level3_Core` (6).

## One run, three levels, nine floors

- Each level is three floors sharing its scene (docs/rooms.md, "Floors: three per level"). Taking a room floor's exit
  (`FloorExit` â†’ `GameEvents.FloorExitReached`) raises `FloorCompleted`; the RunManager waits `Next Floor Delay` (1.2 s)
  and the floor's outro beat, then loads the scene again on the next floor (`RunStats.Floor`), HP carried without a heal.
- Beating a boss raises `FloorCompleted`. If the floor has a **Next Floor**, the RunManager turns the controls off
  (and makes the player invincible), waits `Next Level Delay` (2.5 s) and the boss floor's outro beat, then loads the
  next floor's `Scene Name`.
  The last floor (no Next Floor) ends the run as a win instead (after its outro beat).
- What carries over (`RunStats.Current`, which survives scene loads): every upgrade (re-applied when the new player
  spawns), the run's stats and suspicion, the weapons carried (pickups too), and HP: the fraction you had, plus
  `Heal Between Levels` (35% of max HP).
- Only Level 1's RunManager has `Start New Run` ticked. Restart on the death screen loads Level 1 (a fresh run) from
  any level.
- Playing `Level2_EldenNecklace` or `Level3_Core` directly in the Editor works too: it starts with no upgrades.
- Set `End Run After Level` on a RunManager (e.g. 1) to win after that level's boss.

## Building the game

- **Tools > Playtest > Build Windows** → `Builds/Windows/Unprompted.exe` (`Builds/` is git-ignored).
- To build somewhere else (e.g. to keep the playtest build in `Builds/` untouched), add `-buildOutput <folder>` to the
  command line below.
- Command line, from the project folder (builds the scenes too, exit code 0 = success):

  ```
  "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -projectPath . ^
      -executeMethod Game.Tools.EditorTools.PlaytestBuild.BuildFromCommandLine -logFile build.log
  ```

- **Unlock every level for testing**: start a build with `-unlockAll` (e.g. `Builds\Windows\Unprompted.exe -unlockAll`).
  The desk then offers Levels 1-3 (ignoring any configured level cap) without beating any boss; picking Level 2 or 3
  gives the usual free picks for the skipped levels. Only honoured in a player build started with the flag (never in the
  Editor), and the save is not changed (`Scripts/Meta/LaunchFlags.cs`).
- **Smoke test** of a build (no window; first the meta flow: title, new game with its confirm, all four opening
  branches, the Hub, a run that dies after earning credits, back to the Hub with them, buying a permanent upgrade; then
  from the desk it plays a whole run by itself: on each of the three levels a combat room and the upgrade screen on
  floor 1, the exit to floor 2 (same run, landing room, rooms counted on, HP without a heal), its exit to the boss floor
  (antechamber + boss room), the boss (phase 2, then dead) and the story beats between floors, then the level change, and
  the win after Level 3; checks the events; exit code 0 = all passed):

  ```
  Builds\Windows\Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log
  ```

  It also checks the ending and level select. Smoke test saves go to a `smoketest` subfolder.
  Look for `[Smoke] PASS` / `FAIL` lines in `smoke.log`. Without `-smoketest` the game plays normally.
  To look at the screens it opens, run it with a window and a screenshot folder instead:
  `Builds\Windows\Unprompted.exe -smoketest -smokeshots C:\Temp\shots -logFile smoke.log`.
  With `-smoketest` the game keeps running when its window is minimized or loses focus (`Application.runInBackground`,
  smoke run only); normal play still pauses in the background.
  Screenshots never catch a dialogue line mid-typing: the line is finished and held for the shot. Landmark shots
  (`landmark_L*`) put the player in the room for scale, colliders off, then put him back.

## Builders only create missing assets (tuning is safe)

Every Tools-menu builder (and Build Playable Scenes, and the command-line build) **only creates assets that don't
exist yet**. Data assets (`WeaponData`, `EnemyData`, `UpgradeData`, `FloorData`, `VitalsTimerData`), prefabs
(enemies, variants, bosses, rooms, player, projectiles) and tiles that already exist are **kept exactly as they are**,
so values tuned in the Inspector are never overwritten. The Console lists the assets it kept
(`[EditorAssetUtil] Kept N existing asset(s) ...`). The scenes themselves are still rebuilt each time (they're
assembled from those assets), so tune things on the assets, not on scene objects.

To get the builders' default values back (or to pick up a change made in a builder, e.g. a new room spec, a new
default number or a new component on a builder-made prefab):

- **Tools > Playtest > Reset Assets to Defaults (overwrites tuning)**: asks first, then runs Build Playable Scenes
  with every existing builder-made asset overwritten in place (GUIDs and references kept). Git can bring back
  anything you lose.
- Command line: add `-resetAssets` to the `PlaytestBuild.BuildFromCommandLine` call.
- For a single asset: delete it and run the builder (or Build Playable Scenes) again.
- **Tools > Art > Apply Placeholder Colors** is an explicit reset of the Debugger bullet's colour (asks first).

The policy lives in `EditorAssetUtil` (`Set` and `SavePrefab` do nothing on an asset that existed before the run;
`MayWrite` guards the other writers; `ResetToDefaults` turns overwriting on for one run).

## Before you commit after a rebuild

A rebuild or a build of an unchanged project leaves `git status` clean (`BuildChurnGuard`):

- **Scenes are only saved when they really changed.** The builders make every scene from scratch, so Unity gives
  every object new internal IDs. After saving, the builder compares the new file with the old one, ignoring those IDs
  (`UnityYamlEquivalence`). If only the IDs differ, the old file is put back and the log says
  `[BuildChurnGuard] <scene>: unchanged`. A scene that really changed is saved (`: changed, saved.`); its diff still
  renumbers every ID, so review it through the builder change that caused it.
- **Settings are restored after a build.** A player build rewrites `Assets/Settings/UniversalRP.asset` (URP's
  shader-prefiltering flags) and `UniversalRenderPipelineGlobalSettings.asset` (its runtime settings list), and the
  Input System can leave its asset in Player Settings > Preloaded Assets. URP recomputes that data and the Input System
  re-adds its asset at the start of every build, so the build and Build Playable Scenes snapshot `Assets/Settings/*.asset`
  and the preloaded assets first and put them back afterwards (logged as `restored ...`). If anything else in
  `ProjectSettings/ProjectSettings.asset` changes, a warning says to check `git diff`.
- The build scene list is only written when it differs.
- Existing prefabs and data assets are not rewritten either. After **Reset Assets to Defaults** they are (with new
  IDs), so commit only the ones whose values really changed.

## Debug keys (Editor only)

- **F9**: clear the room you're in (doors open, upgrade screen if it's a combat room).
- **F10**: jump into the boss room.
- **F7**: play the placeholder dialogue.
- **F8**: open the Java editor on Three Sum.
- **Tools > LeetGrind > Java Runner Test**: run any Java with the bundled JDK (no Play mode needed).
- **Tools > Upgrades > Grant Upgrades (Play mode)**: grant any upgrade, max one or the whole pool, open the upgrade
  screen (see `docs/upgrades.md`).
