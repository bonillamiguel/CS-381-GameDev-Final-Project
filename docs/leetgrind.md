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

## Problems and the judge (#44)

### A problem is data

`CodingProblem` (Create > Unprompted > Coding Problem, kept in `Data/LeetGrind/`): **Id** (`three-sum`), **Title**,
**Description** (what the player reads, examples included), **Starter Code** (what the editor starts with),
**Harness** (how it's graded), **Example Tests** (shown; used by Run), **Hidden Tests** (never shown; Submit uses
examples + hidden), and a **Reference Solution** (never shown; the smoke test checks it passes every test, so a typo in
a test's expected answer shows up). Each test is an **input** and an **expected** answer as text, in the harness's
format; **name** is an optional label.

Build Playable Scenes adds a `LeetGrind` object with a `ProblemCatalog` to every scene, listing every problem in
`Data/LeetGrind` (`catalog.Find("three-sum")`). Three Sum is written by hand in the Inspector; the Hub terminal's
other problems come from JSON (see "Problem data in JSON" below).

`Data/LeetGrind/Problem_ThreeSum.asset`: 3 examples, 11 hidden tests (four zeros, duplicates, all positive / negative,
big values, 300 random numbers with 1101 triplets, 500 zeros). The expected answers were computed independently and
the reference solution agrees with all of them.

### Three Sum

The player writes LeetCode's signature:

```java
class Solution {
    public List<List<Integer>> threeSum(int[] nums) { ... }
}
```

- Test input: `[-1,0,1,2,-1,-4]`. Expected: `[[-1,-1,2],[-1,0,1]]`, `[]` for none.
- Answers are compared **ignoring the order of the triplets and the order inside each one**; a duplicate triplet or
  `null` is a wrong answer (`ThreeSumHarness.Matches`).

### How a submission runs (`CodeJudge`)

```csharp
var judge = new CodeJudge(javaSettings);
JudgeResult r = await judge.JudgeAsync(problem, code, includeHidden: false); // Run: the examples
JudgeResult r = await judge.JudgeAsync(problem, code, includeHidden: true);  // Submit: every test
```

1. The harness writes a Java `Main` that runs each test input through `new Solution()`. Per test it captures what the
   player prints, catches anything thrown, and prints one marked line (a random marker per run). The inputs go into
   the program; **the expected answers never do**: they're compared in C#.
2. `JavaProgram` builds `Main.java`: `import java.util.*;` (as on LeetCode), the player's own `import` lines moved up
   (Java needs imports before the first class), the harness's `Main` (the source launcher runs the first class), then
   the player's code line for line. It maps `Main.java:N` back to the player's line N.
3. `JavaRunner` runs it with the settings' timeout for the whole run.

`JudgeResult`:
- **Verdict**: `Passed`, `Failed` (wrong answer, exception, or the program stopped early), `CompileError`,
  `TimedOut` (the tests that finished keep their results) or `CouldNotRun` (no JDK, bad problem data; `Message` says why).
- **Tests**: one `TestOutcome` each: passed, ran, and for **example tests only** input, expected, actual and what
  the code printed. Hidden tests only say passed / failed (an exception shows its type and line, not its message).
- **FirstFailure**, **PassedCount / TotalCount**, **Message** (one line, e.g. `Wrong answer: 4/14 tests passed;
  first failure: test 1.`).
- **CompileErrors**: javac's messages with **the player's line numbers** (`line 4: error: illegal start of
  expression`). An error inside the harness (e.g. no `threeSum` method) adds the signature to write.
- Exceptions also get the player's line: `java.lang.ArrayIndexOutOfBoundsException: Index 3 out of bounds for length
  3 (line 9)`.

**Adding a problem with a new shape**: add a `ProblemHarness` value (at the end), a class implementing
`IProblemHarness` (input format, `BuildMain` with `JudgeProtocol.Main`, `Matches`), and a case in
`ProblemHarnesses.For`. Problems that use the same shape only need a new asset.

**Smoke test** (`JavaSmokeChecks.RunThreeSum`, on the title screen with the catalog's problem):
- the compare ignores order and rejects duplicates and `null`
- the reference solution passes all 14 tests (Submit) and the 3 examples (Run, with input/expected/actual)
- the starter code fails, with hidden tests kept hidden
- a compile error and an exception are reported on the player's own lines

## The Java editor (#45)

`JavaEditorScreen` (scene object `JavaEditor`, built by Build Playable Scenes into the three level scenes) is a
terminal-style UGUI screen:

- **Left**: the problem's title and description (from the `CodingProblem`).
- **Code box**: a multi-line TMP input (`CodeInputField`) in a **monospace** font, with **line numbers** that follow
  its scrolling. **Tab types 4 spaces** (`Spaces Per Tab`). Esc doesn't undo what you typed.
- **Buttons**: `run();` (the example tests), `submit();` (every test), `reset();` (back to the starter code),
  `exit();` (also **Esc**).
- **Status line**: `Running...` while the judge works, then e.g. `Accepted  14/14  0.71s`.
- **Output** (scrolls): the verdict and message; per example test the input, expected, actual, what it threw, and
  what it printed; hidden tests as `[pass] / [fail] hidden test 7`; compile errors on the player's lines.

**While it's open** the game is paused through `GamePause` (time stops and the Player input map is off, so typing
never moves the player). The build screen won't open either, because it doesn't open while something else has paused
the game, or while a text field has focus. Run/Submit use `CodeJudge` off the main thread, and the screen keeps
rendering. Closing it while a run is going stops the run (and kills the process).

**Drafts**: the code typed so far is kept per problem **for the current run** (`RunStats.Current.CodeDraft(id)`).
Closing and reopening the editor brings it back. A new game (`RunStats.StartNew`) or a new Play session starts from
the starter code again, and `reset();` brings the starter code back at any time. Drafts are **never** written into the
`CodingProblem` asset (it has no setters); the smoke test checks the asset is unchanged after a run.

**For the code that opens it** (terminals, #46):

```csharp
editor.Open(problem);                  // false if already open
editor.Submitted += result => ...;     // every Submit's JudgeResult
editor.Closed += (problem, solved) => ...; // solved = a Submit passed every test while it was open
```

Tunables on the component: **Java** (`JavaRunnerSettings`: timeout 5 s, JVM args, output cap), the texts, and
**Max Answer Chars** (how much of an answer the output shows).

**Font**: `TmpMonoFont` makes a TMP font asset at runtime from the theme's installed OS fonts (Consolas, then
Cascadia Mono, then Courier New), like `UiFontApplier` does for the legacy UI, so no font file is shipped. TMP needs
**TMP Essential Resources** (`Assets/TextMesh Pro`, imported once from the ugui package; don't edit it). The screen
references TMP's mobile SDF shader (`Font Shader`) so it's in the build.

**Debug (Editor only)**: **F8** in a level opens the editor on **Debug Problem** (Three Sum).

**Smoke test** (Level 1, `PlaytestSmokeTest.TestJavaEditor`):
- opens on Three Sum paused, with the controls off and the starter code shown
- the build screen won't open over it
- Tab types 4 spaces
- Run shows `Running...`, the UI keeps rendering frames, then the 3 example results
- Submit with the reference solution passes 14/14
- Submit with the starter code fails, without showing hidden inputs
- it closes and the game resumes

## The Hub's LeetGrind terminal (stretch #7)

A workstation in the Hub's bottom-left corner (`LeetGrindStation`, prompt `[E] leetgrind.open();`) opens
`leetgrind://problems`: every problem in the Hub's `ProblemCatalog`, sorted by **Terminal Order**. Each row shows
`// solved` or the reward (`// +15 credits`), and the bottom shows `// N of 6 solved` and a status line. Picking a row
opens the code editor on that problem (the list hides; Esc in the editor goes back to it). Closing the editor after a
passing Submit is a **solve**:

- the **first** solve of a problem pays its **Credits Reward** (`SaveSystem.AddCredits`, so the HUD updates) and saves
  its id in `SaveData.solvedProblems`
- later solves pay nothing (`// accepted again: ... (already paid)`)

Solving Three Sum in the opening doesn't count; only the terminal records solves. Esc or `< close` closes the list.
`LeetGrindTerminalScreen.RecordSolve(problem)` does the paying and saving.

| Order | Problem | Harness | Reward | Tests (examples + hidden) |
| --- | --- | --- | --- | --- |
| 0 | Three Sum | `ThreeSum` | 40 | 3 + 11 |
| 1 | Two Sum | `TwoSum` | 15 | 3 + 10 |
| 2 | Valid Parentheses | `ValidParentheses` | 20 | 3 + 10 |
| 3 | Reverse Linked List | `ReverseLinkedList` | 20 | 3 + 7 |
| 4 | Best Time to Buy and Sell Stock | `BestTimeToBuyAndSellStock` | 20 | 2 + 10 |
| 5 | Climbing Stairs | `ClimbingStairs` | 15 | 2 + 7 |

### Harness formats

| Harness | Player writes | Test input | Expected | Compared |
| --- | --- | --- | --- | --- |
| `TwoSum` | `int[] twoSum(int[] nums, int target)` | `[2,7,11,15]; 9` | `[0,1]` | the two indices, either order |
| `ValidParentheses` | `boolean isValid(String s)` | `()[]{}` (only those characters) | `true` / `false` | exactly |
| `ReverseLinkedList` | `ListNode reverseList(ListNode head)` | `[1,2,3]` (`[]` = null) | `[3,2,1]` | in order; a cycle is wrong |
| `BestTimeToBuyAndSellStock` | `int maxProfit(int[] prices)` | `[7,1,5,3,6,4]` | `5` | as numbers |
| `ClimbingStairs` | `int climbStairs(int n)` | `5` | `8` | as numbers |

`ReverseLinkedList` defines LeetCode's `ListNode` (`val`, `next`, three constructors) after `Main`, so the player must
not define it again (the starter code shows it in a comment). Reading the answer back stops after 10000 nodes and
prints `cycle`, so a list that loops back on itself fails instead of hanging. Shared parsing is in `HarnessText`.
A new harness goes at the **end** of the `ProblemHarness` enum (assets store the number) with a case in
`ProblemHarnesses.For`.

### Problem data in JSON

`Data/LeetGrind/Source/<id>.json` is the source of the terminal's problems. `ProblemImporter` (run by Build Playable
Scenes, or **Tools > LeetGrind > Import Data/LeetGrind/Source**) writes `Data/LeetGrind/Problem_<Title>.asset` from it
and **overwrites** it on every import, like the story importer: edit the JSON, not the asset.

```json
{
  "id": "two-sum", "title": "Two Sum", "harness": "TwoSum", "creditsReward": 15, "terminalOrder": 1,
  "description": ["line", "line"],
  "examples": [{ "name": "example 1", "input": "[2,7,11,15]; 9", "expected": "[0,1]" }],
  "hidden":   [{ "name": "negatives", "input": "[-3,4,3,90]; 0", "expected": "[0,2]" }],
  "java": { "starter": ["line", "line"], "reference": ["line", "line"] }
}
```

`three-sum.json` has `"fillEmptyOnly": true` and `"asset": "Problem_ThreeSum"`: it only fills the hand-written asset's
empty fields (its reward and order), so its text and tests stay as written. The expected answers were computed by
separate Python implementations, and every Java reference solution passes them.

**Smoke test** (`LeetGrindSmokeChecks`):
- on the title screen: the six problems are in the catalog in order, each with a reward; every test fits its harness;
  the harnesses compare as above; and each reference solution passes every test while each starter fails
- in the Hub, before the menu checks: the workstation lists the six in order (paused); Two Sum submitted with its
  reference pays 15 credits, is marked solved and is in the save file; solving it again pays nothing; closing resumes

## Python (stretch #8)

The editor's tab bar has a **language button**, `language = "java";`. Clicking it switches the code box between the
languages the problem has starter code for (`CodingProblem.Supports`): Java and Python, for every problem including
the Opening's Three Sum. The file tab follows (`Solution.java` / `solution.py`). Each language keeps its own draft for
the run (`RunStats` key `<id>` for Java, `<id>:python` for Python), `reset();` restores that language's starter code,
and the last language picked is saved (`SaveData.codeLanguage`) and used the next time the editor opens.

**Runner** (`PythonRunner`, settings `PythonRunnerSettings` on the editor: timeout 5 s, `-I -B -X utf8`, output cap,
path `python/python.exe`): writes `main.py` (the harness's driver) and `solution.py` (the player's code) to a new
folder under `temporaryCachePath/PythonRunner`, runs `python main.py` on a worker thread, and on timeout or cancel
kills the whole process tree. The process handling (`ToolProcess`: start hidden, capped stdout/stderr, deadline,
`taskkill /T /F`, folder deletion with retries) is shared with `JavaRunner`, and C++ (stretch #11) uses it too.

**Driver** (`PythonDriver`, one `IPythonHarness.BuildPython` per harness):
- `from typing import *` is in scope, as on LeetCode, so `List[int]` and `Optional[ListNode]` work.
- It compiles `solution.py` itself. A syntax error, an error in the file's top-level code, or a missing
  `class Solution` method prints `line N: ...` (or `test harness: <signature hint>`) and `error: compilation failed`
  on stderr. The judge shows that as a **Compile Error** on the player's own line.
- Per test, it captures what the code prints, catches anything it raises (reported as `IndexError: ... (line 4)`,
  with the line in `solution.py`), and prints the same marked lines as the Java `Main`. `CodeJudge` grades both
  languages with the same code and the same `Matches`.
- Answers are formatted like Java's: `None` is `null`, `True`/`False` are `true`/`false`, and lists, tuples and sets
  print as `[a,b]`. Reverse Linked List defines `ListNode(val=0, next=None)` in the player's scope.
- The recursion limit is 20000, so recursive solutions on the 5000-node list work.

**Data**: each `Source/<id>.json` has a `"python": { "starter": [...], "reference": [...] }` block, imported into
`Python Starter Code` and `Python Reference Solution` (Three Sum's too, because those fields were empty).

**Without Python** (`StreamingAssets/python` missing): Run and Submit show `Couldn't Run` with "Python not found",
like a missing JDK. Setup: README step 5 (the Windows embeddable package, 64-bit, from python.org). Its
`LICENSE.txt` ships in the build with it, and the credits roll names CPython.

**Smoke test**:
- `PythonSmokeChecks`, on the title screen:
  - Python and its `LICENSE.txt` are found
  - hello world prints
  - an endless loop times out at 5 s, its process is gone, and the game kept rendering frames
  - a missing Python gives a clear error, and the temp folders are cleaned up
  - through the judge on Two Sum: a syntax error is reported on line 3, a missing method shows the signature, and
    an exception is reported on line 4 with what the code printed
- `LeetGrindSmokeChecks.Catalog`: every problem has Python starter and reference code, every Python reference passes
  every test, and every Python starter fails.
- In the Hub, the second Two Sum solve switches to Python with the language button:
  - the starter code and the `solution.py` tab are shown
  - the reference passes
  - the choice is saved
  - reopening comes back in Python with its draft, and switching to Java brings back the Java draft

## C++ (stretch #11)

The language button cycles java -> python -> cpp. Every problem has C++ starter and reference code (`"cpp"` blocks in
`Data/LeetGrind/Source/*.json`, imported into `CodingProblem.cppStarterCode` / `cppReferenceSolution`); drafts are
saved per language (`id:cpp`).

- **Runner.** `CppRunner` (`CppRunnerSettings` on the editor) writes `main.cpp` (the driver) and `solution.cpp` (the
  player's code) to a temp folder, then runs two steps through `ToolProcess`, each under its own timeout with the
  whole process tree killed (`taskkill /T /F`) when it runs out: `g++ [Compiler Arguments] -o prog.exe main.cpp`
  (Compile Timeout, 30 s), then `prog.exe` (Run Timeout, 5 s). g++ is `StreamingAssets/cpp/bin/g++.exe` (w64devkit, x64;
  README step 6), with its `bin` put first on PATH. Default arguments: `-std=c++17 -O1 -static -pipe`, no caret or
  colour in the errors, at most 10. The folder is deleted after every run; a missing g++ is a clear error.
- **Driver.** `ICppHarness.BuildCpp` (every harness) uses `CppDriver.Build`: the common standard headers and
  `using namespace std;` (LeetCode-style), the problem's types (ListNode for Reverse Linked List), then
  `#include "solution.cpp"`, then `main()` which declares each test's arguments, calls `Solution().method(...)`,
  captures what it writes to `cout`, catches what it throws (`out_of_range: ...`, with no line: C++ exceptions don't
  carry one), and prints the same marked lines as Java and Python. `CodeJudge` grades all three the same way.
- **Errors.** `CppProgram` maps g++'s messages: `solution.cpp:4:12: error:` reads `line 4: error:`; anything in
  `main.cpp`, and a link error (declared but never written), reads `test harness:` with the signature hint under it.
  A crash stops the program: the judge names the Windows exit code (a bad pointer, a stack overflow, a division by
  zero, an abort).
- **Licenses.** `cpp/COPYING.MinGW-w64-runtime.txt` comes with w64devkit; `StreamingAssets/licenses/cpp/` (in Git)
  has the GPLv3 (`COPYING3.txt`), the GCC Runtime Library Exception (`COPYING.RUNTIME.txt`) and `NOTICE.txt` (what the
  compiler is and where its source is). All of it ships in the build's StreamingAssets.
- **Smoke test** (`CppSmokeChecks`, on the title): g++ and every license file found; hello world; an endless loop
  killed at the run timeout with its process gone and frames still running; a compile past a tiny timeout stopped with
  g++ killed; a missing g++; temp folders gone; through the judge, a compile error on line 4, a missing method's
  hint, an exception with what was printed, and a stack overflow named. `LeetGrindSmokeChecks.Catalog` also runs every
  problem's C++ reference (all pass) and starter (fails).
