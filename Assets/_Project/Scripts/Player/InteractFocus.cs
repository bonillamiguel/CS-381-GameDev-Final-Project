using System.Collections.Generic;

namespace Game.Player
{
    /// <summary>
    /// Who gets the interact key (Player/Interact: E, gamepad north) this frame. In a run E also drinks the flask; while
    /// the player stands at something readable (a message on the ground, a note), that thing claims the key and the flask
    /// leaves it alone. Claimers call Claim / Release with themselves as the owner; PlayerFlask checks Taken.
    /// </summary>
    public static class InteractFocus
    {
        private static readonly HashSet<object> owners = new HashSet<object>();

        /// <summary>Something in range wants the interact key (the flask doesn't drink).</summary>
        public static bool Taken
        {
            get
            {
                owners.RemoveWhere(o => o == null || (o is UnityEngine.Object u && u == null));
                return owners.Count > 0;
            }
        }

        public static void Claim(object owner)
        {
            if (owner != null)
                owners.Add(owner);
        }

        public static void Release(object owner) => owners.Remove(owner);

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => owners.Clear();
    }
}
