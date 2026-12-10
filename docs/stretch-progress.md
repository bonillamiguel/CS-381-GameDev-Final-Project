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
| 11 | C++ | `stretch-11-cpp` | #153 | done |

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

## S1 build and smoke run (Builds/Unprompted-S1)

First real build of the whole stack: built, smoke test `5 failed checks, 0 errors`. Fixed on the branch each came from
(later branches rebased on top, force-pushed):

| Fail | Cause | Fixed on |
| --- | --- | --- |
| `notes_4472/ stays shut with no notes found` | `DeskMenu.OpenNotes()` only relied on the greyed-out button | 3 |
| `L1-2/L2-2/L3-2 the second floor starts in the landing` | `FloorAssetBuilder` gave every room floor the start room; the `Room_L*_Landing` prefabs were never used (existing floor-2 assets are moved over on the next build) | 1 |
| `L3 0 enemies drawn with real sprites` | the pathing check restored the time scale it found, which was a hit-stop's slow motion left by the Hallucination roster check | 5 |

Unity-generated assets and `.meta` files from the build (including the `.cs.meta` of every new script, which were
never committed) went to the earliest branch where they're valid: every script, field and asset they reference
exists there, and story / problem assets match that branch's `docs/story.md` section or JSON. Scenes need item 10/11
scripts, so they're on 11.

Build size: the player's copy of `StreamingAssets/cpp` is trimmed after the build (`CppBuildTrimmer`,
`CppToolchainTrim`): 727 MB -> 309 MB. Every C++ reference still passes and every starter still fails against the
trimmed copy (checked outside Unity with PATH limited to Windows' system folders).

## S2 build and smoke run (Builds/Unprompted-S2)

694 MB (C++ toolchain trimmed 727 -> 309 MB). Smoke `4 failed checks, 0 errors`:

| Fail | Cause | Fixed on |
| --- | --- | --- |
| `L1-2/L2-2/L3-2 the second floor starts in the landing` | the S1 migration used `EditorAssetUtil.Set`, which the create-only policy skips on existing assets; `MoveToLanding` now writes the field directly. The three `Floor_L*_2_*` assets change on the next build and get committed on 5. | 1 |
| `L1 one shop room off the main path (0)` | seed-dependent since #151 (S1 logged the same warning on the unchecked quit-to-Hub run): with two combat rooms, the fragment rooms can take every free door. `FloorGenerator` retries with the next seed (Layout Attempts, 25); the smoke test sweeps 30 seeds of every room floor | 9 |
