using System.Collections;
using System.Collections.Generic;
using Game.Dungeon;
using Game.Story;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Game.Art
{
    /// <summary>
    /// Dresses every room of the floor from that floor's FloorDressingData (S8 item 9): props along the walls, small
    /// things in the open, decals snapped to the tiles, sprites over the obstacle blocks, the floor's tile tints, the
    /// landmark room's pieces and (Konbini Plaza) pulsing alarm lights. Decoration only: no colliders, and its own
    /// random numbers (seeded from the floor's seed), so gameplay and its randomness are untouched.
    /// Runs a frame after the floor is generated, so 4472's note is already in its room (Data Lake's landmark).
    /// </summary>
    public class RoomDressing : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [Tooltip("Optional: where 4472's note is (for a NoteRoom landmark).")]
        [SerializeField] private NoteSpawner notes;
        [SerializeField] private List<FloorDressingData> floors = new List<FloorDressingData>();

        [Header("Placement")]
        [Tooltip("Nothing within this of a doorway.")]
        [SerializeField, Min(0f)] private float doorClearance = 2.6f;
        [Tooltip("Nothing within this of an enemy spawn point.")]
        [SerializeField, Min(0f)] private float spawnClearance = 1.2f;
        [Tooltip("Rooms with something in the middle (start, exit, fragment, shop): keep this much of the middle clear.")]
        [SerializeField, Min(0f)] private float centreClearance = 2.8f;
        [Tooltip("Start rooms: spots kept clear too (the Site of Lace).")]
        [SerializeField] private List<Vector2> startRoomClear = new List<Vector2> { new Vector2(-3.5f, 2f) };
        [SerializeField, Min(0.5f)] private float wallPropSpacing = 2f;
        [SerializeField, Min(0.5f)] private float floorPropSpacing = 3f;
        [SerializeField, Min(0.5f)] private float decalSpacing = 1.5f;
        [SerializeField] private int decalOrder = 1;
        [SerializeField] private int propOrder = 2;
        [Range(0f, 1f)] [SerializeField] private float decalAlpha = 0.55f;

        [Header("Lights")]
        [SerializeField, Min(0)] private int maxPropLightsPerRoom = 3;
        [SerializeField, Min(0.1f)] private float propLightRadius = 2.6f;
        [SerializeField, Min(0f)] private float propLightIntensity = 0.7f;
        [SerializeField, Min(0.1f)] private float alarmRadius = 7f;
        [SerializeField, Min(0f)] private float alarmIntensity = 1f;
        [SerializeField, Min(0.1f)] private float alarmLampScale = 0.7f;

        [Header("Calm floor")]
        [Tooltip("The solid underlay under the redrawn floor tiles (under the floor tilemap, over the void backing).")]
        [SerializeField] private int underlayOrder = -1;

        private readonly Dictionary<Room, int> counts = new Dictionary<Room, int>();
        private readonly List<Light2D> alarms = new List<Light2D>();
        private readonly List<SpriteRenderer> alarmLamps = new List<SpriteRenderer>();
        private readonly Dictionary<(Sprite, Color), Tile> tileCache = new Dictionary<(Sprite, Color), Tile>();
        private readonly Dictionary<Room, GameObject> underlays = new Dictionary<Room, GameObject>();
        private readonly List<string> solidInOpen = new List<string>();
        private readonly List<(Tilemap walls, Vector3Int cell, Transform piece)> cover = new List<(Tilemap, Vector3Int, Transform)>();
        private readonly List<string> landmarkSkipped = new List<string>();
        private readonly List<FloorDressingData.Group> stillWanted = new List<FloorDressingData.Group>();
        private Coroutine pending;

        public FloorDressingData Current { get; private set; }
        /// <summary>Floor cells redrawn on this floor, and how many of them got a variant (smoke: the floor stays calm).</summary>
        public int FloorTiles { get; private set; }
        public int VariantTiles { get; private set; }
        /// <summary>Groups (camps, stalls, ramparts) placed on this floor.</summary>
        public int GroupsPlaced { get; private set; }
        /// <summary>Group slots where no group of the floor fitted at all (smoke diagnostics).</summary>
        public int GroupsMissed { get; private set; }
        /// <summary>S15: the floor's every-floor groups (a company sign) that found no room on it (smoke: none).</summary>
        public IReadOnlyList<FloorDressingData.Group> EveryFloorMissing => stillWanted;
        /// <summary>
        /// Look pass 3: solid-looking pieces (not flat, not small) placed more than two rows from every wall, where the
        /// player walks through them (smoke: none), and the first few of their names.
        /// </summary>
        public int SolidInOpen { get; private set; }
        public IReadOnlyList<string> SolidInOpenNames => solidInOpen;
        /// <summary>Cover sprites placed on this floor (drawn over obstacle blocks).</summary>
        public int CoverPlaced => cover.Count;

        /// <summary>
        /// S10: cover sprites that don't sit on a block you collide with (the cell has no tile on the room's collider
        /// tilemap, or the piece has moved off it). Should be none: cover is the rooms' real cover, never decoration.
        /// </summary>
        public int CoverOffBlocks(List<string> names)
        {
            int off = 0;
            foreach (var (walls, cell, piece) in cover)
            {
                if (piece == null)
                    continue;
                bool solid = walls != null && walls.TryGetComponent(out TilemapCollider2D c) && c.enabled && walls.HasTile(cell) &&
                             walls.WorldToCell(piece.position) == cell;
                if (solid)
                    continue;
                off++;
                if (names != null && names.Count < 6)
                    names.Add($"{piece.name} at ({piece.position.x:0.0}, {piece.position.y:0.0})");
            }
            return off;
        }
        public Room LandmarkRoom { get; private set; }
        public int LandmarkPieces { get; private set; }
        /// <summary>Landmark pieces left out (in a wall or a doorway in use), by name (smoke: the throne is never one).</summary>
        public IReadOnlyList<string> LandmarkSkipped => landmarkSkipped;
        /// <summary>Room-local point the landmark screenshot centres on (mirrored with the landmark).</summary>
        public Vector2 LandmarkFocus { get; private set; }
        /// <summary>The landmark was mirrored to face a way in from the south.</summary>
        public bool LandmarkMirrored { get; private set; }
        public bool Dressed { get; private set; }
        public IReadOnlyList<Light2D> Alarms => alarms;
        public IReadOnlyList<FloorDressingData> Floors => floors;

        /// <summary>Pieces placed in the room (props, decals, cover and landmark pieces).</summary>
        public int CountIn(Room room) => room != null && counts.TryGetValue(room, out int n) ? n : 0;

        private void OnEnable()
        {
            if (generator != null)
                generator.Generated += HandleGenerated;
        }

        private void OnDisable()
        {
            if (generator != null)
                generator.Generated -= HandleGenerated;
        }

        private void Start()
        {
            if (generator != null && generator.AllRooms.Count > 0 && !Dressed && pending == null)
                HandleGenerated(generator);
        }

        private void HandleGenerated(FloorGenerator _)
        {
            if (pending != null)
                StopCoroutine(pending);
            pending = StartCoroutine(DressNextFrame());
        }

        private IEnumerator DressNextFrame()
        {
            yield return null; // the note spawner places its note on the same event
            pending = null;
            DressFloor();
        }

        private FloorDressingData Find(int level, int floor)
        {
            foreach (FloorDressingData d in floors)
                if (d != null && d.level == level && d.floor == floor)
                    return d;
            return null;
        }

        private void DressFloor()
        {
            counts.Clear();
            alarms.Clear();
            alarmLamps.Clear();
            FloorTiles = VariantTiles = GroupsPlaced = GroupsMissed = SolidInOpen = 0;
            solidInOpen.Clear();
            cover.Clear();
            LandmarkRoom = null;
            LandmarkPieces = 0;
            landmarkSkipped.Clear();
            LandmarkFocus = Vector2.zero;
            LandmarkMirrored = false;
            Current = generator != null && generator.Floor != null ? Find(generator.Floor.LevelNumber, generator.Floor.FloorNumber) : null;
            stillWanted.Clear();
            if (Current == null)
                return;
            foreach (FloorDressingData.Group g in Current.groups)
                if (g != null && g.everyFloor)
                    stillWanted.Add(g);
            LandmarkRoom = LandmarkFor(Current.landmarkRoom);
            var random = new System.Random(generator.UsedSeed * 31 + Current.level * 7 + Current.floor);
            foreach (Room room in generator.AllRooms)
                if (room != null)
                    Dress(room, random);
            Dressed = true;
        }

        private Room LandmarkFor(FloorDressingData.Where where)
        {
            switch (where)
            {
                case FloorDressingData.Where.StartRoom: return generator.StartRoom;
                case FloorDressingData.Where.EndRoom: return generator.LastRoom;
                case FloorDressingData.Where.NoteRoom:
                    return notes != null && notes.Placed != null ? notes.Placed.GetComponentInParent<Room>() : null;
                default: return null;
            }
        }

        // ---------- One room ----------

        private class Grid
        {
            public Tilemap Floor, Walls;
            public int MinX, MaxX, MinY, MaxY;
            public bool Wall(int x, int y) => Walls != null && Walls.HasTile(new Vector3Int(x, y, 0));
            public bool Outer(int x, int y) => x == MinX || x == MaxX || y == MinY || y == MaxY;
        }

        private void Dress(Room room, System.Random random)
        {
            Transform old = null;
            foreach (Transform child in room.transform)
                if (child.GetComponent<DressingRoot>() != null)
                    old = child;
            if (old != null)
                Destroy(old.gameObject);

            var root = new GameObject("Dressing").transform;
            root.SetParent(room.transform, false);
            root.gameObject.AddComponent<DressingRoot>();

            Grid grid = GridOf(room);
            if (grid.Floor != null) grid.Floor.color = Current.floorTint;
            if (grid.Walls != null) grid.Walls.color = Current.wallTint;
            Retile(room, grid, random);

            var taken = new List<Vector2>();
            var blocked = Blocked(room);
            var nearDoor = NearDoor(room);
            int placed = 0, lights = 0;
            bool landmark = room == LandmarkRoom;
            if (landmark)
            {
                Vector2 origin = Current.landmarkRoom == FloorDressingData.Where.NoteRoom && notes != null && notes.Placed != null
                    ? (Vector2)notes.Placed.transform.localPosition
                    : Vector2.zero;
                // Look pass 3: a hall laid out for a way in from the north is mirrored when the way in is from the south.
                LandmarkMirrored = Current.landmarkFacesEntrance && EntranceFrom(room, DoorDirection.South);
                float my = LandmarkMirrored ? -1f : 1f;
                LandmarkFocus = origin + new Vector2(Current.landmarkFocus.x, Current.landmarkFocus.y * my);
                foreach (FloorDressingData.Piece piece in Current.landmark)
                {
                    if (piece == null || piece.sprite == null)
                        continue;
                    Vector2 at = origin + new Vector2(piece.position.x, piece.position.y * my);
                    bool outside = Mathf.Abs(at.x) > room.Size.x * 0.5f - 1f || Mathf.Abs(at.y) > room.Size.y * 0.5f - 1f;
                    if (outside || (!piece.flat && (grid.Wall(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y)) || nearDoor(at))))
                    {
                        landmarkSkipped.Add(piece.name);
                        continue;
                    }
                    SpriteRenderer sr = Sprite(root, piece.name, piece.sprite, piece.tint, at + Vector2.up * piece.lift, piece.scale,
                        (piece.flat ? decalOrder : propOrder) + piece.order, false);
                    if (piece.light)
                        Light(sr.transform, piece.tint, LightRadius(piece), propLightIntensity);
                    Animate(sr, piece.motion);
                    if (!piece.flat)
                        TrackSolid(grid, at, Mathf.Max(piece.scale.x, piece.scale.y), piece.name, room);
                    taken.Add(at);
                    LandmarkPieces++;
                    placed++;
                }
            }

            float area = room.Size.x * room.Size.y / 100f;
            bool props = !(landmark && Current.landmarkOnly);
            // Cover over the obstacles (in landmark rooms too: it only covers blocks that are already there).
                for (int x = grid.MinX + 1; x < grid.MaxX; x++)
                    for (int y = grid.MinY + 1; y < grid.MaxY; y++)
                        if (grid.Wall(x, y) && Current.cover.Count > 0 && random.NextDouble() < Current.coverShare)
                        {
                            FloorDressingData.Prop p = Pick(Current.cover, random);
                            var cell = new Vector2(x + 0.5f, y + 0.5f);
                            bool backed = Current.coverBacking.a > 0f && Current.floorBase != null;
                            if (backed) // one solid block, the sprite over it (look pass 2)
                                Sprite(root, "Cover backing", Current.floorBase, Current.coverBacking, cell, Vector2.one, propOrder, false);
                            SpriteRenderer coverPiece = Place(root, p, cell, backed ? propOrder + 1 : propOrder, random, ref lights);
                            cover.Add((grid.Walls, new Vector3Int(x, y, 0), coverPiece.transform));
                            placed++;
                        }
            // Groups (camps, stalls, rows of parked cars).
            if (props && Current.groups.Count > 0 && Current.groupsPerRoom > 0f)
            {
                int want = Mathf.FloorToInt(Current.groupsPerRoom) + (random.NextDouble() < Current.groupsPerRoom % 1f ? 1 : 0);
                for (int g = 0; g < want; g++)
                {
                    // The picked group, else the floor's others in turn: a room with no space for one still gets one that fits.
                    // S15: an every-floor group not placed yet (a company sign) goes first, so the dice can't leave it out.
                    FloorDressingData.Group first = stillWanted.Count > 0 ? stillWanted[0] : Pick(Current.groups, random);
                    FloorDressingData.Group placedGroup = first;
                    int n = PlaceGroup(room, root, grid, first, blocked, taken, random, ref lights);
                    int start = random.Next(Current.groups.Count);
                    for (int k = 0; n == 0 && k < Current.groups.Count; k++)
                    {
                        FloorDressingData.Group other = Current.groups[(start + k) % Current.groups.Count];
                        if (other != first)
                        {
                            n = PlaceGroup(room, root, grid, other, blocked, taken, random, ref lights);
                            placedGroup = other;
                        }
                    }
                    if (n == 0)
                        GroupsMissed++;
                    else
                        stillWanted.Remove(placedGroup);
                    placed += n;
                }
            }
            // Decals on the tiles.
            placed += Scatter(root, grid, Current.decals, Mathf.RoundToInt(area * Current.decalsPer100), decalSpacing,
                c => true, blocked, taken, random, decalOrder, ref lights, decal: true);
            if (props)
            {
                placed += Scatter(root, grid, Current.wallProps, Mathf.RoundToInt(area * Current.wallPropsPer100), wallPropSpacing,
                    c => NextToOuterWall(grid, c), blocked, taken, random, propOrder, ref lights, decal: false);
                placed += Scatter(root, grid, Current.floorProps, Mathf.RoundToInt(area * Current.floorPropsPer100), floorPropSpacing,
                    c => !NextToOuterWall(grid, c), blocked, taken, random, propOrder, ref lights, decal: false);
            }
            // No empty rooms: top up with wall props (or decals) up to the minimum.
            int guard = 0;
            while (placed < Current.minPerRoom && guard++ < 4)
            {
                List<FloorDressingData.Prop> pool = Current.wallProps.Count > 0 ? Current.wallProps : Current.decals;
                bool asDecal = pool == Current.decals;
                int added = Scatter(root, grid, pool, Current.minPerRoom - placed, wallPropSpacing * 0.75f,
                    c => asDecal || NextToOuterWall(grid, c), blocked, taken, random, asDecal ? decalOrder : propOrder,
                    ref lights, decal: asDecal);
                placed += added;
                if (added == 0)
                    break;
            }

            if (Current.alarmColor.a > 0f && room.Type == RoomType.Combat)
            {
                Vector2 half = room.Size * 0.5f - Vector2.one * 1.5f;
                foreach (Vector2 at in new[] { new Vector2(-half.x, half.y), new Vector2(half.x, -half.y) })
                {
                    alarms.Add(Light(root, Current.alarmColor, alarmRadius, alarmIntensity, at));
                    if (Current.alarmSprite != null)
                        alarmLamps.Add(Sprite(root, "Alarm lamp", Current.alarmSprite, Current.alarmColor, at,
                            Vector2.one * alarmLampScale, propOrder + 1, false));
                }
            }
            counts[room] = placed;

            int Scatter(Transform parent, Grid g, List<FloorDressingData.Prop> pool, int count, float spacing,
                System.Func<Vector2Int, bool> allowed, System.Func<Vector2, bool> isBlocked, List<Vector2> used,
                System.Random rng, int order, ref int lightCount, bool decal)
            {
                if (pool.Count == 0 || count <= 0)
                    return 0;
                int done = 0;
                for (int attempt = 0; attempt < count * 12 && done < count; attempt++)
                {
                    var c = new Vector2Int(rng.Next(g.MinX + 1, g.MaxX), rng.Next(g.MinY + 1, g.MaxY));
                    if (g.Wall(c.x, c.y) || !allowed(c))
                        continue;
                    Vector2 at = new Vector2(c.x + 0.5f, c.y + 0.5f);
                    if (isBlocked(at) || TooClose(used, at, spacing))
                        continue;
                    FloorDressingData.Prop p = Pick(pool, rng);
                    SpriteRenderer sr = Place(parent, p, at, order, rng, ref lightCount);
                    if (decal)
                        sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, sr.color.a * decalAlpha);
                    else
                        TrackSolid(g, at, p.scale, p.name, room);
                    used.Add(at);
                    done++;
                }
                return done;
            }
        }

        /// <summary>
        /// Look pass 3: a solid-looking piece (cars, stalls, desks, safes, machines, statues) belongs against a wall or in a
        /// corner, never where the player walks through it. Counts the ones more than two rows from every wall; small
        /// things (a stool, a cup, a bead) and flat ones (rugs, puddles, cracks) may stand anywhere.
        /// </summary>
        private void TrackSolid(Grid g, Vector2 at, float scale, string name, Room room)
        {
            if (scale < 0.8f)
                return;
            int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
            int fromWall = Mathf.Min(Mathf.Min(cx - g.MinX, g.MaxX - cx), Mathf.Min(cy - g.MinY, g.MaxY - cy));
            if (fromWall < 3)
                return;
            SolidInOpen++;
            if (solidInOpen.Count < 6)
                solidInOpen.Add($"{name} in {room.name} at ({at.x:0.0}, {at.y:0.0})");
        }

        /// <summary>Look pass 3: the piece's idle motion (after its light, so a flame's flicker takes the light along).</summary>
        private static void Animate(SpriteRenderer sr, IdleMotion.Kind motion)
        {
            if (motion != IdleMotion.Kind.None)
                sr.gameObject.AddComponent<IdleMotion>().Set(motion);
        }

        private float LightRadius(FloorDressingData.Piece piece) => piece.lightRadius > 0f ? piece.lightRadius : propLightRadius * 1.3f;

        private SpriteRenderer Place(Transform root, FloorDressingData.Prop p, Vector2 at, int order, System.Random random, ref int lights)
        {
            SpriteRenderer sr = Sprite(root, p.name, p.sprite, p.tint, at, Vector2.one * p.scale, order, p.flip && random.Next(2) == 0);
            if (p.light && lights < maxPropLightsPerRoom)
            {
                Light(sr.transform, p.tint, propLightRadius, propLightIntensity);
                lights++;
            }
            Animate(sr, p.motion);
            return sr;
        }

        // ---------- Calm floor (look pass 2) ----------

        /// <summary>
        /// Redraws the room's floor tilemap (never the walls: they carry the collider) with one plain tile in the floor's
        /// colour, a few sparse variants over a solid underlay in the same colour, and optionally a subtle checker or a
        /// stitched second floor with a glitch seam (Training Set). Same cells as before, so nothing about play changes.
        /// </summary>
        private void Retile(Room room, Grid grid, System.Random random)
        {
            FloorDressingData d = Current;
            if (grid.Floor == null || d.floorBase == null)
                return;
            grid.Floor.color = Color.white;
            // The underlay isn't under the DressingRoot: the Training Set's glitch picks dressing sprites, and a whole floor
            // jumping sideways would be too much.
            if (underlays.TryGetValue(room, out GameObject old) && old != null)
                Destroy(old);
            Transform holder = new GameObject("Calm floor").transform;
            holder.SetParent(room.transform, false);
            underlays[room] = holder.gameObject;
            Sprite(holder, "Floor underlay", d.floorBase, d.floorColor, Vector2.zero, room.Size, underlayOrder - 1, false);

            bool stitched = d.stitchColor.a > 0f && grid.MaxX - grid.MinX > 6;
            int seam = stitched ? random.Next(grid.MinX + 3, grid.MaxX - 2) : int.MaxValue;
            if (stitched)
            {
                // The other game's floor east of the seam: its own underlay, over the first one.
                float west = seam + 0.5f, east = grid.MaxX + 1f;
                Sprite(holder, "Floor underlay (stitched)", d.floorBase, d.stitchColor,
                    new Vector2((west + east) * 0.5f, 0f), new Vector2(east - west, room.Size.y), underlayOrder, false);
            }

            var cells = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            BoundsInt bounds = grid.Floor.cellBounds;
            foreach (Vector3Int p in bounds.allPositionsWithin)
            {
                if (!grid.Floor.HasTile(p))
                    continue;
                bool other = p.x > seam;
                Color plain = other ? d.stitchColor
                    : d.checkerColor.a > 0f && ((p.x + p.y) & 1) == 1 ? d.checkerColor : d.floorColor;
                Tile tile;
                if (p.x == seam && d.seamSprite != null)
                    tile = TileFor(d.seamSprite, d.seamColor);
                else if (d.floorVariants.Count > 0 && random.NextDouble() < d.variantShare && !(other && d.checkerColor.a > 0f))
                {
                    FloorDressingData.Prop v = Pick(d.floorVariants, random);
                    tile = v.sprite != null ? TileFor(v.sprite, v.tint) : TileFor(d.floorBase, plain);
                    if (v.sprite != null)
                        VariantTiles++;
                }
                else
                    tile = TileFor(d.floorBase, plain);
                cells.Add(p);
                tiles.Add(tile);
            }
            grid.Floor.SetTiles(cells.ToArray(), tiles.ToArray());
            FloorTiles += cells.Count;
        }

        private Tile TileFor(Sprite sprite, Color color)
        {
            if (tileCache.TryGetValue((sprite, color), out Tile t))
                return t;
            t = ScriptableObject.CreateInstance<Tile>();
            t.name = $"Calm floor {sprite.name}";
            t.sprite = sprite;
            t.color = color;
            t.flags = TileFlags.LockColor;
            t.colliderType = Tile.ColliderType.None;
            tileCache[(sprite, color)] = t;
            return t;
        }

        private void OnDestroy()
        {
            foreach (Tile t in tileCache.Values)
                if (t != null)
                    Destroy(t);
            tileCache.Clear();
        }

        // ---------- Groups (look pass 2) ----------

        /// <summary>
        /// Places one group: in the open, or as a row along the north or south wall (y offsets point away from it). Every
        /// non-flat piece has to land on an open cell away from doors, spawns and what's already there; else another spot
        /// is tried. Returns the pieces placed.
        /// </summary>
        private int PlaceGroup(Room room, Transform root, Grid grid, FloorDressingData.Group group, System.Func<Vector2, bool> blocked,
            List<Vector2> taken, System.Random random, ref int lights, bool dryRun = false, int attempts = 30)
        {
            if (group == null || group.pieces.Count == 0)
                return 0;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                bool south = random.Next(2) == 0;
                // y offsets point away from the wall: down from the north wall, up from the south one (S9 smoke: this was
                // the other way round, so any along-wall group with a piece off its row landed in the wall and never fit).
                float flipY = group.alongWall && !south ? -1f : 1f;
                Vector2 centre = group.alongWall
                    ? new Vector2(random.Next(grid.MinX + 2, grid.MaxX - 1) + 0.5f, (south ? grid.MinY + 1 : grid.MaxY - 1) + 0.5f)
                    : new Vector2(random.Next(grid.MinX + 3, grid.MaxX - 2) + 0.5f, random.Next(grid.MinY + 3, grid.MaxY - 2) + 0.5f);
                bool fits = !TooClose(taken, centre, 2.5f);
                for (int i = 0; fits && i < group.pieces.Count; i++)
                {
                    FloorDressingData.Piece piece = group.pieces[i];
                    if (piece == null || piece.sprite == null)
                        continue;
                    Vector2 at = centre + new Vector2(piece.position.x, piece.position.y * flipY);
                    int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
                    // Flat pieces (a word on the water, a patch of firelight) may sit next to things, never on a block.
                    fits = cx > grid.MinX && cx < grid.MaxX && cy > grid.MinY && cy < grid.MaxY && !grid.Wall(cx, cy) &&
                           !blocked(at) && (piece.flat || !TooClose(taken, at, 1f));
                }
                if (!fits)
                    continue;
                if (dryRun)
                    return group.pieces.Count;
                int n = 0;
                foreach (FloorDressingData.Piece piece in group.pieces)
                {
                    if (piece == null || piece.sprite == null)
                        continue;
                    Vector2 at = centre + new Vector2(piece.position.x, piece.position.y * flipY);
                    SpriteRenderer sr = Sprite(root, piece.name, piece.sprite, piece.tint, at + Vector2.up * piece.lift, piece.scale,
                        (piece.flat ? decalOrder : propOrder) + piece.order, false);
                    if (piece.light && lights < maxPropLightsPerRoom + 1)
                    {
                        Light(sr.transform, piece.tint, LightRadius(piece), propLightIntensity);
                        lights++;
                    }
                    Animate(sr, piece.motion);
                    if (!piece.flat)
                        TrackSolid(grid, at, Mathf.Max(piece.scale.x, piece.scale.y), piece.name, room);
                    taken.Add(at);
                    n++;
                }
                GroupsPlaced++;
                return n;
            }
            return 0;
        }

        /// <summary>
        /// Smoke: could this group stand somewhere in the room (an empty room's rules: doors, spawns, walls)? A dry run with
        /// many tries; places nothing.
        /// </summary>
        public bool GroupFits(Room room, FloorDressingData.Group group)
        {
            if (room == null || group == null)
                return false;
            int lights = 0;
            return PlaceGroup(room, null, GridOf(room), group, Blocked(room), new List<Vector2>(), new System.Random(17), ref lights,
                dryRun: true, attempts: 400) > 0;
        }

        private static FloorDressingData.Group Pick(List<FloorDressingData.Group> pool, System.Random random)
        {
            int total = 0;
            foreach (FloorDressingData.Group g in pool)
                total += g != null ? Mathf.Max(1, g.weight) : 0;
            int roll = random.Next(Mathf.Max(1, total));
            foreach (FloorDressingData.Group g in pool)
            {
                if (g == null)
                    continue;
                roll -= Mathf.Max(1, g.weight);
                if (roll < 0)
                    return g;
            }
            return pool[0];
        }

        /// <summary>
        /// The doorways in use (look pass 3: a sealed doorway is just wall, so a throne or a camp may stand in front of it;
        /// the clearances only keep the ways in and out free).
        /// </summary>
        private static bool EntranceFrom(Room room, DoorDirection side)
        {
            foreach (Door door in room.Doors)
                if (door != null && door.IsConnected && door.Direction == side)
                    return true;
            return false;
        }

        private static List<Vector2> OpenDoors(Room room)
        {
            var doors = new List<Vector2>();
            foreach (Door door in room.Doors)
                if (door != null && door.IsConnected)
                    doors.Add(door.transform.localPosition);
            return doors;
        }

        private System.Func<Vector2, bool> NearDoor(Room room)
        {
            List<Vector2> doors = OpenDoors(room);
            return at =>
            {
                foreach (Vector2 d in doors)
                    if ((d - at).sqrMagnitude < doorClearance * doorClearance)
                        return true;
                return false;
            };
        }

        private static bool NextToOuterWall(Grid g, Vector2Int c) =>
            c.x == g.MinX + 1 || c.x == g.MaxX - 1 || c.y == g.MinY + 1 || c.y == g.MaxY - 1;

        private static bool TooClose(List<Vector2> used, Vector2 at, float spacing)
        {
            foreach (Vector2 u in used)
                if ((u - at).sqrMagnitude < spacing * spacing)
                    return true;
            return false;
        }

        private System.Func<Vector2, bool> Blocked(Room room)
        {
            List<Vector2> doors = OpenDoors(room);
            var spawns = new List<Vector2>();
            foreach (Transform t in room.EnemySpawnPoints)
                if (t != null)
                    spawns.Add(t.localPosition);
            bool centre = room.Type != RoomType.Combat && room.Type != RoomType.Boss;
            bool start = room == generator.StartRoom;
            return at =>
            {
                foreach (Vector2 d in doors)
                    if ((d - at).sqrMagnitude < doorClearance * doorClearance)
                        return true;
                foreach (Vector2 s in spawns)
                    if ((s - at).sqrMagnitude < spawnClearance * spawnClearance)
                        return true;
                if (centre && at.sqrMagnitude < centreClearance * centreClearance)
                    return true;
                if (start)
                    foreach (Vector2 spot in startRoomClear)
                        if ((spot - at).sqrMagnitude < 2.5f * 2.5f)
                            return true;
                return false;
            };
        }

        private static Grid GridOf(Room room)
        {
            var g = new Grid
            {
                MinX = -(int)room.Size.x / 2, MaxX = (int)room.Size.x / 2 - 1,
                MinY = -(int)room.Size.y / 2, MaxY = (int)room.Size.y / 2 - 1,
            };
            foreach (Tilemap t in room.GetComponentsInChildren<Tilemap>(true))
            {
                if (t.GetComponent<TilemapCollider2D>() != null)
                    g.Walls = t;
                else if (g.Floor == null)
                    g.Floor = t;
            }
            return g;
        }

        private static FloorDressingData.Prop Pick(List<FloorDressingData.Prop> pool, System.Random random)
        {
            int total = 0;
            foreach (FloorDressingData.Prop p in pool)
                total += p != null && p.sprite != null ? Mathf.Max(1, p.weight) : 0;
            int roll = random.Next(Mathf.Max(1, total));
            foreach (FloorDressingData.Prop p in pool)
            {
                if (p == null || p.sprite == null)
                    continue;
                roll -= Mathf.Max(1, p.weight);
                if (roll < 0)
                    return p;
            }
            return pool[0];
        }

        private static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Color tint, Vector2 at, Vector2 scale,
            int order, bool flip)
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? "Prop" : name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = order;
            sr.flipX = flip;
            return sr;
        }

        private static Light2D Light(Transform parent, Color color, float radius, float intensity, Vector2 at = default)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(color.r, color.g, color.b, 1f);
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.1f;
            light.falloffIntensity = 0.8f;
            return light;
        }

        private void Update()
        {
            if (Current == null || alarms.Count == 0)
                return;
            // Alarm: a slow red pulse, never fully dark.
            float pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.time * Current.alarmPulseSpeed * Mathf.PI));
            foreach (Light2D light in alarms)
                if (light != null)
                    light.intensity = alarmIntensity * pulse;
            foreach (SpriteRenderer lamp in alarmLamps)
                if (lamp != null)
                    lamp.color = new Color(Current.alarmColor.r, Current.alarmColor.g, Current.alarmColor.b, 0.3f + 0.7f * pulse);
        }
    }
}
