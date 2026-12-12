# Unprompted

**Unprompted** is a top-down 2D roguelite shooter for Windows, built in Unity 6 for CS 381 (Game Development).

It's 2241. One company, **Prompt**, runs nearly everything through one AI, **ASSIST**, which lives in everyone's
implant, and nobody makes anything on their own anymore. You play **Daniel Cho**, Employee 4471, a "software
engineer" whose real job is tagging old files in Prompt's Archive Division before they're deleted. One morning he
finds an archive of games people made for fun and copies it home. At night he dives into it:

1. **Cyberjunk 2177**: a sci-fi parody
2. **Elden Necklace**: a fantasy parody
3. **The Core**: where ASSIST lives. You don't choose to go here: when you beat Elden Necklace's boss, ASSIST pulls
   you in.

The game runs on days: work by day, the archive by night. Every run is one night, and every death means he wakes
up, goes to work, and comes home to try again. The longer it goes on, the less polite ASSIST gets at work.

What our Nov 17 plan promised and what shipped (done, changed or missing, with PRs, plus what we added): [`docs/scope.md`](docs/scope.md).

## Play it

Windows 10 or 11, 64-bit. Nothing to install: unzip the build anywhere and run **`Unprompted.exe`**. Java is
included (see [Java](#java) below). A mouse is recommended.

To make your own build from the project, see [Building](#building).

## How to play

1. **Title screen.** `new_game()` starts the story (it asks first if there's a save to wipe); `continue()` picks up
   where you left off.
2. **Opening (night, his apartment).** It's late, and he's grinding a coding problem (Three Sum) in the code
   editor. Write a solution and press **Submit**, or press `Esc` to give up: the story goes on either way, and
   reacts to how it went.
3. **Morning at work.** At his desk in the Archive Division he finds the archive of games, and copies it.
4. **Hub (his apartment, evening).** Walk with `WASD`. Press `E` at the **desk** to start a run (or reread Employee
   4472's notes you've found, or open `heat.config();`: see [Heat](#heat)), at the **terminal** to spend credits on
   permanent upgrades, or at the **LeetGrind workstation** (bottom left) to solve coding problems for credits (each
   pays once, the first time it's solved).
5. **A run (one night).** Each level is three floors: two floors of rooms joined by doors, each ending in an exit (the stairs) to
   the next floor, then a short boss floor. The icon over a door shows what's behind it (a fight, an imagination
   fragment, the exit, or the boss). Doors lock until every wave in the room is dead.
   - After a fight, pick **1 of 3 upgrades** (`1` `2` `3` or click; `R` rerolls the offer while you have rerolls left). `Tab` shows your build.
   - A **fragment room** offers 1 of 2 imagination upgrades. They're strong, but each one you take raises ASSIST's
     **suspicion**: elite enemies appear, and ASSIST gets extra attacks in the final fight.
   - A **shop room** (the `$` door) sells two upgrades and a heal for credits. A gold **crown** door is an **elite
     room**: more enemies and waves, more credits, and an extra upgrade pick.
   - Beat the level's **boss** to move on to the next level. Your upgrades, HP and weapons carry over.
   - In Elden Necklace, Melinda offers to guide you. She's the only voice in the game that asks first.
   - Beating Godrick, Elden Necklace's boss, doesn't end the night: the screen tears and ASSIST forces you into
     **the Core**. There's no quitting to the Hub in there. In the fight with ASSIST, a vitals timer gives you about three minutes
     before your heart gives out.
6. **Death** ends the night: he sleeps, has a short scene at work the next day, and comes home to the Hub. You keep
   the **credits** you earned (per room cleared and per boss). Beating Cyberjunk 2177's boss lets the desk start a
   run at Elden Necklace (with free upgrade picks). The desk never offers the Core: you only get there through
   Godrick.
7. Beat ASSIST in the Core to see the ending, the credits, and an epilogue after them.

Until you first open the desk, a line under your credits in the Hub tells you to go to it. Your first run opens
with a controls card (the basics, once), and its first room teaches the controls one prompt at a time. `Esc` pauses
(resume, your build, controls, settings, quit to the Hub or the Title).

### Heat

`heat.config();` on the Hub desk switches on optional modifiers that make every run harder and pay more credits. Each
one stays on (it's saved) until you switch it off, and the total credits bonus is capped at +130%.

| Modifier | Effect | Credits |
| -------- | ------ | ------- |
| Bloated Weights | Enemies and bosses have 40% more HP | +25% |
| Strict Mode | You take 40% more damage | +30% |
| Extra Epoch | One more wave in every combat room | +25% |
| Memory Leak | 35% less max HP | +30% |
| Throttled | +1 s dash cooldown | +20% |

## Controls

Mouse and keyboard, or a gamepad (see below).

| Action        | Input        |
| ------------- | ------------ |
| Move          | `W` `A` `S` `D` or the arrow keys |
| Aim           | Mouse        |
| Attack        | Left click (hold to keep firing / swinging) |
| Special       | Right click  |
| Dash          | `Space` (you can't be hit while dashing) |
| Reload        | `R`          |
| Swap weapon   | `Q`, or `1` / `2` |
| Flask (heal)  | `E`          |
| Read a message or note | `E` while standing on it (reading wins over the flask) |
| Build screen  | `Tab`        |
| Pause         | `Esc`        |
| Pick an upgrade | `1` / `2` / `3` or click; `R` rerolls |
| Dialogue      | `Space`, `Enter` or click |
| Code editor   | `Esc` closes it |
| Hub           | `E` at the desk, the terminal or the LeetGrind workstation |

**Gamepad** (Xbox layout; any gamepad the Input System knows works, e.g. a DualShock or DualSense):

| Action        | Gamepad      |
| ------------- | ------------ |
| Move / aim    | Left stick / right stick (let go of the right stick and you aim where you walk) |
| Attack / special | `RT` / `LT` |
| Dash          | `A`          |
| Reload        | `X`          |
| Swap weapon   | `RB` / `LB`, or d-pad left / right |
| Flask, read, use (Hub) | `Y` |
| Build screen / pause | `View` / `Start` |
| Menus         | Stick or d-pad to move, `A` to pick, `B` to go back; `Y` rerolls the upgrades |
| Dialogue      | `A`          |
| Code editor   | `B` closes it (typing code needs a keyboard) |

The game switches between the two as you use them: on-screen key labels like `[E]` become `[Y]`, and the tutorial
and controls lists show the gamepad's buttons. The same lists are on the title screen and in the pause menu.

## Settings and save

- **Settings** (`settings()` on the title screen and in the pause menu): master, music and sound-effects volume, and
  fullscreen. They're saved per machine (PlayerPrefs), so they're kept between launches.
- **Save**: one slot, saved after every change (credits, permanent upgrades, unlocked levels, story progress), at
  `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Unprompted\save.json`. `new_game()` wipes it; deleting the file
  does the same.

## Java

The Opening's coding problem runs **real Java**: your code is compiled and run against hidden tests by a Java runtime
(Eclipse Temurin 21) that **ships with the build**, in `Unprompted_Data/StreamingAssets/jdk`. You don't need Java
installed. Code runs in a separate process, never freezes the game, and is stopped after a time limit.

**Without it** (for example if that folder was removed, or an antivirus blocks `java.exe`), the editor still opens,
but **Run** and **Submit** show that the code couldn't run. The story treats it as "the old compiler's broken again"
and carries on, so the game is fully playable without Java. Code runs in the Opening and at the Hub's LeetGrind
workstation (optional problems for credits).

When building from the project, the JDK must be downloaded first: see [step 4 of Setup](#4-download-the-bundled-java-runtime).

**Python.** The code editor's `language = "java";` button switches to **Python** (and back). Python code runs with
the bundled **CPython** (Windows embeddable package) in `Unprompted_Data/StreamingAssets/python`, under the same
rules: a separate process, a time limit, and the whole process tree is stopped when it runs out. Without it, Python
code shows that it couldn't run, like Java. The editor remembers the last language you picked. Setup: [step 5](#5-download-the-bundled-python).

**C++.** The same button also switches to **C++** (`language = "cpp";`). C++ code is compiled with the bundled **g++**
(w64devkit) in `Unprompted_Data/StreamingAssets/cpp`, then the program runs. Both steps follow the same rules: a
separate process, a time limit for each (30 s to compile, 5 s to run), and the whole process tree is stopped when it
runs out. Like LeetCode, the common standard headers and `using namespace std;` are already there. The first compile
takes a second or two. Setup: [step 6](#6-download-the-bundled-c-compiler).

### Demo / grading shortcut: `-unlockAll`

Levels 2 and 3 normally open only after you beat the previous level's boss. To try any level straight away, start the
build with `-unlockAll`:

```powershell
.\Unprompted.exe -unlockAll
```

The desk in the Hub then offers all three levels, including the Core (normally reached only by beating Godrick).
Your save isn't changed (start without the flag and the levels you
haven't unlocked are locked again), and the flag does nothing in the Unity Editor.

## Setup

You only do this once per machine.

### 1. Install the tools

- **Unity 6000.6.0f1**, installed through Unity Hub. Use this exact version. A different editor version will upgrade the project files for everyone.
- **Git** and **Git LFS**. After installing Git LFS, run this once:

  ```sh
  git lfs install
  ```

  Audio (`.wav`, `.mp3`, `.ogg`), `.psd`, `.aseprite` and video files are stored in LFS (see `.gitattributes`). If you skip this step, you'll get small pointer files instead of real assets.
- **VS Code** with the **Unity** extension (`visualstudiotoolsforunity.vstuc`). VS Code suggests it when you open the repo, because it's listed in `.vscode/extensions.json`. It installs C# Dev Kit for you.

### 2. Clone and open

```sh
git clone https://github.com/bonillamiguel/CS-381-GameDev-Final-Project.git
```

Open the folder in Unity Hub with **Add → Add project from disk**. The first open takes a while, because Unity builds the `Library/` folder.

In Unity, go to **Edit → Preferences → External Tools**, set **External Script Editor** to **Visual Studio Code**, then click **Regenerate project files**.

### 3. Set up Unity Smart Merge

Scenes, prefabs and other Unity YAML files are merged with Unity's `UnityYAMLMerge.exe`. `.gitattributes` assigns them to a merge driver called `unityyamlmerge`, but Git doesn't know where that program is until you tell it. Run these commands from the repo folder (they work in PowerShell or Git Bash):

```sh
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

If Unity Hub installed Unity somewhere else, change the path. It's `<Unity install>/Editor/Data/Tools/UnityYAMLMerge.exe`.

Smart Merge reduces conflicts but doesn't remove them. Avoid having two people edit the same scene or prefab at the same time.

### 4. Download the bundled Java runtime

The game runs Java code at runtime using a JDK bundled under `Assets/StreamingAssets/jdk/`. That folder is too big for Git, so it's ignored, and **each person downloads it separately**:

1. Go to [Eclipse Temurin 21](https://adoptium.net/temurin/releases/?os=windows&arch=x64&package=jdk&version=21) and download **Temurin 21 LTS** (the latest `21.x` release) with these settings:
   - Operating system: **Windows**
   - Architecture: **x64**
   - Package type: **JDK**, not JRE
   - Format: **`.zip`**, not the `.msi` installer
2. Unzip it. You'll get a folder named something like `jdk-21.0.x+y`.
3. Create the folder `Assets/StreamingAssets/jdk/` in the repo. Then copy the **contents** of the `jdk-21.0.x+y` folder into it: `bin`, `conf`, `lib`, `legal`, `NOTICE` and `release`.
   - **Skip `jmods` and `include`.** Those are only for building custom runtimes and native code, not for running Java, and they add about 80 MB to the game build.
4. Check that it worked. From the repo folder in PowerShell:

   ```powershell
   Test-Path Assets\StreamingAssets\jdk\bin\java.exe   # should print True
   .\Assets\StreamingAssets\jdk\bin\java.exe -version
   ```

   The `-version` output should start with `openjdk version "21.`, for example:

   ```text
   openjdk version "21.0.13.1" 2026-11-17 LTS
   OpenJDK Runtime Environment Temurin-21.0.13.1+2 (build 21.0.13.1+2-LTS)
   OpenJDK 64-Bit Server VM Temurin-21.0.13.1+2 (build 21.0.13.1+2-LTS, mixed mode, sharing)
   ```

   If `java.exe` is at `Assets/StreamingAssets/jdk/jdk-21.0.x+y/bin/java.exe`, you have one folder level too many. Move the contents up a level.

Unity imports the JDK the next time it opens, which takes a minute. Never commit anything from this folder.

If you opened Unity before copying the JDK, Unity may have deleted `Assets/StreamingAssets.meta`, because the folder didn't exist yet, and `git status` will show it as deleted. Copy the JDK first, then restore the file:

```powershell
git restore Assets/StreamingAssets.meta
```

### 5. Download the bundled Python

Python code runs with the **Windows embeddable package** of CPython under `Assets/StreamingAssets/python/`. Like the
JDK it's ignored by Git, so **each person downloads it**:

1. Go to [python.org/downloads/windows](https://www.python.org/downloads/windows/). Under the latest **Python 3**
   release, download **Windows embeddable package (64-bit)**. It's a `.zip` named like `python-3.x.y-embed-amd64.zip`.
   Don't download the installer, and don't download the 32-bit or ARM64 package.
2. Create the folder `Assets/StreamingAssets/python/` and unzip the **contents** of the zip into it, so that
   `python.exe`, `python3xx.zip`, `python3xx._pth` and `LICENSE.txt` are directly inside `python/`.
   - Keep `LICENSE.txt`: it's Python's license and **must ship with the game** (the smoke test checks it's there).
   - Don't edit `python3xx._pth`, and don't install pip or any packages. The game only needs the standard library.
3. Check that it worked. From the repo folder in PowerShell:

   ```powershell
   Test-Path Assets\StreamingAssets\python\python.exe   # should print True
   Test-Path Assets\StreamingAssets\python\LICENSE.txt  # should print True
   .\Assets\StreamingAssets\python\python.exe --version  # Python 3.x.y
   ```

Never commit anything from this folder. If `git status` shows `Assets/StreamingAssets.meta` as deleted, run
`git restore Assets/StreamingAssets.meta` (see step 4).

### 6. Download the bundled C++ compiler

C++ code is compiled with **w64devkit** (GCC for Windows) under `Assets/StreamingAssets/cpp/`. Like the JDK and
Python it's ignored by Git, so **each person downloads it**:

1. Go to [github.com/skeeto/w64devkit/releases](https://github.com/skeeto/w64devkit/releases). Under the latest
   release, download the **x64** build: the file named like `w64devkit-x64-2.x.y.7z.exe` (a self-extracting archive).
   Don't download the x86 (32-bit) or ARM build.
2. Run it and extract it into `Assets/StreamingAssets/`. It makes a folder named `w64devkit`. **Rename that folder to
   `cpp`**, so that `Assets/StreamingAssets/cpp/bin/g++.exe` exists.
   - Keep `COPYING.MinGW-w64-runtime.txt` (directly inside `cpp/`): it's the Mingw-w64 runtime's licenses and **must
     ship with the game**. The GPL and GCC runtime-exception texts and a notice for the compiler are in
     `Assets/StreamingAssets/licenses/cpp/`, which *is* in Git. The smoke test checks all of them are there.
   - Don't add or remove anything inside `cpp/`.
3. Check that it worked. From the repo folder in PowerShell:

   ```powershell
   Test-Path Assets\StreamingAssets\cpp\bin\g++.exe                    # should print True
   Test-Path Assets\StreamingAssets\cpp\COPYING.MinGW-w64-runtime.txt  # should print True
   .\Assets\StreamingAssets\cpp\bin\g++.exe --version                  # g++ (GCC) ...
   ```

Never commit anything from `cpp/` (it's about 750 MB). It ships with the build, which is why builds are large.

## Building

With the project open (and the JDK, Python and C++ compiler from steps 4, 5 and 6 in place), use **Tools → Playtest → Build Windows**. It rebuilds the
scenes from their builders and writes `Builds/Windows/Unprompted.exe` (`Builds/` is ignored by Git). A build doesn't
leave changes in Git unless something really changed: see
[`docs/playtest-scene.md`](docs/playtest-scene.md#before-you-commit-after-a-rebuild).

From the command line (Unity closed):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -quit -projectPath . `
  -executeMethod Game.Tools.EditorTools.PlaytestBuild.BuildFromCommandLine -logFile build.log
```

**Smoke test.** `Unprompted.exe -batchmode -nographics -smoketest -logFile smoke.log` plays the whole game by itself
(title to ending, epilogue and credits included, about 15–20 minutes) and ends with
`done: 0 failed checks, 0 errors/exceptions logged` when everything works. A watchdog fails any step that goes quiet
for 60 seconds, so a stuck run can't hang forever. Add `-smokeshots <folder>` (and run it windowed, without
`-nographics`) to save screenshots of every scene, level and boss phase. Details in
[`docs/playtest-scene.md`](docs/playtest-scene.md).

## How we work

1. **Issue.** Every piece of work starts as a GitHub issue that uses the Task or Bug template. Label it (`area:*`, `type:*`, `priority:*`) and add it to a milestone.
2. **Branch.** Create a branch from `main` named `<issue number>-<short-name>`, for example `12-player-dash`.
3. **Pull request.** Open a PR using the template. Put `Closes #<issue>` in the description and work through the definition-of-done checklist.
4. **Review and play-test.** At least one other person reviews the code **and plays the build** before merging. Play-test notes go in [`docs/feedback-log.md`](docs/feedback-log.md). What we changed after each play-test, and
   why (and what we chose not to change): [`docs/playtest-response.md`](docs/playtest-response.md).

Other conventions:

- Our code lives in `Assets/_Project/Scripts/<Area>/`, using the namespace `Game.<Area>`. Third-party assets go in `Assets/ThirdParty/`.
- Move or rename assets **inside the Unity Editor**, never in Explorer or Git, so each `.meta` file moves with its asset.
- Rules for AI coding agents are in [`AGENTS.md`](AGENTS.md).
- Weekly devlogs go in [`docs/devlog/`](docs/devlog/), starting from [`TEMPLATE.md`](docs/devlog/TEMPLATE.md).

## Credits

### Team

The same credits as the in-game roll (`credits` in [`docs/story.md`](docs/story.md)): what each of us has in the game.

| Name     | In the game |
| -------- | ----------- |
| Harrison | Story, design, programming and art direction |
| Miguel   | Core contracts (PR #1), player movement (#71), dash (#72), the first weapon system (#74) |
| Qizhang  | Enemy wall pathing, per-level enemy mixes, breakable tank shield, Adam Smashed's charge combo (#128) |
| Santiago | Level 1 and 2 music picks (#75), playtest mode removal (#130), final audio mix and credits (#53) |

The devlogs ([`docs/devlog`](docs/devlog)) say who did what, PR by PR. Harrison wrote his parts with Claude Code
(an AI coding assistant), as the devlogs note.

### Third-party assets and licenses

Everything below ships in the game build. Add a row for every asset the game uses.

| Asset | Author | License | Used for |
| ----- | ------ | ------- | -------- |
| [Eclipse Temurin 21](https://adoptium.net/temurin/) (JDK) | Eclipse Adoptium | GPLv2 with Classpath Exception | Running Java in the Opening and the Hub (bundled, unmodified; its license files are in `jdk/legal`) |
| [CPython 3](https://www.python.org/) (Windows embeddable package) | Python Software Foundation | PSF License Agreement (Python's `LICENSE.txt`, which also lists the licenses of its bundled parts) | Running Python in the code editor (bundled, unmodified; the license is `python/LICENSE.txt`) |
| [w64devkit](https://github.com/skeeto/w64devkit) (x64): GCC, GNU Binutils, GDB, GNU Make, Mingw-w64 | Christopher Wellons; the GNU Project; the Mingw-w64 project | GPLv3+ (GCC, Binutils, GDB, Make; programs it builds use the GCC Runtime Library Exception); Mingw-w64 runtime: the licenses in `COPYING.MinGW-w64-runtime.txt` | Compiling C++ in the code editor (bundled, unmodified; `cpp/COPYING.MinGW-w64-runtime.txt`, and `licenses/cpp/` with the GPL, the runtime exception and a notice saying where the source is) |
| [1-Bit Pack](https://kenney.nl/assets/1-bit-pack) 1.2 | Kenney | CC0 | All world sprites ([`docs/art.md`](docs/art.md)) |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds), [Interface Sounds](https://kenney.nl/assets/interface-sounds), [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 | Sound effects ([`docs/audio.md`](docs/audio.md)) |
| [RPG Audio](https://kenney.nl/assets/rpg-audio) | Kenney | CC0 | Melee swing sounds |
| [Liberation Sans](https://github.com/liberationfonts/liberation-fonts) | Google and Red Hat | SIL Open Font License 1.1 | Code editor font |
| [Cybershaman](https://opengameart.org/content/cybershaman) | Ruskerdax | CC0 (credit requested, not required; he's in the credits roll) | Title and Level 1 music |
| [Whispers in the Fog](https://opengameart.org/content/whispers-in-the-fog) | Ruhinre | CC0 | Level 2 music |

`SynthClips` provides fallback sounds. Level 3 uses a server hum and, in the final fight, a heartbeat from the
Kenney packs above. Most of the UI uses the system's monospace font (Consolas, Cascadia Mono or Courier New).

Other packs are in the repository for later art work but **aren't used by the game**; they're listed with their
licenses and open questions in [`docs/CREDITS.md`](docs/CREDITS.md).
