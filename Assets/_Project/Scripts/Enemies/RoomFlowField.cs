using System.Collections.Generic;
using Game.Dungeon;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Enemies
{
    /// <summary>
    /// The walkable grid of one room and a flow field toward a goal (the player), used by EnemyNavigator.
    ///
    /// Grid: built once from the room's wall tilemap (the Tilemap with a TilemapCollider2D). A node is a square of
    /// clearance x clearance tiles (2 = RoomValidator's 2x2 footprint) with no wall tile in it, and sits at the centre
    /// of that square. Nodes are one tile apart, so an enemy following them only uses gaps the player fits through.
    /// Tiles outside the room's bounds count as walls.
    ///
    /// Flow field: Compute(goal) runs Dijkstra from the goal's node over the free nodes, 8 directions (1 per straight
    /// step, sqrt 2 per diagonal), and a diagonal only when both straight neighbours are free (no corner cutting).
    /// TryStep(from) gives the centre of the neighbouring node with the lowest distance, which is where to walk next.
    /// </summary>
    public sealed class RoomFlowField
    {
        private const float Diagonal = 1.41421356f;
        private static readonly int[] Di = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] Dj = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly bool[] free;
        private readonly float[] distance;
        private readonly Vector2 firstNode; // centre of node (0, 0)
        private readonly float cell;
        private readonly Bounds bounds;
        private readonly Heap heap = new Heap();

        public Room Room { get; }
        public int Cols { get; }
        public int Rows { get; }
        public int Clearance { get; }
        /// <summary>The node the field flows to (-1 = no field yet).</summary>
        public int GoalNode { get; private set; } = -1;
        public Vector2 GoalPoint { get; private set; }
        public int FreeNodeCount { get; private set; }
        /// <summary>How many times the field was computed (for the gizmo and tests).</summary>
        public int Version { get; private set; }

        private RoomFlowField(Room room, int cols, int rows, int clearance, Vector2 firstNode, float cell, Bounds bounds)
        {
            Room = room;
            Cols = Mathf.Max(0, cols);
            Rows = Mathf.Max(0, rows);
            Clearance = clearance;
            this.firstNode = firstNode;
            this.cell = cell;
            this.bounds = bounds;
            free = new bool[Cols * Rows];
            distance = new float[Cols * Rows];
            for (int n = 0; n < distance.Length; n++)
                distance[n] = float.PositiveInfinity;
        }

        /// <summary>Builds the walkable grid of a room from its wall tilemap.</summary>
        public static RoomFlowField Build(Room room, int clearance)
        {
            clearance = Mathf.Max(1, clearance);
            Bounds b = room.WorldBounds;
            Tilemap walls = WallTilemap(room);
            if (walls == null)
            {
                // No tilemap: an open room on a 1-unit grid.
                int w = Mathf.RoundToInt(b.size.x), h = Mathf.RoundToInt(b.size.y);
                var open = new RoomFlowField(room, w - clearance + 1, h - clearance + 1, clearance,
                    (Vector2)b.min + Vector2.one * (clearance * 0.5f), 1f, b);
                for (int n = 0; n < open.free.Length; n++)
                    open.free[n] = true;
                return open.WithFreeCount();
            }

            float size = walls.layoutGrid != null ? walls.layoutGrid.cellSize.x : 1f;
            Vector3 inset = new Vector3(size * 0.25f, size * 0.25f, 0f);
            Vector3Int min = walls.WorldToCell(b.min + inset);
            Vector3Int max = walls.WorldToCell(b.max - inset);
            int cellsX = max.x - min.x + 1, cellsY = max.y - min.y + 1;
            var wall = new bool[Mathf.Max(0, cellsX), Mathf.Max(0, cellsY)];
            for (int x = 0; x < cellsX; x++)
                for (int y = 0; y < cellsY; y++)
                    wall[x, y] = walls.HasTile(new Vector3Int(min.x + x, min.y + y, 0));

            Vector2 corner = walls.CellToWorld(min);
            var field = new RoomFlowField(room, cellsX - clearance + 1, cellsY - clearance + 1, clearance,
                corner + Vector2.one * (clearance * 0.5f * size), size, b);
            for (int i = 0; i < field.Cols; i++)
                for (int j = 0; j < field.Rows; j++)
                {
                    bool ok = true;
                    for (int dx = 0; dx < clearance && ok; dx++)
                        for (int dy = 0; dy < clearance && ok; dy++)
                            ok = !wall[i + dx, j + dy];
                    field.free[j * field.Cols + i] = ok;
                }
            return field.WithFreeCount();
        }

        private RoomFlowField WithFreeCount()
        {
            int count = 0;
            foreach (bool f in free)
                if (f)
                    count++;
            FreeNodeCount = count;
            return this;
        }

        /// <summary>The solid tilemap of a room (its walls): a Tilemap with an enabled TilemapCollider2D.</summary>
        public static Tilemap WallTilemap(Room room)
        {
            foreach (TilemapCollider2D col in room.GetComponentsInChildren<TilemapCollider2D>(true))
                if (!col.isTrigger && col.TryGetComponent(out Tilemap map))
                    return map;
            return null;
        }

        // ---------- Nodes ----------

        public int NodeCount => free.Length;
        public bool IsFree(int node) => node >= 0 && node < free.Length && free[node];
        /// <summary>Path length (world units) from this node to the goal; infinity if it can't get there.</summary>
        public float DistanceOf(int node) => node >= 0 && node < distance.Length ? distance[node] : float.PositiveInfinity;
        public bool Reached(int node) => !float.IsInfinity(DistanceOf(node));
        public Vector2 Center(int node) => firstNode + new Vector2(node % Cols, node / Cols) * cell;
        public bool Contains(Vector2 point) => bounds.Contains(new Vector3(point.x, point.y, bounds.center.z));

        /// <summary>The node whose centre is closest to the point (free or not), or -1 outside the grid.</summary>
        public int NodeAt(Vector2 point)
        {
            int i = Mathf.RoundToInt((point.x - firstNode.x) / cell), j = Mathf.RoundToInt((point.y - firstNode.y) / cell);
            return i < 0 || j < 0 || i >= Cols || j >= Rows ? -1 : j * Cols + i;
        }

        /// <summary>
        /// The closest node to the point that is free (and, with mustBeReached, has a path to the goal), searching up
        /// to 'rings' nodes out; -1 if none.
        /// </summary>
        public int Nearest(Vector2 point, int rings, bool mustBeReached)
        {
            int ci = Mathf.RoundToInt((point.x - firstNode.x) / cell), cj = Mathf.RoundToInt((point.y - firstNode.y) / cell);
            for (int ring = 0; ring <= rings; ring++)
            {
                int best = -1;
                float bestDistance = float.MaxValue;
                for (int i = ci - ring; i <= ci + ring; i++)
                    for (int j = cj - ring; j <= cj + ring; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i - ci), Mathf.Abs(j - cj)) != ring || i < 0 || j < 0 || i >= Cols || j >= Rows)
                            continue;
                        int n = j * Cols + i;
                        if (!free[n] || (mustBeReached && float.IsInfinity(distance[n])))
                            continue;
                        float d = (Center(n) - point).sqrMagnitude;
                        if (d < bestDistance)
                        {
                            bestDistance = d;
                            best = n;
                        }
                    }
                if (best >= 0)
                    return best;
            }
            return -1;
        }

        /// <summary>Neighbour k (0-7) of a node that can be stepped to: free, and no wall corner cut. -1 if not.</summary>
        public int Neighbour(int node, int k)
        {
            int ci = node % Cols, cj = node / Cols;
            int i = ci + Di[k], j = cj + Dj[k];
            if (i < 0 || j < 0 || i >= Cols || j >= Rows)
                return -1;
            int next = j * Cols + i;
            if (!free[next])
                return -1;
            if (k >= 4 && (!free[cj * Cols + i] || !free[j * Cols + ci]))
                return -1; // diagonal past a wall corner
            return next;
        }

        /// <summary>The neighbour with the lowest distance, if it is lower than the node's own; else -1.</summary>
        public int BestNeighbour(int node)
        {
            if (!IsFree(node))
                return -1;
            int best = -1;
            float bestDistance = distance[node];
            for (int k = 0; k < 8; k++)
            {
                int next = Neighbour(node, k);
                if (next >= 0 && distance[next] < bestDistance)
                {
                    bestDistance = distance[next];
                    best = next;
                }
            }
            return best;
        }

        // ---------- Field ----------

        /// <summary>
        /// Points the field at the goal: Dijkstra from the free node nearest to it (within 'rings' nodes).
        /// Returns false if there is no free node near the goal (the field is then empty).
        /// </summary>
        public bool Compute(Vector2 goal, int rings)
        {
            GoalPoint = goal;
            int start = Nearest(goal, rings, false);
            for (int n = 0; n < distance.Length; n++)
                distance[n] = float.PositiveInfinity;
            GoalNode = start;
            Version++;
            if (start < 0)
                return false;

            distance[start] = 0f;
            heap.Clear();
            heap.Push(start, 0f);
            while (heap.Count > 0)
            {
                heap.Pop(out int current, out float d);
                if (d > distance[current])
                    continue; // stale entry
                for (int k = 0; k < 8; k++)
                {
                    int next = Neighbour(current, k);
                    if (next < 0)
                        continue;
                    float nd = d + (k >= 4 ? Diagonal : 1f) * cell;
                    if (nd >= distance[next])
                        continue;
                    distance[next] = nd;
                    heap.Push(next, nd);
                }
            }
            return true;
        }

        /// <summary>
        /// Where to walk next from this point: the centre of the lowest-distance neighbour of the point's node. An
        /// enemy off the grid (next to a wall) first walks to the nearest node with a path. At the goal node: the goal.
        /// False if no node near the point has a path to the goal.
        /// </summary>
        public bool TryStep(Vector2 from, int rings, out Vector2 waypoint)
        {
            waypoint = from;
            if (GoalNode < 0)
                return false;
            int node = NodeAt(from);
            if (!IsFree(node) || !Reached(node))
            {
                node = Nearest(from, rings, true);
                if (node < 0)
                    return false;
                waypoint = Center(node);
                return true;
            }
            if (node == GoalNode)
            {
                waypoint = GoalPoint;
                return true;
            }
            int next = BestNeighbour(node);
            waypoint = next >= 0 ? Center(next) : GoalPoint;
            return true;
        }

        /// <summary>Path length from the point to the goal (via its nearest reached node), or infinity.</summary>
        public float PathDistance(Vector2 from, int rings)
        {
            int node = Nearest(from, rings, true);
            return node < 0 ? float.PositiveInfinity : distance[node] + Vector2.Distance(from, Center(node));
        }

        /// <summary>A small binary min-heap of (node, priority), reused between computes.</summary>
        private sealed class Heap
        {
            private readonly List<(int node, float priority)> items = new List<(int, float)>(256);
            public int Count => items.Count;
            public void Clear() => items.Clear();

            public void Push(int node, float priority)
            {
                items.Add((node, priority));
                int i = items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (items[parent].priority <= items[i].priority)
                        break;
                    (items[parent], items[i]) = (items[i], items[parent]);
                    i = parent;
                }
            }

            public void Pop(out int node, out float priority)
            {
                (node, priority) = items[0];
                int last = items.Count - 1;
                items[0] = items[last];
                items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, smallest = i;
                    if (l < items.Count && items[l].priority < items[smallest].priority)
                        smallest = l;
                    if (r < items.Count && items[r].priority < items[smallest].priority)
                        smallest = r;
                    if (smallest == i)
                        break;
                    (items[smallest], items[i]) = (items[i], items[smallest]);
                    i = smallest;
                }
            }
        }
    }
}
