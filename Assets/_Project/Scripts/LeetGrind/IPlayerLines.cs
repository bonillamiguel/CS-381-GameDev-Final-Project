namespace Game.LeetGrind
{
    /// <summary>Maps line numbers of the program that ran back to the player's own lines (CodeJudge's messages).</summary>
    public interface IPlayerLines
    {
        /// <summary>The player's line for a line of the program that ran, or 0 if it is in the harness's code.</summary>
        int ToPlayerLine(int programLine);

        /// <summary>Rewrites the file:line references in a compiler or runtime message to the player's lines.</summary>
        string MapLines(string text);
    }

    /// <summary>The player's code ran in its own file (Python's solution.py): its lines are the player's lines.</summary>
    public sealed class SameLines : IPlayerLines
    {
        public static readonly SameLines Instance = new SameLines();

        public int ToPlayerLine(int programLine) => programLine;
        public string MapLines(string text) => text ?? "";
    }
}
