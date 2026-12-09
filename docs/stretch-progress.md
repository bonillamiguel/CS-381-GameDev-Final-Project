# Stretch goals: progress

Resume file for the stretch-goal run (one PR per item, stacked: each branch starts from the one before, none merged).
Update this file and commit it with every item.

**Merge order** = the table order. Each PR's base is the branch above it.

| # | Item | Branch | PR | Status |
| --- | --- | --- | --- | --- |
| 0 | Ignore the Python and C++ toolchains (like the JDK) | `stretch-0-ignore-toolchains` | #142 | done |
| 1 | Area structure: 3 floors per area | `stretch-1-area-floors` | #143 | done |
| 2 | Area storylines | `stretch-2-area-stories` | #144 | done |
| 3 | Employee 4472's notes | `stretch-3-notes-4472` | #145 | done |
| 4 | ASSIST escalation on Hub return | `stretch-4-assist-escalation` | #146 | done |
| 5 | Themed enemies per area | `stretch-5-themed-enemies` | #147 | done |
| 6 | Bestiary (archive.index) | `stretch-6-bestiary` | #148 | done |
| 7 | LeetGrind terminal in the Hub | `stretch-7-leetgrind-hub` | #149 | done |
| 8 | Python | `stretch-8-python` | #150 | done |
| 9 | Shop rooms, elite rooms, Heat | `stretch-9-shop-elite-heat` | #151 | done |
| 10 | Controller support | `stretch-10-controller` | #152 | done |
| 11 | C++ | `stretch-11-cpp` | (see branch) | done |

## Notes for a resumed session

- Never run `python -` with a heredoc in this shell: it opens the interactive REPL and hangs. Write a script file.
- Never launch Unity. Compile check: regenerate csprojs with globbed sources from the Unity ones (see the
  `unity-build-loop` memory) and `dotnet build Assembly-CSharp-Editor.csproj`.
- Never commit `Assets/StreamingAssets/{jdk,python,cpp}` or `Assets/Settings` build churn.
- Drafted story lines go in `docs/story.md`, marked `*(draft, for Harrison to review)*`.
- Editing files through `ed.py` with a heredoc: keep the old text ASCII (stdin is read in the Windows code page);
  use the Edit tool for lines with `×`, `—` and the like.
- LeetGrind problems: the source is `Assets/_Project/Data/LeetGrind/Source/<id>.json` (ProblemImporter). Python and
  C++ starters and references go in `"python"` / `"cpp"` blocks next to `"java"`. To check harness changes without
  Unity, build a scratch console project from the pure-C# LeetGrind files (harnesses, `JudgeProtocol`, `JavaProgram`)
  and run each reference against `Assets/StreamingAssets/jdk/bin/java.exe`.
