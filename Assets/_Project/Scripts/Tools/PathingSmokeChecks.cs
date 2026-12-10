using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Enemies;
using Game.Meta;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// Smoke test for enemy pathing (playtest feedback: enemies stuck on walls and pillars). For one level:
    /// every room template (start, combat templates, fragment and boss rooms) is placed far from the floor, the
    /// player is put where the most of the room is hidden behind walls or pillars, and every enemy type of the level
    /// (the floor's enemy pool, the summoners' minions, the elite pool) is spawned at a spot with no line of sight to
    /// the player. Each must reach the player within its time limit (about 2.5x its path length at its speed, plus
    /// a few seconds): within attack range with a line of sight (summoners: within attack range, they summon
    /// through walls). Reached enemies are removed at once, so nothing attacks or explodes.
    /// Runs at TimeScale x game speed; restores the player, the time scale and the active room afterwards.
    /// </summary>
    public sealed class PathingSmokeChecks
    {
        private const float TimeScale = 3f;
        private const float MinPath = 4f;          // spawn at least this far (path length) from the player
        private const float MaxPath = 24f;         // ...and at most this far
        private const float SpawnSpacing = 1.8f;   // between spawn spots
        private const float LimitBase = 4f;        // time limit = LimitBase + LimitPerPath x path / speed
        private const float LimitPerPath = 2.5f;
        private const float LimitMin = 8f, LimitMax = 45f;
        private static readonly Vector2 Origin = new Vector2(2000f, 2000f); // far from every floor

        private readonly System.Action<bool, string> check;
        private readonly System.Action<string> log;
        private bool stuckChecked;

        /// <summary>Stuck fallbacks this check caused on purpose (pinned enemies), so the run total can leave them out.</summary>
        public static int ForcedStuckFallbacks { get; private set; }

        public PathingSmokeChecks(System.Action<bool, string> check, System.Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        private sealed class Trial
        {
            public string Room;
            public string Enemy;
            public EnemyBase Ai;
            public bool Hidden;
            public float Path;
            public float Limit;
            public float Started;
            public float Took = -1f;
        }

        public IEnumerator Run(string tag, FloorData floor)
        {
            GameObject player = PlayerLocator.Player;
            EnemyNavigator navigator = EnemyNavigator.Instance;
            if (floor == null || player == null || navigator == null)
            {
                check(false, $"{tag} pathing: floor, player and navigator present");
                yield break;
            }

            // Every room of the level: this floor's start, combat templates and fragment room, then the start and end room
            // of each of the level's floors (landing, exit room, antechamber, boss room).
            var levelRooms = new List<GameObject>();
            for (FloorData f = floor; f != null && f.LevelNumber == floor.LevelNumber; f = f.NextFloor)
            {
                levelRooms.Add(f.StartRoom);
                levelRooms.Add(f.EndRoom);
            }
            List<GameObject> rooms = new[] { floor.StartRoom }.Concat(floor.RoomTemplates).Concat(new[] { floor.FragmentRoom })
                .Concat(levelRooms).Where(r => r != null).Distinct().ToList();
            // Stationary enemies (MoveSpeed 0, e.g. the CAPTCHA Turret) never walk anywhere: nothing to path.
            List<GameObject> stationary = WithMinions(floor.EnemyPool).Concat(floor.EliteEnemyPool).Where(Stationary).Distinct().ToList();
            List<GameObject> regular = WithMinions(floor.EnemyPool).Where(e => !Stationary(e)).ToList();
            List<GameObject> elites = floor.EliteEnemyPool.Where(e => e != null && !Stationary(e)).Distinct().ToList();
            log($"{tag} pathing: {rooms.Count} rooms x {regular.Count} enemy types + {elites.Count} elites: " +
                string.Join(", ", regular.Concat(elites).Select(e => e.name)) +
                (stationary.Count > 0 ? $" (stationary, not walked: {string.Join(", ", stationary.Select(e => e.name))})" : ""));

            var body = player.GetComponent<Rigidbody2D>();
            RigidbodyConstraints2D constraints = body != null ? body.constraints : RigidbodyConstraints2D.None;
            Vector3 home = player.transform.position;
            Room homeRoom = navigator.ActiveRoom;
            int stuckBefore = EnemyNavigator.StuckFallbacks, forcedBefore = ForcedStuckFallbacks;

            if (body != null)
                body.constraints = RigidbodyConstraints2D.FreezeAll; // enemies can't shove the player around
            Time.timeScale = TimeScale;

            var trials = new List<Trial>();
            int roomIndex = 0;
            foreach (GameObject prefab in rooms)
            {
                Vector2 at = Origin + new Vector2(roomIndex++ * 80f, 0f);
                yield return TestRoom(tag, prefab, at, regular, elites, player, navigator, trials);
            }

            // Not the scale it started at: a hit-stop (an earlier check hitting an enemy) may have been slowing time then,
            // and it has ended since. Put back the game's own speed.
            Time.timeScale = GamePause.IsPaused ? 0f : GamePause.NormalTimeScale;
            if (body != null)
                body.constraints = constraints;
            Place(player, home);
            navigator.SetActiveRoom(homeRoom);
            Physics2D.SyncTransforms();

            List<Trial> failed = trials.Where(t => t.Took < 0f).ToList();
            foreach (Trial t in failed)
                log($"{tag} pathing: FAILED {t.Enemy} in {t.Room} ({(t.Hidden ? "hidden" : "in the open")}, path {t.Path:0.0}, " +
                    $"limit {t.Limit:0.0} s, ended {(t.Ai != null ? Vector2.Distance(t.Ai.transform.position, player.transform.position) : -1f):0.0} from the player)");
            int hidden = trials.Count(t => t.Hidden);
            float worst = trials.Where(t => t.Took >= 0f).Select(t => t.Took / t.Limit).DefaultIfEmpty(0f).Max();
            check(trials.Count > 0 && failed.Count == 0,
                $"{tag} pathing: every enemy type reached the player in all {rooms.Count} rooms " +
                $"({trials.Count - failed.Count}/{trials.Count} spawns, {hidden} behind walls; slowest used {worst:P0} of its limit)");
            log($"{tag} pathing: stuck fallbacks during these checks: {EnemyNavigator.StuckFallbacks - stuckBefore - (ForcedStuckFallbacks - forcedBefore)}" +
                $" (plus {ForcedStuckFallbacks - forcedBefore} forced by the pinned-enemy check)");
        }

        private IEnumerator TestRoom(string tag, GameObject prefab, Vector2 at, List<GameObject> regular, List<GameObject> elites,
                                     GameObject player, EnemyNavigator navigator, List<Trial> trials)
        {
            // Placed inactive so the room's own logic (locking, RoomEntered, waves) stays off.
            var holder = new GameObject($"[PathingTest] {prefab.name}");
            holder.SetActive(false);
            GameObject instance = Object.Instantiate(prefab, at, Quaternion.identity, holder.transform);
            var room = instance.GetComponent<Room>();
            if (room != null)
                room.enabled = false;
            foreach (RoomEntryTrigger trigger in instance.GetComponentsInChildren<RoomEntryTrigger>(true))
                trigger.enabled = false;
            holder.SetActive(true);
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();

            RoomFlowField field = room != null ? navigator.FieldFor(room) : null;
            if (field == null || field.FreeNodeCount == 0)
            {
                check(false, $"{tag} pathing: {prefab.name} has a walkable grid");
                Object.Destroy(holder);
                yield break;
            }

            Vector2 spot = PlayerSpot(field);
            Place(player, spot);
            Physics2D.SyncTransforms();
            navigator.SetActiveRoom(room);
            int before = trials.Count;
            foreach (List<GameObject> batch in new[] { regular, elites })
            {
                if (batch.Count == 0)
                    continue;
                List<(Vector2 point, bool hidden, float path)> spots = SpawnSpots(field, spot, batch.Count);
                var running = new List<Trial>();
                for (int i = 0; i < batch.Count && i < spots.Count; i++)
                {
                    GameObject enemy = Object.Instantiate(batch[i], spots[i].point, Quaternion.identity, instance.transform);
                    var ai = enemy.GetComponent<EnemyBase>();
                    if (ai == null)
                    {
                        Object.Destroy(enemy);
                        continue;
                    }
                    ai.SetHomeRoom(instance);
                    float speed = ai.Data != null ? Mathf.Max(0.5f, ai.Data.MoveSpeed) : 1f;
                    running.Add(new Trial
                    {
                        Room = prefab.name, Enemy = batch[i].name, Ai = ai, Hidden = spots[i].hidden, Path = spots[i].path,
                        Limit = Mathf.Clamp(LimitBase + LimitPerPath * spots[i].path / speed, LimitMin, LimitMax),
                        Started = Time.time,
                    });
                }
                trials.AddRange(running);

                while (running.Any(t => t.Took < 0f && Time.time - t.Started < t.Limit))
                {
                    yield return null;
                    foreach (Trial t in running)
                    {
                        if (t.Took >= 0f || t.Ai == null)
                            continue;
                        if (Reached(t.Ai, player))
                        {
                            t.Took = Time.time - t.Started;
                            Object.Destroy(t.Ai.gameObject);
                        }
                    }
                }
                // Anything left (timed out, minions the summoner made) goes before the next batch.
                foreach (EnemyBase left in instance.GetComponentsInChildren<EnemyBase>())
                    Object.Destroy(left.gameObject);
                yield return null;
            }

            if (!stuckChecked && regular.Count > 0 && trials.Skip(before).Any(t => t.Hidden))
            {
                stuckChecked = true;
                yield return CheckStuckFallback(tag, instance, field, spot, regular[0], player);
            }

            List<Trial> mine = trials.Skip(before).ToList();
            log($"{tag} pathing: {prefab.name}: {mine.Count(t => t.Took >= 0f)}/{mine.Count} reached " +
                $"({mine.Count(t => t.Hidden)} behind walls), slowest {mine.Where(t => t.Took >= 0f).Select(t => t.Took).DefaultIfEmpty(0f).Max():0.0} s");
            Object.Destroy(holder);
            yield return null;
        }

        /// <summary>
        /// The stuck fallback works: an enemy pinned in place while it walks toward the player is counted as stuck and
        /// nudged within StuckTime plus a little.
        /// </summary>
        private IEnumerator CheckStuckFallback(string tag, GameObject instance, RoomFlowField field, Vector2 playerSpot,
                                               GameObject prefab, GameObject player)
        {
            List<(Vector2 point, bool hidden, float path)> spots = SpawnSpots(field, playerSpot, 1);
            if (spots.Count == 0)
                yield break;
            GameObject enemy = Object.Instantiate(prefab, spots[0].point, Quaternion.identity, instance.transform);
            var ai = enemy.GetComponent<EnemyBase>();
            var rb = enemy.GetComponent<Rigidbody2D>();
            ai.SetHomeRoom(instance);
            float until = Time.time + 3f;
            while (ai.CurrentState != EnemyBase.State.Chase && Time.time < until)
                yield return null;
            int before = EnemyNavigator.StuckFallbacks;
            rb.constraints = RigidbodyConstraints2D.FreezeAll; // walking, but going nowhere
            float stuckTime = EnemyNavigator.Instance.Settings.StuckTime;
            until = Time.time + stuckTime * 2f + 0.5f;
            while (EnemyNavigator.StuckFallbacks == before && Time.time < until)
                yield return new WaitForFixedUpdate();
            int caused = EnemyNavigator.StuckFallbacks - before;
            ForcedStuckFallbacks += caused;
            check(caused > 0, $"{tag} pathing: an enemy pinned in place while chasing counts as stuck within " +
                              $"{stuckTime * 2f + 0.5f:0.0} s ({caused} fallback)");
            Object.Destroy(enemy);
            yield return null;
        }

        private static bool Stationary(GameObject prefab) =>
            prefab != null && prefab.TryGetComponent(out EnemyBase ai) && ai.Data != null && ai.Data.MoveSpeed <= 0f;

        /// <summary>Summoners' melee and ranged minions are enemy types too.</summary>
        private static List<GameObject> WithMinions(IReadOnlyList<GameObject> pool)
        {
            var list = new List<GameObject>();
            foreach (GameObject enemy in pool)
            {
                if (enemy == null)
                    continue;
                list.Add(enemy);
                if (enemy.TryGetComponent(out SummonerEnemy summoner))
                {
                    list.Add(summoner.MinionPrefab);
                    list.Add(summoner.RangedMinionPrefab);
                }
            }
            return list.Where(e => e != null).Distinct().ToList();
        }

        /// <summary>
        /// "Reached": within attack range with a clear line (summoners only need the range: they summon through walls),
        /// or touching the player.
        /// </summary>
        private static bool Reached(EnemyBase ai, GameObject player)
        {
            if (ai.Data == null)
                return false;
            Vector2 from = ai.transform.position, to = player.transform.position;
            float distance = Vector2.Distance(from, to);
            if (ai.Data.Role == EnemyRole.Summoner)
                return distance <= ai.Data.AttackRange;
            float touching = ai.NavigationRadius + 0.45f + 0.35f; // enemy body + player body + a little
            return distance <= Mathf.Max(ai.Data.AttackRange, touching) && LineOfSight.Clear(from, to, ai.transform, player.transform);
        }

        /// <summary>The free node from which the most of the room (4-24 units of path away) is hidden behind walls.</summary>
        private static Vector2 PlayerSpot(RoomFlowField field)
        {
            int best = -1, bestHidden = -1;
            for (int n = 0; n < field.NodeCount; n++)
            {
                int i = n % field.Cols, j = n / field.Cols;
                if (!field.IsFree(n) || i % 3 != 1 || j % 3 != 1)
                    continue;
                field.Compute(field.Center(n), 0);
                int hidden = 0;
                for (int m = 0; m < field.NodeCount; m++)
                {
                    float d = field.DistanceOf(m);
                    if (d >= MinPath && d <= MaxPath && !LineOfSight.Clear(field.Center(m), field.Center(n)))
                        hidden++;
                }
                if (hidden > bestHidden)
                {
                    bestHidden = hidden;
                    best = n;
                }
            }
            if (best < 0)
                best = field.Nearest(field.Room.transform.position, 8, false);
            Vector2 spot = best >= 0 ? field.Center(best) : (Vector2)field.Room.transform.position;
            field.Compute(spot, 0);
            return spot;
        }

        /// <summary>
        /// Spawn spots for 'count' enemies: hidden from the player first (farthest path first, spread out), then in
        /// the open if the room has too few hidden spots (an open room).
        /// </summary>
        private static List<(Vector2 point, bool hidden, float path)> SpawnSpots(RoomFlowField field, Vector2 player, int count)
        {
            var hidden = new List<int>();
            var open = new List<int>();
            for (int n = 0; n < field.NodeCount; n++)
            {
                float d = field.DistanceOf(n);
                if (!field.IsFree(n) || d < MinPath || d > MaxPath)
                    continue;
                (LineOfSight.Clear(field.Center(n), player) ? open : hidden).Add(n);
            }
            hidden.Sort((a, b) => field.DistanceOf(b).CompareTo(field.DistanceOf(a)));
            open.Sort((a, b) => field.DistanceOf(b).CompareTo(field.DistanceOf(a)));

            var spots = new List<(Vector2, bool, float)>();
            foreach (var (nodes, isHidden) in new[] { (hidden, true), (open, false) })
                foreach (float spacing in new[] { SpawnSpacing, SpawnSpacing * 0.6f })
                    Pick(nodes, isHidden, spacing);
            return spots;

            void Pick(List<int> nodes, bool isHidden, float spacing)
            {
                foreach (int n in nodes)
                {
                    if (spots.Count >= count)
                        return;
                    Vector2 c = field.Center(n);
                    if (spots.Any(s => Vector2.Distance(s.Item1, c) < spacing))
                        continue;
                    spots.Add((c, isHidden, field.DistanceOf(n)));
                }
            }
        }

        private static void Place(GameObject player, Vector3 position)
        {
            if (player.TryGetComponent(out Rigidbody2D rb))
                rb.position = position;
            player.transform.position = position;
        }
    }
}
