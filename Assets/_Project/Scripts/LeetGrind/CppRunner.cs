using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.LeetGrind
{
    /// <summary>
    /// Compiles and runs a C++ driver and the player's code with the bundled g++ (StreamingAssets/cpp, w64devkit), off
    /// the main thread, under the same rules as JavaRunner and PythonRunner:
    ///
    ///   var runner = new CppRunner(settings);
    ///   JavaRunResult r = await runner.RunAsync(driverSource, playerSource);
    ///
    /// Writes main.cpp (the driver, which #includes the player's solution.cpp) to a new folder under
    /// Application.temporaryCachePath/CppRunner, then two steps, each under its own timeout with the process tree killed
    /// (ToolProcess) on timeout or cancel:
    ///   1. compile: "g++ [arguments] -o prog.exe main.cpp" (Compile Timeout). Fails -> Compiled false, Stderr = g++'s
    ///      errors (or why it stopped);
    ///   2. run: prog.exe (Run Timeout). Stdout, Stderr, ExitCode, TimedOut and ElapsedSeconds are this step's.
    /// The folder is deleted after every run. A missing g++ gives a result with Error set, never an exception.
    /// </summary>
    public class CppRunner
    {
        public const string DriverFileName = "main.cpp";
        public const string SolutionFileName = "solution.cpp";
        public const string ProgramFileName = "prog.exe";

        private readonly CppRunnerSettings settings;
        private readonly string compilerPath;
        private readonly string tempRoot;

        /// <summary>Create on the main thread (reads Application paths).</summary>
        public CppRunner(CppRunnerSettings settings = null)
        {
            this.settings = settings ?? new CppRunnerSettings();
            compilerPath = Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, this.settings.compilerRelativePath));
            tempRoot = Path.Combine(Application.temporaryCachePath, "CppRunner");
        }

        public CppRunnerSettings Settings => settings;
        public string CompilerPath => compilerPath;
        public bool CompilerFound => File.Exists(compilerPath);
        public string TempRoot => tempRoot;

        /// <summary>Compiles and runs the driver with the player's code beside it. Never throws; never blocks the caller.</summary>
        public Task<JavaRunResult> RunAsync(string driver, string solution, string stdin = null, CancellationToken cancel = default)
        {
            int compileMs = Mathf.RoundToInt(Mathf.Max(0.1f, settings.compileTimeoutSeconds) * 1000f);
            int runMs = Mathf.RoundToInt(Mathf.Max(0.5f, settings.runTimeoutSeconds) * 1000f);
            string args = settings.compilerArguments ?? "";
            int cap = Mathf.Max(1024, settings.maxOutputChars);
            return Task.Run(() => Run(driver ?? "", solution ?? "", stdin, compileMs, runMs, args, cap, cancel));
        }

        private JavaRunResult Run(string driver, string solution, string stdin, int compileMs, int runMs, string args, int cap,
                                  CancellationToken cancel)
        {
            var result = new JavaRunResult();
            var clock = Stopwatch.StartNew();
            if (!File.Exists(compilerPath))
            {
                result.Error = $"g++ not found at {compilerPath}. The bundled C++ compiler (StreamingAssets/cpp) is missing " +
                               "from this copy of the game.";
                return result;
            }

            string folder = Path.Combine(tempRoot, Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(folder);
                var utf8 = new UTF8Encoding(false);
                File.WriteAllText(Path.Combine(folder, DriverFileName), driver, utf8);
                File.WriteAllText(Path.Combine(folder, SolutionFileName), solution, utf8);

                // 1. Compile.
                ProcessStartInfo compile = WithToolsOnPath(ToolProcess.Info(compilerPath, $"{args} -o {ProgramFileName} {DriverFileName}", folder));
                bool finished = ToolProcess.Execute(compile, null, clock, compileMs, cap, cancel, result);
                if (!finished || result.ExitCode != 0 || !File.Exists(Path.Combine(folder, ProgramFileName)))
                {
                    result.Compiled = false;
                    if (result.TimedOut)
                        result.Stderr = $"test harness: the compiler didn't finish within {compileMs / 1000f:0.#} s.";
                    return result;
                }

                // 2. Run, on a fresh clock and fresh output.
                result.Compiled = true;
                result.Stdout = "";
                result.Stderr = "";
                result.ExitCode = -1;
                clock.Restart();
                ProcessStartInfo run = WithToolsOnPath(ToolProcess.Info(Path.Combine(folder, ProgramFileName), "", folder));
                ToolProcess.Execute(run, stdin, clock, runMs, cap, cancel, result);
            }
            catch (Exception e)
            {
                result.Error = $"Couldn't run g++: {e.Message}";
                result.Started = false;
            }
            finally
            {
                ToolProcess.DeleteFolder(folder);
                result.ElapsedSeconds = result.ElapsedSeconds > 0 ? result.ElapsedSeconds : clock.Elapsed.TotalSeconds;
            }
            return result;
        }

        /// <summary>g++ finds its own helpers (cc1plus, as, ld) through PATH as well: the toolchain's bin goes first.</summary>
        private ProcessStartInfo WithToolsOnPath(ProcessStartInfo info)
        {
            string bin = Path.GetDirectoryName(compilerPath);
            string path = info.EnvironmentVariables["PATH"] ?? "";
            info.EnvironmentVariables["PATH"] = bin + Path.PathSeparator + path;
            return info;
        }
    }
}
