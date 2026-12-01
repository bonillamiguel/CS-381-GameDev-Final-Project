namespace Game.LeetGrind
{
    /// <summary>What one JavaRunner.RunAsync call produced. Plain data, safe to read on any thread.</summary>
    public class JavaRunResult
    {
        /// <summary>The java process was started (false: no JDK, couldn't write the file, couldn't start it).</summary>
        public bool Started;
        /// <summary>The source compiled. False on a compile error (Stderr has javac's messages) or when it never started.</summary>
        public bool Compiled;
        /// <summary>It ran past the timeout and the process (tree) was killed.</summary>
        public bool TimedOut;
        /// <summary>Stopped early through the cancellation token (process killed).</summary>
        public bool Cancelled;
        /// <summary>The java process's id (0 if it never started), e.g. to check it's gone after a kill.</summary>
        public int ProcessId;
        /// <summary>Process exit code; -1 if it never started or was killed.</summary>
        public int ExitCode = -1;
        public string Stdout = "";
        public string Stderr = "";
        /// <summary>Stdout or stderr was longer than the limit and was cut.</summary>
        public bool OutputTruncated;
        /// <summary>Wall-clock seconds from start to exit (or kill).</summary>
        public double ElapsedSeconds;
        /// <summary>Why it couldn't run (missing JDK, IO error), for the player; empty when it ran.</summary>
        public string Error = "";

        /// <summary>Compiled, ran to the end and exited with 0.</summary>
        public bool Succeeded => Started && Compiled && !TimedOut && !Cancelled && ExitCode == 0;

        public override string ToString() =>
            !Started ? $"not started: {Error}"
            : $"compiled={Compiled} exit={ExitCode} timedOut={TimedOut} cancelled={Cancelled} {ElapsedSeconds:0.00}s " +
              $"stdout={Stdout.Length} chars stderr={Stderr.Length} chars";
    }
}
