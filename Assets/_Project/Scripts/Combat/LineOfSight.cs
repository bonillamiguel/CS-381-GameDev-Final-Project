using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Wall checks for area hits (melee swings, Pounce landing, Blink path, chain hits, enemy and boss slams),
    /// so nothing hits through a wall. Uses Physics2D.Linecast.
    ///
    /// The project has no "Wall" layer (adding one means editing ProjectSettings), so a wall is what the rest of
    /// the code already treats as one (PlayerSpecial's blink, Projectile, EnemyBase): a solid (non-trigger) collider
    /// that isn't part of something damageable. Room walls (tilemap colliders), obstacles, closed doors and
    /// ASSIST's partition walls all count; enemies, the player and triggers don't.
    ///
    ///   if (!LineOfSight.CanReach(origin, targetCollider)) continue;   // a hit on a collider
    ///   if (!LineOfSight.Clear(from, to)) ...                          // a straight line
    /// </summary>
    public static class LineOfSight
    {
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[32];
        private static ContactFilter2D filter = CreateFilter();

        /// <summary>
        /// True if no wall is on the straight line from 'from' to 'to'. Colliders under ignoreA / ignoreB
        /// (e.g. the attacker and the target) never count.
        /// </summary>
        public static bool Clear(Vector2 from, Vector2 to, Transform ignoreA = null, Transform ignoreB = null)
        {
            if ((to - from).sqrMagnitude < 0.0001f)
                return true;
            int count = Physics2D.Linecast(from, to, filter, Hits);
            for (int i = 0; i < count && i < Hits.Length; i++)
            {
                Collider2D col = Hits[i].collider;
                if (col == null || col.isTrigger)
                    continue;
                if ((ignoreA != null && col.transform.IsChildOf(ignoreA)) || (ignoreB != null && col.transform.IsChildOf(ignoreB)))
                    continue;
                if (IsWall(col))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// True if a hit from 'from' can reach this collider: no wall between 'from' and either the target's
        /// centre or the nearest point of the collider (so a big target half behind a corner can still be hit).
        /// </summary>
        public static bool CanReach(Vector2 from, Collider2D target, Transform attacker = null)
        {
            if (target == null)
                return false;
            Transform root = TargetRoot(target);
            if (Clear(from, target.ClosestPoint(from), attacker, root))
                return true;
            return Clear(from, root.position, attacker, root);
        }

        /// <summary>A solid collider that isn't part of anything damageable.</summary>
        public static bool IsWall(Collider2D col) =>
            col != null && !col.isTrigger && col.GetComponentInParent<IDamageable>() == null;

        private static Transform TargetRoot(Collider2D col)
        {
            var damageable = col.GetComponentInParent<IDamageable>() as Component;
            return damageable != null ? damageable.transform : col.transform;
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
