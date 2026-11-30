using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Reuses projectiles instead of Instantiate/Destroy for every shot. One stack per prefab.
    ///
    ///   Projectile shot = ProjectilePool.Spawn(prefab, muzzle.position);
    ///   shot.Launch(hit, velocity, lifetime);
    ///
    /// A projectile goes back to the pool by itself when it hits something or its lifetime ends.
    /// Pooled objects belong to the scene that spawned them, so a scene load simply drops them
    /// (destroyed entries are skipped when popped).
    /// </summary>
    public static class ProjectilePool
    {
        private static readonly Dictionary<Projectile, Stack<Projectile>> Free = new Dictionary<Projectile, Stack<Projectile>>();
        private static Transform root;

        /// <summary>Takes a projectile from the pool (or makes one) at the position, active and ready to Launch.</summary>
        public static Projectile Spawn(Projectile prefab, Vector3 position)
        {
            if (prefab == null)
                return null;

            if (!Free.TryGetValue(prefab, out Stack<Projectile> stack))
            {
                stack = new Stack<Projectile>();
                Free[prefab] = stack;
            }

            Projectile shot = null;
            while (stack.Count > 0 && shot == null)
                shot = stack.Pop(); // destroyed objects compare equal to null and are skipped

            if (shot == null)
            {
                shot = Object.Instantiate(prefab, position, Quaternion.identity, Root());
                shot.SetPrefab(prefab);
            }
            else
            {
                shot.transform.SetPositionAndRotation(position, Quaternion.identity);
            }

            shot.gameObject.SetActive(true);
            return shot;
        }

        /// <summary>Same as Spawn, for callers that only have the prefab as a GameObject (e.g. WeaponData).</summary>
        public static Projectile Spawn(GameObject prefab, Vector3 position)
        {
            if (prefab == null || !prefab.TryGetComponent(out Projectile projectile))
                return null;
            return Spawn(projectile, position);
        }

        internal static void Release(Projectile shot, Projectile prefab)
        {
            if (shot == null)
                return;
            if (prefab == null)
            {
                Object.Destroy(shot.gameObject); // not from the pool
                return;
            }
            shot.gameObject.SetActive(false);
            if (!Free.TryGetValue(prefab, out Stack<Projectile> stack))
            {
                stack = new Stack<Projectile>();
                Free[prefab] = stack;
            }
            stack.Push(shot);
        }

        private static Transform Root()
        {
            if (root == null)
                root = new GameObject("[ProjectilePool]").transform;
            return root;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Free.Clear();
            root = null;
        }
    }
}
