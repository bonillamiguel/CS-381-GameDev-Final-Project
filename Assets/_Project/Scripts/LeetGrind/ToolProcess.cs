using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace Game.LeetGrind
{
    /// <summary>
    /// Runs one external tool (java, python, g++, a compiled program) for the code runners, on the CALLER's thread (the
    /// runners call it from a worker thread, never the main thread): starts it hidden, feeds stdin, reads stdout and
    /// stderr (each capped), waits until 'deadlineMs' on the shared clock, and on timeout or cancel kills the whole
    /// process tree (taskkill /T /F). Fills the result's Started, ProcessId, ExitCode, TimedOut, Cancelled, Stdout,
    /// Stderr and OutputTruncated. Pure C# apart from logging.
    /// </summary>
    public static class ToolProcess
    {
        /// <summary>Environment variables that make java print "Picked up ..." on stderr (removed for every tool).</summary>
        private static readonly string[] NoisyVariables = { "JAVA_TOOL_OPTIONS", "_JAVA_OPTIONS", "JDK_JAVA_OPTIONS" };

        public static ProcessStartInfo Info(string fileName, string arguments, string workingDirectory)
        {
            var info = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            foreach (string name in NoisyVariables)
                info.EnvironmentVariables.Remove(name);
            return info;
        }

        /// <summary>
        /// Runs the process to the end or until the deadline (milliseconds on 'clock'). True if it exited by itself.
        /// Throws only if the process can't be started (the runners turn that into result.Error).
        /// </summary>
        public static bool Execute(ProcessStartInfo info, string stdin, Stopwatch clock, int deadlineMs, int cap,
                                   CancellationToken cancel, JavaRunResult result)
        {
            Process process = null;
            try
            {
                process = Process.Start(info);
                if (process == null)
                {
                    result.Error = $"Couldn't start {Path.GetFileName(info.FileName)}.";
                    return false;
                }
                result.Started = true;
                result.ProcessId = process.Id;

                var stdout = new CappedReader(process.StandardOutput, cap);
                var stderr = new CappedReader(process.StandardError, cap);
                try
                {
                    if (!string.IsNullOrEmpty(stdin))
                        process.StandardInput.Write(stdin);
                    process.StandardInput.Close();
                }
                catch (IOException)
                {
                    // The program exited (or closed stdin) before reading it.
                }

                bool exited = false;
                while (!exited)
                {
                    int left = deadlineMs - (int)clock.ElapsedMilliseconds;
                    if (left <= 0 || cancel.IsCancellationRequested)
                        break;
                    exited = process.WaitForExit(Math.Min(left, 50));
                }

                if (!exited)
                {
                    result.TimedOut = !cancel.IsCancellationRequested;
                    result.Cancelled = cancel.IsCancellationRequested;
                    KillTree(process);
                }
                else
                {
                    process.WaitForExit(); // flushes the async readers
                    result.ExitCode = process.ExitCode;
                }
                result.ElapsedSeconds = clock.Elapsed.TotalSeconds;

                stdout.Wait(2000);
                stderr.Wait(2000);
                result.Stdout = stdout.Text;
                result.Stderr = stderr.Text;
                result.OutputTruncated = stdout.Truncated || stderr.Truncated;
                return exited;
            }
            catch
            {
                if (process != null)
                    KillTree(process);
                throw;
            }
            finally
            {
                process?.Dispose();
            }
        }

        /// <summary>Kills the process and everything it started (taskkill /T /F), then the process itself if still alive.</summary>
        public static void KillTree(Process process)
        {
            try
            {
                if (process.HasExited)
                    return;
                using (Process killer = Process.Start(new ProcessStartInfo
                       {
                           FileName = "taskkill",
                           Arguments = $"/PID {process.Id} /T /F",
                           UseShellExecute = false,
                           CreateNoWindow = true,
                           RedirectStandardOutput = true,
                           RedirectStandardError = true,
                       }))
                {
                    killer?.WaitForExit(3000);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ToolProcess] taskkill failed: {e.Message}");
            }
            try
            {
                if (!process.HasExited)
                    process.Kill();
                process.WaitForExit(2000);
            }
            catch (Exception)
            {
                // Already gone.
            }
        }

        /// <summary>Deletes a run's folder; retries briefly because a just-killed process can still hold a file.</summary>
        public static void DeleteFolder(string folder)
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                try
                {
                    if (Directory.Exists(folder))
                        Directory.Delete(folder, true);
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(100);
                }
                catch (UnauthorizedAccessException)
                {
                    Thread.Sleep(100);
                }
            }
            Debug.LogWarning($"[ToolProcess] Couldn't delete {folder}.");
        }

        /// <summary>Reads a stream to the end on a worker thread, keeping at most 'cap' characters (the rest is drained).</summary>
        private sealed class CappedReader
        {
            private readonly StringBuilder text = new StringBuilder();
            private readonly Task task;
            private readonly int cap;

            public bool Truncated { get; private set; }

            public string Text
            {
                get
                {
                    lock (text)
                        return text.ToString();
                }
            }

            public CappedReader(StreamReader reader, int cap)
            {
                this.cap = cap;
                task = Task.Run(() => Pump(reader));
            }

            public void Wait(int milliseconds)
            {
                try
                {
                    task.Wait(milliseconds);
                }
                catch (AggregateException)
                {
                    // The stream broke when the process was killed; keep what was read.
                }
            }

            private void Pump(StreamReader reader)
            {
                var buffer = new char[4096];
                try
                {
                    int n;
                    while ((n = reader.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        lock (text)
                        {
                            int room = cap - text.Length;
                            if (room > 0)
                                text.Append(buffer, 0, Math.Min(room, n));
                            if (n > room)
                                Truncated = true;
                        }
                    }
                }
                catch (IOException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }
    }
}
