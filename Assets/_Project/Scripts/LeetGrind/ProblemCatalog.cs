using System.Collections.Generic;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// The coding problems available in a scene (scene object "LeetGrind", filled by Build Playable Scenes with every
    /// CodingProblem in Data/LeetGrind). Lets runtime code (terminals, the smoke test) get a problem without a
    /// direct reference: FindAnyObjectByType&lt;ProblemCatalog&gt;().Find("three-sum").
    /// </summary>
    public class ProblemCatalog : MonoBehaviour
    {
        [SerializeField] private List<CodingProblem> problems = new List<CodingProblem>();

        public IReadOnlyList<CodingProblem> Problems => problems;

        /// <summary>The problem with this id, or null.</summary>
        public CodingProblem Find(string id)
        {
            foreach (CodingProblem p in problems)
                if (p != null && p.Id == id)
                    return p;
            return null;
        }
    }
}
