using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Finds a way around walls for chasing enemies (EnemyBase.ChaseDirection).
    ///   PathClear: can a circle of the enemy's size slide straight to the target? (Physics2D.CircleCast)
    ///   FindPath:  A* on a half-tile grid over the room. A grid point is free if no wall (LineOfSight.IsWall: a solid
    ///              collider that isn't damageable, so room walls, obstacles and closed doors) is within the enemy's radius.
    ///              Moves in 8 directions without cutting corners; the result is shortened to the fewest straight legs.
    /// Grids are cached per room and enemy size for GridLifetime seconds, so walls that appear mid-fight (ASSIST's
    /// partitions) are picked up soon after.
    /// </summary>
    public static class EnemyPathfinder
    {
        private const float Step = 0.5f;
        private const float GridLifetime = 1.5f;
        private const int MaxNodes = 40000;
        private const int SnapRings = 4;

        private static readonly Collider2D[] Overlaps = new Collider2D[16];
        private static readonly RaycastHit2D[] CastHits = new RaycastHit2D[16];
        private static readonly ContactFilter2D Solid = CreateFilter();
        private static readonly Dictionary<(int area, int radius), Grid> Grids = new Dictionary<(int, int), Grid>();

        private sealed class Grid
        {
            public Vector2 Min;
            public int Cols, Rows;
            public bool[] Free;
            public float BuiltAt;

            public Vector2 Node(int index) => new Vector2(Min.x + (index % Cols + 0.5f) * Step, Min.y + (index / Cols + 0.5f) * Step);
        }

        /// <summary>True if a circle of this radius can move straight from 'from' to 'to' without touching a wall.</summary>
        public static bool PathClear(Vector2 from, Vector2 to, float radius, Transform self = null, Transform target = null)
        {
            Vector2 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.01f)
                return true;
            int count = Physics2D.CircleCast(from, radius, delta / distance, Solid, CastHits, distance);
            for (int i = 0; i < count && i < CastHits.Length; i++)
            {
                Collider2D col = CastHits[i].collider;
                if (col == null || col.isTrigger)
                    continue;
                if ((self != null && col.transform.IsChildOf(self)) || (target != null && col.transform.IsChildOf(target)))
                    continue;
                if (LineOfSight.IsWall(col))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Fills 'path' with waypoints from 'from' to 'to' (the last one is 'to') that go around walls inside 'area'.
        /// areaKey identifies the area for caching (e.g. the room's instance ID; 0 = don't cache).
        /// Returns false (and leaves the path empty) when there's no way through.
        /// </summary>
        public static bool FindPath(Vector2 from, Vector2 to, float radius, Bounds area, int areaKey, List<Vector2> path,
                                    Transform self = null, Transform target = null)
        {
            path.Clear();
            Grid grid = GetGrid(area, areaKey, radius);
            if (grid == null)
                return false;
            int start = NearestFree(grid, from), goal = NearestFree(grid, to);
            if (start < 0 || goal < 0)
                return false;
            if (!AStar(grid, start, goal, out List<int> nodes))
                return false;

            // Shorten: from each point, jump to the furthest later point that can be reached in a straight line.
            var points = new List<Vector2>(nodes.Count + 1);
            foreach (int n in nodes)
                points.Add(grid.Node(n));
            points.Add(to);
            Vector2 current = from;
            int i = 0;
            while (i < points.Count)
            {
                int furthest = i;
                for (int j = points.Count - 1; j > i; j--)
                    if (PathClear(current, points[j], radius, self, target))
                    {
                        furthest = j;
                        break;
                    }
                path.Add(points[furthest]);
                current = points[furthest];
                i = furthest + 1;
            }
            return path.Count > 0;
        }

        // ---------- Grid ----------

        private static Grid GetGrid(Bounds area, int areaKey, float radius)
        {
            var key = (areaKey, Mathf.RoundToInt(radius * 20f));
            float now = Time.time;
            if (areaKey != 0 && Grids.TryGetValue(key, out Grid cached) && now - cached.BuiltAt < GridLifetime)
                return cached;

            int cols = Mathf.CeilToInt(area.size.x / Step), rows = Mathf.CeilToInt(area.size.y / Step);
            if (cols <= 0 || rows <= 0 || cols * rows > MaxNodes)
                return null;
            var grid = new Grid { Min = area.min, Cols = cols, Rows = rows, Free = new bool[cols * rows], BuiltAt = now };
            for (int n = 0; n < grid.Free.Length; n++)
                grid.Free[n] = IsFree(grid.Node(n), radius);

            if (areaKey != 0)
            {
                if (Grids.Count > 64)
                    Grids.Clear(); // old rooms and levels; cheap to rebuild
                Grids[key] = grid;
            }
            return grid;
        }

        private static bool IsFree(Vector2 point, float radius)
        {
            int count = Physics2D.OverlapCircle(point, radius, Solid, Overlaps);
            for (int k = 0; k < count && k < Overlaps.Length; k++)
                if (LineOfSight.IsWall(Overlaps[k]))
                    return false;
            return true;
        }

        /// <summary>The free node closest to the point (searching a few rings out), or -1.</summary>
        private static int NearestFree(Grid g, Vector2 point)
        {
            int ci = Mathf.FloorToInt((point.x - g.Min.x) / Step), cj = Mathf.FloorToInt((point.y - g.Min.y) / Step);
            for (int ring = 0; ring <= SnapRings; ring++)
            {
                int best = -1;
                float bestDistance = float.MaxValue;
                for (int i = ci - ring; i <= ci + ring; i++)
                    for (int j = cj - ring; j <= cj + ring; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i - ci), Mathf.Abs(j - cj)) != ring || i < 0 || j < 0 || i >= g.Cols || j >= g.Rows)
                            continue;
                        int n = j * g.Cols + i;
                        if (!g.Free[n])
                            continue;
                        float d = (g.Node(n) - point).sqrMagnitude;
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

        // ---------- A* ----------

        private static readonly int[] Di = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] Dj = { 0, 0, 1, -1, 1, -1, 1, -1 };
        private const float Diagonal = 1.41421356f;

        private static bool AStar(Grid g, int start, int goal, out List<int> result)
        {
            result = null;
            int size = g.Free.Length;
            var cost = new float[size];
            var came = new int[size];
            var closed = new bool[size];
            for (int n = 0; n < size; n++)
            {
                cost[n] = float.MaxValue;
                came[n] = -1;
            }
            var open = new MinHeap();
            cost[start] = 0f;
            open.Push(start, Heuristic(g, start, goal));

            while (open.Count > 0)
            {
                int current = open.Pop();
                if (current == goal)
                {
                    result = new List<int>();
                    for (int n = goal; n != -1; n = came[n])
                        result.Add(n);
                    result.Reverse();
                    return true;
                }
                if (closed[current])
                    continue;
                closed[current] = true;

                int ci = current % g.Cols, cj = current / g.Cols;
                for (int k = 0; k < 8; k++)
                {
                    int i = ci + Di[k], j = cj + Dj[k];
                    if (i < 0 || j < 0 || i >= g.Cols || j >= g.Rows)
                        continue;
                    int next = j * g.Cols + i;
                    if (closed[next] || !g.Free[next])
                        continue;
                    // Diagonals only when both sides are open, so the enemy never cuts a wall corner.
                    if (k >= 4 && (!g.Free[cj * g.Cols + i] || !g.Free[j * g.Cols + ci]))
                        continue;
                    float step = cost[current] + (k >= 4 ? Diagonal : 1f);
                    if (step >= cost[next])
                        continue;
                    cost[next] = step;
                    came[next] = current;
                    open.Push(next, step + Heuristic(g, next, goal));
                }
            }
            return false;
        }

        /// <summary>Octile distance in grid steps.</summary>
        private static float Heuristic(Grid g, int a, int b)
        {
            int dx = Mathf.Abs(a % g.Cols - b % g.Cols), dy = Mathf.Abs(a / g.Cols - b / g.Cols);
            return Mathf.Max(dx, dy) + (Diagonal - 1f) * Mathf.Min(dx, dy);
        }

        /// <summary>A small binary heap of (node, priority).</summary>
        private sealed class MinHeap
        {
            private readonly List<(int node, float priority)> items = new List<(int, float)>();
            public int Count => items.Count;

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

            public int Pop()
            {
                int top = items[0].node;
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
                return top;
            }
        }

        private static ContactFilter2D CreateFilter()
        {
            var f = new ContactFilter2D();
            f.useTriggers = false;
            f.SetLayerMask(Physics2D.DefaultRaycastLayers);
            return f;
        }
    }
}
