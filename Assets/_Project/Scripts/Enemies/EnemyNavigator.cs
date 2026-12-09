using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Flow-field pathing for enemies (playtest feedback: enemies got stuck on walls and pillars).
    ///   - Each room gets a walkable grid from its wall tilemap the first time the player enters it (RoomFlowField,
    ///     2x2 clearance like RoomValidator), so enemies only route through gaps they fit through.
    ///   - Only the active room (the last GameEvents.RoomEntered) has a flow field toward the player's tile; it is
    ///     recomputed every EnemyNavigationData.RefreshInterval seconds (when the player's node changed).
    ///   - EnemyBase.ChaseDirection asks TryChaseDirection: straight at the player with a clear line of sight
    ///     (Linecast against walls; optionally also along the body's edges), else toward the lowest-distance
    ///     neighbouring node.
    ///   - Separation: a light push away from nearby enemies.
    ///   - Stuck fallbacks (EnemyBase) are counted here (StuckFallbacks) for the smoke test.
    /// One per level scene (Build Playable Scenes adds it with Data/Enemies/EnemyNavigation.asset); a scene without one
    /// gets one with default settings the first time an enemy asks.
    /// Editor: Tools > Enemies > Show Flow Field draws the active field's arrows in the Scene view.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EnemyNavigator : MonoBehaviour
    {
        [SerializeField] private EnemyNavigationData settings;

        private static EnemyNavigator current;
        private static readonly List<EnemyBase> Enemies = new List<EnemyBase>();
        private static readonly Dictionary<string, int> StuckByEnemy = new Dictionary<string, int>();

        private readonly Dictionary<Room, RoomFlowField> fields = new Dictionary<Room, RoomFlowField>();
        private RoomFlowField active;
        private float nextRefresh;
        private int lastGoalNode = -2;

        /// <summary>The scene's navigator (made with default settings if the scene has none). Null outside Play.</summary>
        public static EnemyNavigator Instance
        {
            get
            {
                if (current == null && Application.isPlaying && !quitting)
                    current = new GameObject("EnemyNavigator (default settings)").AddComponent<EnemyNavigator>();
                return current;
            }
        }

        private static bool quitting;

        /// <summary>Stuck fallbacks since the game started (every enemy, every room).</summary>
        public static int StuckFallbacks { get; private set; }
        public static IReadOnlyDictionary<string, int> StuckFallbacksByEnemy => StuckByEnemy;

        public EnemyNavigationData Settings => settings;
        public Room ActiveRoom => active != null ? active.Room : null;
        public RoomFlowField ActiveField => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            quitting = false;
            Enemies.Clear();
            StuckByEnemy.Clear();
            StuckFallbacks = 0;
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
        }

        private static void HandleQuitting() => quitting = true;

        private void Awake()
        {
            current = this; // the newest wins (a level that is loading replaces the one being unloaded)
            if (settings == null)
                settings = ScriptableObject.CreateInstance<EnemyNavigationData>();
        }

        private void OnEnable() => GameEvents.RoomEntered += HandleRoomEntered;
        private void OnDisable() => GameEvents.RoomEntered -= HandleRoomEntered;

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        private void HandleRoomEntered(GameObject roomObject)
        {
            if (roomObject != null && roomObject.TryGetComponent(out Room room))
                SetActiveRoom(room);
        }

        /// <summary>Makes this room's field the one enemies follow (built the first time) and points it at the player now.</summary>
        public RoomFlowField SetActiveRoom(Room room)
        {
            active = room != null ? FieldFor(room) : null;
            RequestRefresh();
            Refresh();
            return active;
        }

        /// <summary>The room's walkable grid (cached; built from its wall tilemap the first time).</summary>
        public RoomFlowField FieldFor(Room room)
        {
            if (room == null)
                return null;
            if (!fields.TryGetValue(room, out RoomFlowField field) || field == null)
            {
                field = RoomFlowField.Build(room, settings.ClearanceTiles);
                fields[room] = field;
            }
            return field;
        }

        /// <summary>Recompute the field on the next update even if the player hasn't changed node.</summary>
        public void RequestRefresh()
        {
            nextRefresh = 0f;
            lastGoalNode = -2;
        }

        private void Update()
        {
            if (active != null && Time.time >= nextRefresh)
                Refresh();
        }

        private void Refresh()
        {
            nextRefresh = Time.time + settings.RefreshInterval;
            if (active == null || active.Room == null)
            {
                active = null;
                return;
            }
            Transform player = PlayerLocator.PlayerTransform;
            if (player == null)
                return;
            Vector2 goal = player.position;
            int node = active.Nearest(goal, settings.SnapRings, false);
            if (node == lastGoalNode && node >= 0)
                return; // same tile: the field is still right
            lastGoalNode = node;
            active.Compute(goal, settings.SnapRings);
        }

        // ---------- Steering (EnemyBase) ----------

        /// <summary>
        /// Which way a chasing enemy should walk: straight at the target with a clear line of sight, else along the
        /// active room's flow field. False when no field covers the enemy (EnemyBase then uses its own fallback).
        /// </summary>
        public bool TryChaseDirection(Vector2 from, Vector2 to, float radius, Transform self, Transform target, out Vector2 direction)
        {
            Vector2 straight = to - from;
            direction = straight.sqrMagnitude > 0.0001f ? straight.normalized : Vector2.zero;
            if (StraightClear(from, to, radius, self, target))
                return true;
            if (active == null || !active.Contains(from) || active.GoalNode < 0)
                return false;
            if (!active.TryStep(from, settings.SnapRings, out Vector2 waypoint))
                return false;
            Vector2 d = waypoint - from;
            if (d.sqrMagnitude > 0.0001f)
                direction = d.normalized;
            return true;
        }

        /// <summary>True if no wall is on the line to the target (and, if set, on lines along the body's edges).</summary>
        public bool StraightClear(Vector2 from, Vector2 to, float radius, Transform self, Transform target)
        {
            if (!LineOfSight.Clear(from, to, self, target))
                return false;
            Vector2 d = to - from;
            if (!settings.BodyWidthLineOfSight || radius <= 0f || d.sqrMagnitude < 0.0001f)
                return true;
            Vector2 side = new Vector2(-d.y, d.x).normalized * (radius * settings.BodyWidthFraction);
            return LineOfSight.Clear(from + side, to + side, self, target) && LineOfSight.Clear(from - side, to - side, self, target);
        }

        // ---------- Separation ----------

        internal static void Register(EnemyBase enemy)
        {
            if (!Enemies.Contains(enemy))
                Enemies.Add(enemy);
        }

        internal static void Unregister(EnemyBase enemy) => Enemies.Remove(enemy);

        /// <summary>
        /// A light push away from nearby enemies, as a fraction of move speed (0..SeparationStrength): bodies closer
        /// than their radii plus SeparationGap push apart, harder the closer they are.
        /// </summary>
        public Vector2 Separation(EnemyBase self, Vector2 position, float radius)
        {
            if (settings.SeparationStrength <= 0f)
                return Vector2.zero;
            Vector2 push = Vector2.zero;
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                EnemyBase other = Enemies[i];
                if (other == null)
                {
                    Enemies.RemoveAt(i);
                    continue;
                }
                if (other == self || !other.isActiveAndEnabled || other.IsDeadForNavigation)
                    continue;
                Vector2 away = position - other.NavigationPosition;
                float reach = radius + other.NavigationRadius + settings.SeparationGap;
                float distance = away.magnitude;
                if (distance >= reach)
                    continue;
                if (distance < 0.001f)
                    away = Random.insideUnitCircle; // exactly on top of each other: any way out
                push += away.normalized * (1f - distance / reach);
            }
            return Vector2.ClampMagnitude(push, 1f) * settings.SeparationStrength;
        }

        // ---------- Stuck fallback count ----------

        /// <summary>Counts a stuck fallback (EnemyBase) and recomputes the field on the next update.</summary>
        public void ReportStuck(string enemyName)
        {
            StuckFallbacks++;
            StuckByEnemy.TryGetValue(enemyName, out int n);
            StuckByEnemy[enemyName] = n + 1;
            RequestRefresh();
        }

        // ---------- Editor debug: the field's arrows in the Scene view ----------

#if UNITY_EDITOR
        public const string ShowFieldPref = "Game.Enemies.ShowFlowField";

        private void OnDrawGizmos()
        {
            if (active == null || !UnityEditor.EditorPrefs.GetBool(ShowFieldPref, false))
                return;
            float far = 1f;
            for (int n = 0; n < active.NodeCount; n++)
                if (active.Reached(n))
                    far = Mathf.Max(far, active.DistanceOf(n));
            for (int n = 0; n < active.NodeCount; n++)
            {
                Vector2 c = active.Center(n);
                if (!active.IsFree(n))
                {
                    Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
                    Gizmos.DrawWireCube(c, Vector3.one * 0.15f);
                    continue;
                }
                if (!active.Reached(n))
                    continue;
                Gizmos.color = Color.Lerp(Color.green, Color.cyan, active.DistanceOf(n) / far);
                int next = active.BestNeighbour(n);
                if (next < 0)
                {
                    Gizmos.DrawWireSphere(c, 0.2f); // the goal
                    continue;
                }
                Vector2 dir = (active.Center(next) - c).normalized * 0.4f;
                Vector2 tip = c + dir;
                Gizmos.DrawLine(c - dir * 0.5f, tip);
                Vector2 back = -dir * 0.45f;
                Gizmos.DrawLine(tip, tip + (Vector2)(Quaternion.Euler(0f, 0f, 30f) * back));
                Gizmos.DrawLine(tip, tip + (Vector2)(Quaternion.Euler(0f, 0f, -30f) * back));
            }
        }
#endif
    }
}
