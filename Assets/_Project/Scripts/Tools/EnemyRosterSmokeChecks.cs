using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's roster checks (stretch #5, used by PlaytestSmokeTest on each level's first floor): the level's
    /// Enemy Pool is its own area's roster (and nothing from another area), every enemy has an elite, and the new
    /// behaviours work: the Knight's delayed swing, Autocomplete aiming ahead, the Content Filter blocking every shot
    /// from the front, the Hallucination flickering (and shrugging off hits while faded), the CAPTCHA Turret staying put.
    /// </summary>
    public class EnemyRosterSmokeChecks
    {
        /// <summary>Each area's roster by display name (EnemyVariantBuilder).</summary>
        public static readonly Dictionary<int, string[]> Rosters = new Dictionary<int, string[]>
        {
            { 1, new[] { "Junk Drone", "Booster Gang Punk", "Corpo Sec Drone", "MinTac Officer", "Pop-up Ad" } },
            { 2, new[] { "Smudged Soldier", "Crucible Night-Shift Knight", "Leaky Jar", "Spirit Jellyfish" } },
            { 3, new[] { "Autocomplete", "Content Filter", "Hallucination", "CAPTCHA Turret" } },
        };

        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public EnemyRosterSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        private static string NameOf(GameObject prefab) =>
            prefab != null && prefab.TryGetComponent(out EnemyBase ai) && ai.Data != null ? ai.Data.DisplayName : prefab != null ? prefab.name : "";

        public IEnumerator Run(string tag, FloorData floor)
        {
            if (floor == null || !Rosters.TryGetValue(floor.LevelNumber, out string[] roster))
                yield break;
            var names = floor.EnemyPool.Where(e => e != null).Select(NameOf).ToList();
            var others = Rosters.Where(r => r.Key != floor.LevelNumber).SelectMany(r => r.Value).ToHashSet();
            check(names.Count == roster.Length && roster.All(names.Contains) && !names.Any(others.Contains),
                $"{tag} the area's own enemies: {string.Join(", ", names)}");
            var elites = floor.EliteEnemyPool.Where(e => e != null).Select(NameOf).ToList();
            check(elites.Count == roster.Length && roster.All(n => elites.Contains("Elite " + n)),
                $"{tag} every enemy has its elite ({elites.Count}/{roster.Length})");

            Vector2 far = PlayerLocator.Player != null ? (Vector2)PlayerLocator.Player.transform.position + new Vector2(400f, 400f) : new Vector2(400f, 400f);
            switch (floor.LevelNumber)
            {
                case 2:
                    TankEnemy knight = Prefab<TankEnemy>(floor, "Crucible Night-Shift Knight");
                    TankEnemy soldier = Prefab<TankEnemy>(floor, "Smudged Soldier");
                    check(knight != null && knight.Swings && knight.SwingDelay > 0f,
                        $"{tag} the Night-Shift Knight swings late (delay {knight?.SwingDelay:0.00}s after its telegraph)");
                    check(soldier != null && !soldier.Swings && soldier.Data.MoveSpeed > knight?.Data.MoveSpeed,
                        $"{tag} the Smudged Soldier is a fast shield rusher (speed {soldier?.Data.MoveSpeed})");
                    break;
                case 3:
                    yield return Autocomplete(tag, floor);
                    yield return ContentFilter(tag, floor, far);
                    yield return Hallucination(tag, floor, far + new Vector2(20f, 0f));
                    RangedEnemy turret = Prefab<RangedEnemy>(floor, "CAPTCHA Turret");
                    check(turret != null && turret.Data.MoveSpeed == 0f && turret.TryGetComponent(out Rigidbody2D rb) &&
                          rb.constraints == RigidbodyConstraints2D.FreezeAll, $"{tag} the CAPTCHA Turret doesn't move");
                    break;
            }
        }

        private static T Prefab<T>(FloorData floor, string displayName) where T : EnemyBase =>
            floor.EnemyPool.Where(e => e != null && NameOf(e) == displayName).Select(e => e.GetComponent<T>()).FirstOrDefault();

        private IEnumerator Autocomplete(string tag, FloorData floor)
        {
            RangedEnemy prefab = Prefab<RangedEnemy>(floor, "Autocomplete");
            GameObject player = PlayerLocator.Player;
            if (prefab == null || player == null || !player.TryGetComponent(out Rigidbody2D body))
            {
                check(false, $"{tag} Autocomplete and a player to aim at");
                yield break;
            }
            RangedEnemy enemy = UnityEngine.Object.Instantiate(prefab, (Vector2)player.transform.position + new Vector2(8f, 0f), Quaternion.identity);
            yield return null; // Start: it finds the player
            Vector2 at = body.position;
            body.linearVelocity = new Vector2(0f, 6f); // running up, read before the next physics step
            Vector2 aim = enemy.AimPoint;
            body.linearVelocity = Vector2.zero;
            check(enemy.LeadFraction > 0f && aim.y > at.y + 0.5f,
                $"{tag} Autocomplete aims where the player is about to be ({aim.y - at.y:0.0} units ahead)");
            UnityEngine.Object.Destroy(enemy.gameObject);
        }

        private IEnumerator ContentFilter(string tag, FloorData floor, Vector2 at)
        {
            TankEnemy prefab = Prefab<TankEnemy>(floor, "Content Filter");
            if (prefab == null)
            {
                check(false, $"{tag} Content Filter in the pool");
                yield break;
            }
            TankEnemy filter = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
            yield return null;
            var health = filter.GetComponent<Health>();
            Vector2 facing = filter.Facing;
            float before = health.Current;
            // A shot from in front travels against its facing; one from behind travels along it.
            for (int i = 0; i < 5; i++)
                health.TakeDamage(new DamageInfo(40f, Team.Player, null, -facing));
            bool blocked = Mathf.Approximately(health.Current, before) && !filter.ShieldBroken;
            yield return new WaitForSecondsRealtime(0.3f);
            health.TakeDamage(new DamageInfo(10f, Team.Player, null, facing));
            check(blocked && health.Current < before,
                $"{tag} the Content Filter blocks every shot from the front (5 x 40 blocked, shield intact) but not from behind ({before} -> {health.Current})");
            UnityEngine.Object.Destroy(filter.gameObject);
        }

        private IEnumerator Hallucination(string tag, FloorData floor, Vector2 at)
        {
            GameObject prefab = floor.EnemyPool.FirstOrDefault(e => e != null && NameOf(e) == "Hallucination");
            if (prefab == null || !prefab.TryGetComponent(out HallucinationFlicker _))
            {
                check(false, $"{tag} the Hallucination flickers (HallucinationFlicker)");
                yield break;
            }
            GameObject h = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
            var flicker = h.GetComponent<HallucinationFlicker>();
            var health = h.GetComponent<Health>();
            float end = Time.realtimeSinceStartup + 6f;
            while (!flicker.Faded && Time.realtimeSinceStartup < end)
                yield return null;
            yield return null; // its LateUpdate has faded the sprites
            float before = health.Current;
            if (flicker.Faded)
                health.TakeDamage(new DamageInfo(10f, Team.Player, null, Vector2.right));
            float took = before - health.Current;
            SpriteRenderer sprite = h.GetComponentInChildren<SpriteRenderer>();
            check(flicker.Fades > 0 && sprite != null && sprite.color.a < 0.5f &&
                  Mathf.Abs(took - 10f * flicker.FadedDamageMultiplier) < 0.01f,
                $"{tag} the Hallucination flickers out (alpha {sprite?.color.a:0.00}) and a 10 hit only does {took:0.0} while it's faded");
            UnityEngine.Object.Destroy(h);
            log($"{tag} roster behaviours checked");
        }
    }
}
