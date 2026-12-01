using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using RoomSpec = Game.Dungeon.EditorTools.RoomPrefabBuilder.RoomSpec;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Checks a room spec before it is built (RoomPrefabBuilder.BuildAll runs it and refuses to build a level with
    /// a bad room, which also fails Build Playable Scenes and the command-line build):
    ///   1. Every walkable path is at least 2 tiles wide: each floor cell must be part of a free 2x2 block.
    ///      (The player's collider is about 0.9 units wide, so 2 tiles is the narrowest gap that is comfortable.)
    ///   2. Flood fill from each door with a 2x2 footprint (the player's collider plus margin): every other door,
    ///      every door's entry point, every enemy spawn point and (start room) the centre must be reachable.
    /// Tools > Dungeon > Validate Rooms (Levels 1-3) runs it on every level without building anything.
    /// </summary>
    public static class RoomValidator
    {
        private const float EntryInset = 2.5f; // RoomPrefabBuilder puts each door's entry point this far inside

        /// <summary>Problems with this room (empty = fine).</summary>
        public static List<string> Validate(RoomSpec spec)
        {
            var problems = new List<string>();
            int minX = -spec.Width / 2, maxX = spec.Width / 2 - 1;
            int minY = -spec.Height / 2, maxY = spec.Height / 2 - 1;

            bool Walkable(int x, int y) =>
                x >= minX && x <= maxX && y >= minY && y <= maxY && !RoomPrefabBuilder.IsWallCell(spec, x, y);
            // A footprint (x, y) is the 2x2 block with (x, y) as its bottom-left cell.
            bool Footprint(int x, int y) => Walkable(x, y) && Walkable(x + 1, y) && Walkable(x, y + 1) && Walkable(x + 1, y + 1);

            // 1. Narrow spots.
            var narrow = new List<Vector2Int>();
            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                    if (Walkable(x, y) && !Footprint(x - 1, y - 1) && !Footprint(x, y - 1) && !Footprint(x - 1, y) && !Footprint(x, y))
                        narrow.Add(new Vector2Int(x, y));
            if (narrow.Count > 0)
                problems.Add($"{narrow.Count} floor cell(s) in a gap narrower than 2 tiles: {Cells(narrow)}");

            // 2. Reachability from each door.
            var doorFootprints = new List<(string name, Vector2Int cell)>();
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.North)) doorFootprints.Add(("north door", new Vector2Int(-1, maxY - 1)));
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.South)) doorFootprints.Add(("south door", new Vector2Int(-1, minY)));
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.East)) doorFootprints.Add(("east door", new Vector2Int(maxX - 1, -1)));
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.West)) doorFootprints.Add(("west door", new Vector2Int(minX, -1)));

            var targets = new List<(string name, Vector2 point)>();
            float halfW = spec.Width * 0.5f, halfH = spec.Height * 0.5f;
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.North)) targets.Add(("north entry point", new Vector2(0f, halfH - 0.5f - EntryInset)));
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.South)) targets.Add(("south entry point", new Vector2(0f, -halfH + 0.5f + EntryInset)));
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.East)) targets.Add(("east entry point", new Vector2(halfW - 0.5f - EntryInset, 0f)));
            if (RoomPrefabBuilder.Has(spec.Doors, DoorDirection.West)) targets.Add(("west entry point", new Vector2(-halfW + 0.5f + EntryInset, 0f)));
            for (int i = 0; i < spec.Spawns.Length; i++)
                targets.Add(($"spawn {i + 1} {spec.Spawns[i]}", spec.Spawns[i]));
            if (spec.Type == RoomType.Start)
                targets.Add(("room centre (player start)", Vector2.zero));

            foreach (var (doorName, start) in doorFootprints)
            {
                if (!Footprint(start.x, start.y))
                {
                    problems.Add($"{doorName}: the doorway is blocked");
                    continue;
                }
                HashSet<Vector2Int> reached = Flood(start, Footprint);
                foreach (var (otherName, other) in doorFootprints)
                    if (other != start && !reached.Contains(other))
                        problems.Add($"{otherName} can't be reached from the {doorName}");
                foreach (var (targetName, point) in targets)
                    if (!Covers(reached, point))
                        problems.Add($"{targetName} can't be reached from the {doorName}");
            }
            return Distinct(problems);
        }

        /// <summary>Throws with every problem in these rooms (used by RoomPrefabBuilder.BuildAll).</summary>
        public static void ValidateOrThrow(IEnumerable<RoomSpec> specs, string level)
        {
            var report = new StringBuilder();
            foreach (RoomSpec spec in specs)
                foreach (string problem in Validate(spec))
                    report.AppendLine($"  {spec.Name}: {problem}");
            if (report.Length > 0)
                throw new System.InvalidOperationException(
                    $"[RoomValidator] {level}: rooms the player can't walk through (fix the room specs):\n{report}");
        }

        [MenuItem("Tools/Dungeon/Validate Rooms (Levels 1-3)")]
        public static void ValidateAllLevels()
        {
            int bad = 0;
            foreach (var (level, specs) in new[] { ("Level 1", Level1RoomBuilder.Specs()), ("Level 2", Level2RoomBuilder.Specs()),
                                                   ("Level 3", Level3RoomBuilder.Specs()) })
            {
                foreach (RoomSpec spec in specs)
                {
                    List<string> problems = Validate(spec);
                    bad += problems.Count;
                    foreach (string problem in problems)
                        Debug.LogError($"[RoomValidator] {level} {spec.Name}: {problem}");
                }
            }
            if (bad == 0)
                Debug.Log("[RoomValidator] Every room in Levels 1-3 is walkable: paths at least 2 tiles wide, every door, entry point and spawn reachable.");
        }

        private static HashSet<Vector2Int> Flood(Vector2Int start, System.Func<int, int, bool> footprint)
        {
            var reached = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                foreach (Vector2Int step in steps)
                {
                    Vector2Int n = c + step;
                    if (!reached.Contains(n) && footprint(n.x, n.y))
                    {
                        reached.Add(n);
                        queue.Enqueue(n);
                    }
                }
            }
            return reached;
        }

        /// <summary>True if a reached 2x2 footprint contains the cell of this point.</summary>
        private static bool Covers(HashSet<Vector2Int> reached, Vector2 point)
        {
            int cx = Mathf.FloorToInt(point.x), cy = Mathf.FloorToInt(point.y);
            return reached.Contains(new Vector2Int(cx, cy)) || reached.Contains(new Vector2Int(cx - 1, cy)) ||
                   reached.Contains(new Vector2Int(cx, cy - 1)) || reached.Contains(new Vector2Int(cx - 1, cy - 1));
        }

        private static string Cells(List<Vector2Int> cells)
        {
            var parts = new List<string>();
            for (int i = 0; i < cells.Count && i < 12; i++)
                parts.Add($"({cells[i].x},{cells[i].y})");
            return string.Join(" ", parts) + (cells.Count > 12 ? " ..." : "");
        }

        private static List<string> Distinct(List<string> list)
        {
            var seen = new HashSet<string>();
            var result = new List<string>();
            foreach (string s in list)
                if (seen.Add(s))
                    result.Add(s);
            return result;
        }
    }
}
