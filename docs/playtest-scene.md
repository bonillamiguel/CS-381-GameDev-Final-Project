# Playtest scenes

Both scenes are **generated**. Don't edit them by hand: run **Tools > Playtest > Build Playable Scenes** again
after changing a builder, a data asset or the UI theme. (`Scripts/Tools/Editor/PlaytestSceneBuilder.cs`)

## What the menu item does

1. **Assets** (each builder is also its own menu item; all are safe to run again and keep GUIDs):

   | Step | Menu item | Output |
   | --- | --- | --- |
   | Placeholder shapes | Tools > Art > Generate Placeholder Sprites | `Art/Placeholders/*.png` |
   | Bullet colour | Tools > Art > Apply Placeholder Colors | `Prefabs/Projectile_Debugger.prefab` |
   | Weapons | Tools > Playtest > Create Weapon Assets | `Data/Weapon_Debugger`, `Data/Weapon_MantisButterKnives` |
   | Player | Tools > Playtest > Build Player Prefab | `Prefabs/Player_Playtest.prefab` (variant of `Player.prefab`) |
   | Rooms | Tools > Dungeon > Generate Level 1 Rooms | `Prefabs/Dungeon/Level1/Room_L1_*.prefab` (8) |
   | Floor | Tools > Dungeon > Create Level 1 Floor Data | `Data/Floors/Floor_L1_Cyberjunk.asset` |
   | Enemies | Tools > Playtest > Create Enemy Assets | `Data/Enemies/*`, `Prefabs/Enemies/*` |
   | Boss | Tools > Playtest > Create Boss Assets | `Boss_AdamSmashed`, `Enemy_AdamTurret` |
   | Upgrades | Tools > Upgrades > Create Starter Upgrades | `Data/Upgrades/Upgrade_*.asset` (10) |
   | UI theme | (created on first use) | `Data/UI/UiTheme.asset` |

   The floor asset is then filled in: rooms, enemy pool, boss prefab, tech and fragment upgrades.

2. **`Scenes/Title.unity`**: Main Camera, `EventSystem` (Input System UI module), `AudioManager` (music),
   `TitleMenu` canvas (`TitleScreen`).

3. **`Scenes/Level1_Cyberjunk.unity`**:

   | Object | Components | Job |
   | --- | --- | --- |
   | Player_Playtest | prefab variant | movement, dash, aim, weapons, melee, specials, health + hit feedback |
   | Main Camera | Camera (ortho 8.5), `CameraFollow`, `CameraRoomSnap`, `ScreenShake`, AudioListener | follows the player, snaps on room change |
   | Global Light 2D | `Light2D` (Global) | the URP 2D renderer needs a light |
   | Dungeon | `FloorGenerator` (Floor_L1_Cyberjunk), `FloorDebugKeys` | builds the floor in Awake; F10 jumps to the boss (Editor only) |
   | WaveSpawner | `WaveSpawner` | spawns waves on `RoomEntered`, raises `RoomCleared` |
   | RoomDebug | `RoomDebugClear` | F9 clears the current room (Editor only) |
   | RunManager | `RunManager` | run start/stats, death, win after the Level 1 boss |
   | HitStop | `HitStop` | short freeze on hits |
   | AudioManager | `AudioManager` | placeholder SFX + music |
   | UpgradeManager | `UpgradeManager` | upgrade offers (#19 API) |
   | EventSystem | Input System UI module | menu input |
   | HUD | `HudController` | HP, dash, ammo, weapon, level |
   | UpgradeScreen | `UpgradeScreen` | pick-1-of-3 after combat rooms (pauses) |
   | RunEndScreen | `RunEndScreen` | death / win screen |

   Nothing references anything else by name: systems talk through `GameEvents`. The only scene references are the
   ones set by the builder (camera → player, upgrade screen → upgrade manager, generator/spawner → floor data).

4. **Build settings** (File > Build Profiles): `Title` (0) → `Level1_Cyberjunk` (1).

## Building the game

- **Tools > Playtest > Build Windows** → `Builds/Windows/Unprompted.exe` (`Builds/` is git-ignored).
- Command line, from the project folder (builds the scenes too, exit code 0 = success):

  ```
  "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -projectPath . ^
      -executeMethod Game.Tools.EditorTools.PlaytestBuild.BuildFromCommandLine -logFile build.log
  ```

- **Smoke test** of a build (no window; plays a combat room, the upgrade screen and the boss by itself and checks
  the events; exit code 0 = all passed):

  ```
  Builds\Windows\Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log
  ```

  Look for `[Smoke] PASS` / `FAIL` lines in `smoke.log`. Without `-smoketest` the game plays normally.

## Before you commit after a rebuild

- **Build Playable Scenes rewrites the scenes and the room/enemy/player prefabs with new internal object IDs every
  time, even when nothing changed.** Git shows thousands of changed lines in `Title.unity`, `Level1_Cyberjunk.unity`
  and `Prefabs/Dungeon/Level1/*.prefab`. Only commit them when a builder or a data asset actually changed; otherwise
  discard them: `git checkout -- Assets/_Project/Scenes Assets/_Project/Prefabs`.
- **A player build rewrites the URP settings** (shader-filtering flags in `Assets/Settings/UniversalRP.asset` and
  `UniversalRenderPipelineGlobalSettings.asset`). Always discard that after a build:
  `git checkout -- Assets/Settings`.

## Debug keys (Editor only)

- **F9**: clear the room you're in (doors open, upgrade screen if it's a combat room).
- **F10**: jump into the boss room.
