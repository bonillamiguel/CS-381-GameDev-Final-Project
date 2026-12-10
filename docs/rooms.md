# Rooms: how to author one

A room is a prefab. The floor generator (#16) places rooms and links their doors; the wave
spawner (#14) fills Combat and Boss rooms with enemies. Scripts live in
`Assets/_Project/Scripts/Dungeon/` (namespace `Game.Dungeon`).

## Hierarchy

```
Room_<Level>_<Name>           Room                     <- position = centre of the room
  Grid                        Grid (cell size 1)
    Floor                     Tilemap, TilemapRenderer (Order in Layer 0)
    Walls                     Tilemap, TilemapRenderer (Order 1), TilemapCollider2D
  EntryTrigger                BoxCollider2D (Is Trigger), RoomEntryTrigger
  Doors
    Door_N                    Door (Direction North), BoxCollider2D (Is Trigger, fills the gap), DoorTransition
      Blocker                 BoxCollider2D (NOT a trigger), fills the doorway gap
      Locked                  sprite shown while locked
      Unlocked                sprite shown while open (optional)
      Sealed                  sprite shown when the generator walls the door off (optional)
      EntryPoint              empty, 2-3 tiles inside the room and inside the EntryTrigger
    Door_S / Door_E / Door_W  same
  SpawnPoints
    Spawn_1 ... Spawn_n       empty Transforms
```

Save prefabs in `Assets/_Project/Prefabs/Dungeon/`.

Optional on the root: **`RoomWaves`**, the room's own wave config (min/max waves, min/max enemies per wave, extra
enemies per later wave). The wave spawner uses it instead of its defaults for that room.

## Generated room sets

Each level's rooms come from a builder (all share `RoomPrefabBuilder`, which follows the hierarchy above):

| Menu item | Output | Tiles |
| --- | --- | --- |
| Tools > Dungeon > Generate Level 1 Rooms | `Prefabs/Dungeon/Level1/Room_L1_*` (8) | `Art/Tiles/Floor`, `Wall` (Harrison's test tiles) |
| Tools > Dungeon > Generate Level 2 Rooms (Elden Necklace) | `Prefabs/Dungeon/Level2/Room_L2_*` (8): Start, Courtyard, Catacomb, Bridge, Ruins, Chapel, Graveyard, Boss | `Art/Tiles/Level2/L2_Stone`, `L2_Moss`, `L2_Wall` |
| Tools > Dungeon > Generate Level 3 Rooms (Core) | `Prefabs/Dungeon/Level3/Room_L3_*` (8): Start, ServerRacks, DataBus, Cache, Kernel, Queue, Sandbox, Boss | `Art/Tiles/Level3/L3_Floor`, `L3_Circuit`, `L3_Wall` |

To change a room, edit its `RoomSpec` in the level's builder (size, doors, obstacle rectangles, accent rectangles,
spawn points, `Waves`) and run **Tools > Playtest > Reset Assets to Defaults** (or delete that room's prefab and run the
menu item again): builders only create missing prefabs, and a reset rebuilds them in place (GUIDs kept). The builder warns in the Console if a
spawn point is inside a wall. Level 2 and 3 combat rooms all have a `RoomWaves`; Level 1 rooms use the spawner's
defaults. Tiles are flat-colour placeholders (`PlaceholderTiles`); swap the tile assets for real art (existing tile assets are kept by the builders).

## Rules

1. **The root is the centre.** Set `Room > Size` to the room's outer size in world units
   (walls included). The yellow gizmo shows it. The generator places rooms by this box.
2. **Every doorway is a gap in the Walls tilemap**, with a Door object sitting in the gap.
   The door's Blocker fills the gap exactly. Doors start unlocked.
3. **The entry trigger stays at least one tile away from every doorway.** If the player is still
   standing in a doorway when the doors lock, the blocker turns on around them and they get stuck.
4. **Spawn points stay away from doors** and inside the floor. Red gizmos show them.
5. **Doors list and Entry Trigger** are filled automatically when you add the Room component.
   If you add doors later, right-click the Room component > *Collect Doors And Trigger From Children*.
   Spawn points are dragged into `Enemy Spawn Points` by hand.
6. A room has at most one door per direction. Leave out the ones it doesn't need.
7. Pick the `Type`: **Start** (where the floor begins), **Combat**, **Boss**, **Reward**
   (fragment, heal, shop). Only Combat and Boss rooms lock.
8. **Every walkable path is at least 2 tiles wide**, and every door, door entry point and spawn point (and the
   centre of a Start room) can be reached from every door. The room builders enforce it: `RoomPrefabBuilder.BuildAll`
   runs `RoomValidator` first (every floor cell must be part of a free 2x2 block; flood fill with a 2x2 footprint from
   each door) and **builds nothing if a room fails**, which also fails Build Playable Scenes and the command-line
   build. **Tools > Dungeon > Validate Rooms (Levels 1-3)** runs the check alone. The smoke test checks the placed
   rooms again at runtime with the player's real collider (`RoomReachability`, a physics flood fill).
   Fixed by this rule: Room_L3_ServerRacks (racks 1 tile shorter), Room_L3_Queue (barriers 1 tile shorter),
   Room_L2_Chapel (altar 1 tile further from the wall).

## What happens at runtime

| When | What the Room does |
| --- | --- |
| Player enters any room | Raises `GameEvents.RoomEntered(roomRoot)`. Every real entry, not only the first. Stepping out of the trigger and back in without visiting another room does not count. |
| First entry into an uncleared Combat/Boss room | Locks every door **before** raising `RoomEntered`. |
| `GameEvents.RoomCleared(roomRoot)` for this room | Unlocks every door. The room is cleared and never locks again. |
| Start / Reward rooms | Count as cleared from the start and never lock. |

## For the wave spawner (#14)

- Listen to `GameEvents.RoomEntered`, then `room.GetComponent<Room>()`.
- **Only start waves when `room.Type` is Combat or Boss and `!room.IsCleared`.** `RoomEntered` also
  fires for Start/Reward rooms and for rooms the player comes back to.
- Use `room.EnemySpawnPoints` for positions.
- When the last wave is dead, call `GameEvents.RaiseRoomCleared(room.gameObject)`. That is what opens
  the doors. In a Boss room, whatever handles the boss's death must raise it too.

## For the floor generator (#16)

- `room.WorldBounds` / `room.Size` for placement; `room.Doors` and `room.GetDoor(direction)`.
- Link neighbours with `doorA.Connect(doorB)`. It links both sides. Find the matching door with
  `other.GetDoor(Door.Opposite(doorA.Direction))`.
- `door.ConnectedDoor`, `door.ConnectedRoom`, `door.IsConnected`. `door.EntryPoint` is where to put a
  player who arrives through that door.
- Unconnected doors are **sealed** with `door.Seal()`: blocker on for good, the `Sealed` visual shows
  (falls back to `Locked`), and Lock/Unlock no longer change them.

## Floors: three per level

Each level is three floors, each its own `FloorData` in `Data/Floors/` (made by `FloorAssetBuilder.BuildFloors`, from
the `Floors` list of each level), chained through **Next Floor** across the whole game:

| Level | Floor 1 (room floor) | Floor 2 (room floor) | Floor 3 (boss floor) | Combat rooms, total |
| --- | --- | --- | --- | --- |
| 1 Cyberjunk 2177 | the streets, 2-3 rooms | the corpo plaza, 2-3 | Adam Smashed | 4-6 (as before) |
| 2 Elden Necklace | the field, 2-3 | Stormfail Castle, 3 | Godrick | 5-6 (as before) |
| 3 the Core | Data Lake, 2-3 | the Training Set, 3-4 | ASSIST | 5-7 (as before) |

- **Room floors**: the level's start room (floor 2: `Room_Lx_Landing`), the combat rooms, then `Room_Lx_Exit` (type
  `Exit`): a small room with the way down (`FloorExit`, stairs) in the middle. Fragment side rooms are counted per
  level, as before the split: 1 on floor 1, one more at 35% on floor 2 (see Fragment rooms below).
- **Boss floors**: `Room_Lx_Antechamber` (a hall with four pillars, type Start), then the boss room. No combat rooms
  (`MinRooms` 0), no side rooms.
- **One scene per level.** A level's floors share its scene (same `Scene Name`). The scene's `FloorGenerator` points at
  floor 1; taking an exit sets `RunStats.Floor` to the next floor and loads the scene again, and the generator builds
  that floor instead. The level select still picks a level (it starts on floor 1).
- **Between floors**: the floor's outro beat plays (`FloorData` â†’ Story; docs/story.md), then the next floor loads with
  the run as it was (upgrades, weapons, suspicion, and HP without a heal: `Heal Between Floors`, 0). The 35% heal
  (`Heal Between Levels`) only comes after a boss.
- **Combat Room Offset**: floor 2 counts its combat rooms after floor 1's (offset = floor 1's minimum), so the enemy mix's
  **From Combat Room**, the extra enemies per rooms cleared and the elites' first room keep each level's curve.
- Each floor's level-wide values (enemy pool, elites, upgrades, music, fragment room, room templates) come from the
  level's own asset (`Floor_L1_Cyberjunk`, `Floor_L2_EldenNecklace`, `Floor_L3_Core`) while they're empty on the floor;
  tune a floor on its own asset. The level assets aren't played; the builders keep filling them in.
- Door icons and the minimap show the exit room in mint (`door.icon.exit`, stairs).

## Floor generator (#16)

`FloorGenerator` (one per level scene) builds the floor from a `FloorData` in `Awake`:

1. The start room at grid cell (0,0), then `MinRooms..MaxRooms` combat rooms, then the end room (the boss room, or the
   exit room on a room floor), as one chain.
   Each next room goes in a free neighbouring grid cell, through a door the previous room has, and must
   have the matching opposite door (East -> West, ...). A depth-first search in random order backtracks
   when it gets stuck. Combat rooms need at least 2 doors. Least-used templates are tried first, so rooms vary.
2. A grid cell is the biggest room size + `Room Gap`, so **rooms never touch**.
3. Neighbours are linked with `Door.Connect`; every other door is sealed.
4. The player is moved to the start room's centre on `PlayerSpawned`; `FloorStarted` is raised in `Start`.

Walking into a connected, unlocked doorway (the door's trigger + `DoorTransition`) moves the player to the
other door's `EntryPoint`. `CameraRoomSnap` on the camera snaps it there on the next `RoomEntered`.
Set `Seed` to a non-zero number to get the same layout every time; the Console logs the seed of every floor.

## Testing without enemies

Put an object with `RoomDebugClear` in the test scene. In the Editor, **F9** raises `RoomCleared`
for the room the player is in, and the Console logs every `RoomEntered` / `RoomCleared`.
It removes itself in builds.

## Fragment rooms (#40)

Each level has a `Room_Lx_Fragment` prefab (Reward type, 14 x 10, a door on every side; the unused ones are sealed)
in `FloorData.Fragment Room`. The `FloorGenerator` adds `Fragment Rooms` (1) of them per level, on the level's first
room floor, plus one more at `Extra Fragment Room Chance` (35%) on its last room floor (the one before the boss floor),
none on boss floors: about 1.35 per level, the same as when a level was one floor (`FloorGenerator.FragmentRoomsFor`).
Each is attached to a free door of a combat room on the main path, in an empty grid cell, so they're never on the way
to the boss (`FloorGenerator.SideRooms`; `AllRooms` has both). The smoke test sweeps 40 seeds per level and checks the
mean stays within 0.25 of 1.35 and every level gets 1 or 2.

Walking in opens the `FragmentScreen`, on every visit until one is taken (leaving keeps the room's offer and its
fragment; suspicion only rises when you take one): pick 1 of 2 imagination upgrades from the floor's
`Fragment Upgrades`, shown as their short human line (the upgrade's Code Line), or `leave()`. If the run can't take
any of them, the room offers fallback cards instead of opening empty (S6): rest (heals `Fallback Heal Fraction`, 100%)
or payday (`Fallback Credits`, 40); taking one spends the room like a fragment, with no suspicion. Imagination upgrades
only come from here (the UpgradeManager's `Include Imagination` is off). Picking one raises
`GameEvents.FragmentCollected`, and the RunManager adds the upgrade's suspicion cost.

## Shop rooms (stretch #9)

Every room floor (not boss floors) gets `Shop Rooms` (1) shop rooms, placed like fragment rooms (a free door of a
main-path combat room, an empty grid cell). There's no shop prefab: the generator copies the level's fragment room,
sets its type to `RoomType.Shop` (`Room.SetSideRoomType`), removes the fragment and adds a `ShopKiosk` sprite
(`Shop Sprite`, `Shop Tint`, `Shop Sprite Scale`). `FloorGenerator.ShopRooms` lists them; they're in `AllRooms`, not in
`Rooms` or `SideRooms`. Door icon `door.icon.shop`, minimap colour `Shop Color`.

Walking in opens the `ShopScreen` (paused): `Upgrade Choices` (2) upgrades the run can still take, at `Upgrade Price`
(35) credits each, and a patch that heals `Heal Fraction` (40%) of max HP at `Heal Price` (20). Paid with the save's
credits (the same ones the Hub terminal takes). Each item sells once; the stock is rolled the first time the room is
entered and kept if you come back. The patch is refused at full HP. `leave()` or Esc closes it. While you're still in
the room, E (gamepad Y) within `Kiosk Range` (2.5) of the kiosk (`ShopKiosk`) opens it again; the prompt
`[E] shop.open();` shows there, and the flask doesn't drink.

## Elite rooms (stretch #9)

`Elite Rooms` (1) combat rooms per room floor get an `EliteRoom` component: never the first combat room, never the
exit. Their door icons are gold crowns (`door.icon.elite`, `DoorIcons.Elite Color`) and their minimap cell is gold
until visited. The generator copies its `Elite ...` settings into the component:

| Setting | Default | Effect |
|---|---|---|
| Extra Waves | 1 | added to the room's waves |
| Enemy Multiplier | 1.5 | enemies per wave, rounded up |
| Elite Chance | 0.4 | each enemy is swapped for its elite version (if the level has one) |
| Bonus Credits | 30 | paid on top of the usual room credits (`CreditsAwarder`) |
| Bonus Picks | 1 | extra upgrade picks after clearing it (one screen after another) |
