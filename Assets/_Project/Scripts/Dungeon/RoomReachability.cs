using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// Runtime check that a placed room can be walked by a circle of the given radius (the player's collider):
    /// a flood fill on a half-tile grid from each door's entry point, where a grid point is free if no wall
    /// (solid collider that isn't damageable and isn't a door) is within the radius. Every other door's entry point
    /// and every enemy spawn point must be reached. The smoke test runs it on every room of every level; the room
    /// builders check the same thing on the tile data before building (RoomValidator, editor only).
    /// </summary>
    public static class RoomReachability
    {
        private const float Step = 0.5f;
        private static readonly Collider2D[] Hits = new Collider2D[16];

        /// <summary>What can't be reached (empty = the room is fine).</summary>
        public static List<string> Check(Room room, float radius)
        {
            var problems = new List<string>();
            Bounds b = room.WorldBounds;
            int cols = Mathf.CeilToInt(b.size.x / Step), rows = Mathf.CeilToInt(b.size.y / Step);
            var free = new bool[cols, rows];
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                    free[i, j] = IsFree(Node(b, i, j), radius);

            var targets = new List<(string name, Vector2 point)>();
            foreach (Door door in room.Doors)
                if (door != null && door.EntryPoint != null)
                    targets.Add(($"{door.Direction} door entry", door.EntryPoint.position));
            for (int k = 0; k < room.EnemySpawnPoints.Count; k++)
                if (room.EnemySpawnPoints[k] != null)
                    targets.Add(($"spawn {k + 1}", room.EnemySpawnPoints[k].position));

            foreach (Door door in room.Doors)
            {
                if (door == null || door.EntryPoint == null)
                    continue;
                Vector2Int? start = NearestFree(b, free, door.EntryPoint.position);
                if (start == null)
                {
                    problems.Add($"{door.Direction} door: no room to stand at its entry point");
                    continue;
                }
                bool[,] reached = Flood(free, start.Value);
                foreach (var (name, point) in targets)
                {
                    Vector2Int? node = NearestFree(b, free, point);
                    if (node == null || !reached[node.Value.x, node.Value.y])
                        problems.Add($"{name} can't be reached from the {door.Direction} door");
                }
            }
            return problems;
        }

        /// <summary>
        /// Can a circle of this radius walk from the room's first door entry to this point (something lying there, e.g.
        /// Employee 4472's note)? Uses the same half-tile flood fill as Check.
        /// </summary>
        public static bool Reaches(Room room, Vector2 point, float radius)
        {
            if (room == null)
                return false;
            Bounds b = room.WorldBounds;
            if (point.x < b.min.x || point.x > b.max.x || point.y < b.min.y || point.y > b.max.y)
                return false;
            int cols = Mathf.CeilToInt(b.size.x / Step), rows = Mathf.CeilToInt(b.size.y / Step);
            var free = new bool[cols, rows];
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                    free[i, j] = IsFree(Node(b, i, j), radius);
            Vector2Int? target = NearestFree(b, free, point);
            if (target == null)
                return false;
            // From a door the player comes through (a connected one), else any door.
            for (int pass = 0; pass < 2; pass++)
                foreach (Door door in room.Doors)
                {
                    if (door == null || door.EntryPoint == null || (pass == 0 && !door.IsConnected))
                        continue;
                    Vector2Int? start = NearestFree(b, free, door.EntryPoint.position);
                    if (start != null)
                        return Flood(free, start.Value)[target.Value.x, target.Value.y];
                }
            return false;
        }

        private static Vector2 Node(Bounds b, int i, int j) =>
            new Vector2(b.min.x + (i + 0.5f) * Step, b.min.y + (j + 0.5f) * Step);

        private static bool IsFree(Vector2 point, float radius)
        {
            int count = Physics2D.OverlapCircle(point, radius, ContactFilter2D.noFilter, Hits);
            for (int k = 0; k < count && k < Hits.Length; k++)
            {
                Collider2D col = Hits[k];
                if (col == null || col.isTrigger || col.GetComponentInParent<IDamageable>() != null || col.GetComponentInParent<Door>() != null)
                    continue;
                return false;
            }
            return true;
        }

        /// <summary>The free grid point closest to this point, within one step; null if none.</summary>
        private static Vector2Int? NearestFree(Bounds b, bool[,] free, Vector2 point)
        {
            int ci = Mathf.FloorToInt((point.x - b.min.x) / Step), cj = Mathf.FloorToInt((point.y - b.min.y) / Step);
            Vector2Int? best = null;
            float bestDistance = float.MaxValue;
            for (int i = ci - 1; i <= ci + 1; i++)
                for (int j = cj - 1; j <= cj + 1; j++)
                {
                    if (i < 0 || j < 0 || i >= free.GetLength(0) || j >= free.GetLength(1) || !free[i, j])
                        continue;
                    float d = (Node(b, i, j) - point).sqrMagnitude;
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = new Vector2Int(i, j);
                    }
                }
            return best;
        }

        private static bool[,] Flood(bool[,] free, Vector2Int start)
        {
            int cols = free.GetLength(0), rows = free.GetLength(1);
            var reached = new bool[cols, rows];
            var queue = new Queue<Vector2Int>();
            reached[start.x, start.y] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                Visit(c.x + 1, c.y);
                Visit(c.x - 1, c.y);
                Visit(c.x, c.y + 1);
                Visit(c.x, c.y - 1);
            }
            return reached;

            void Visit(int i, int j)
            {
                if (i < 0 || j < 0 || i >= cols || j >= rows || reached[i, j] || !free[i, j])
                    return;
                reached[i, j] = true;
                queue.Enqueue(new Vector2Int(i, j));
            }
        }
    }
}
