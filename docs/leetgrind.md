# LeetGrind: running the player's Java

Code: `Assets/_Project/Scripts/LeetGrind/` (namespace `Game.LeetGrind`). The JDK is bundled in
`Assets/StreamingAssets/jdk` (Temurin 21); never edit it.

## Java runner (#26)

`JavaRunner` compiles and runs one Java source file with the bundled JDK, **off the main thread**.

```csharp
[SerializeField] private JavaRunnerSettings java = new JavaRunnerSettings(); // tune in the Inspector

var runner = new JavaRunner(java);                 // create on the main thread
JavaRunResult r = await runner.RunAsync(source);   // or poll the Task from a coroutine (JavaSmokeChecks.Await)
```

What a run does:

1. Writes the source to `Main.java` in a new folder under `Application.temporaryCachePath/JavaRunner/<guid>/`.
2. Starts `StreamingAssets/jdk/bin/java.exe [JVM Arguments] Main.java` with `System.Diagnostics.Process`
   (single-file source launch: javac runs in memory, then the **first top-level class** runs, so it must have
   `main`). Stdin can be passed in; stdout and stderr are read on worker threads and each cut to `Max Output Chars`.
3. Waits up to `Timeout Seconds`. On timeout (or a cancelled `CancellationToken`) it kills the **whole process tree**
   (`taskkill /PID <id> /T /F`, then `Process.Kill` if anything is left).
4. Deletes the folder (retrying briefly if a just-killed process still holds the file).

`JavaRunResult`: `Started`, `Compiled`, `TimedOut`, `Cancelled`, `ExitCode`, `Stdout`, `Stderr`, `OutputTruncated`,
`ElapsedSeconds`, `ProcessId`, `Error`, and `Succeeded` (compiled, finished, exit code 0).

- **Compile errors**: `Compiled` is false and `Stderr` has javac's messages (`Main.java:3: error: ...`). The source
  launcher ends them with `error: compilation failed`, which is how the runner tells them apart from a crash.
- **No JDK** (or an IO problem): `Started` is false and `Error` says what's wrong, e.g. "Java runtime not found at
  ...". It never throws.
- `RunAsync` never blocks the caller; awaiting it from Unity code continues on the main thread.

`JavaRunnerSettings` (a serializable class, held by whatever runs Java):

| Field | Default | Meaning |
| --- | --- | --- |
| Timeout Seconds | 5 | then the process tree is killed |
| JVM Arguments | `-Xmx256m -Xss16m -XX:+UseSerialGC -XX:TieredStopAtLevel=1 -Xshare:auto` + UTF-8 flags | serial GC and C1-only start faster (about 0.5-1 s for hello world); `-Xmx` caps memory |
| Max Output Chars | 65536 | per stream, so an endless print loop can't eat memory |
| Java Relative Path | `jdk/bin/java.exe` | under StreamingAssets |

**Try it**: **Tools > LeetGrind > Java Runner Test** (Editor only, no Play mode needed). Type Java, press **Run**, and
the window and Console show the result. **Hello world** and **Infinite loop** fill in samples.

**Smoke test** (`Tools/JavaSmokeChecks.cs`, runs first under `-smoketest`): the JDK is found, hello world prints, a
compile error is reported on the right line, an endless loop times out at the timeout and its process is gone, the
main thread keeps running frames meanwhile, a missing JDK gives a clear error, and no temp folder is left behind.
