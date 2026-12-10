using Game.Core;

namespace Game.Story
{
    /// <summary>
    /// On the same GameObject as StoryTriggers: may swap a floor beat for another version of it before it plays (e.g.
    /// Godrick's outro with Melinda's line, when he allowed her this run). Return the beat unchanged to keep it.
    /// </summary>
    public interface IBeatSwap
    {
        DialogueData Swap(DialogueData beat);
    }
}
