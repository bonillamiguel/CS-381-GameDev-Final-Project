# Bug bash (#54), December 8

## What was run

- **Full smoke test, headless** (`-batchmode -nographics -smoketest`): 5 runs while this batch was made, each
  `done: 0 failed checks, 0 errors/exceptions logged`.
- **Full smoke test, windowed** at 1600x900 with `-smokeshots`: 2 runs (before and after the fixes), 0 failed checks. All
  32 screenshots (title, opening editor, Hub, shop, level select, Hub menu, HUD, combat in every level, dialogue, Java
  editor, build screen, pause / controls / settings, fragment room, held weapons, every boss, victory, death, ending)
  were checked for overlapping UI and text running out of its box.
- **Logs** searched for errors, exceptions, warnings, nulls and missing references: nothing from our code, only Unity's
  null-graphics notices in headless mode.
- **Code review for softlocks**: every `GamePause.Pause` has a matching `Resume`, including in `OnDisable` (Hub level
  select, shop, Java editor, dialogue, build screen, fragment screen, pause menu, upgrade screen). Scene loads and new
  runs call `GamePause.ResetAll`. The pause and build screens can't open over another pausing screen, and the upgrade
  screen waits for one to close.

## Found and fixed

| # | Screen | Problem | Fix |
| --- | --- | --- | --- |
| 1 | Title → `new_game()` confirm, `controls()` | The windows were 97% opaque, so the title menu's text showed through behind "Start over?" | Windows over the title menu are fully opaque (`PlaytestUiBuilder.BuildTitle`) |
| 2 | Fragment room, nothing left to offer | "take one?" showed together with "nothing left here. someone already took it." | `FragmentScreen` hides the heading when it offers nothing (new `heading` field, wired by the builder); smoke check added |
| 3 | Any dialogue in a level | The dialogue box covered part of the minimap (bottom-left corner) | The minimap fades out while a conversation is open (`MinimapView`, `DialogueStarted` / `DialogueEnded`, **Dialogue Alpha**); smoke checks added |
| 4 | Ending, walk home | The walking player was hidden behind the dialogue box | The Ending camera sits 1.3 units lower, so the street is above the box (`MetaSceneBuilder.BuildEnding`) |

## Checked, no problem

- No error, exception or missing-reference log line in any run.
- No softlock found: every pause path resumes, and the smoke test leaves each screen (upgrade, fragment, build, pause,
  dialogue, Java editor, shop, level select, death, victory, ending) and checks the game runs again.
- The Java editor's output is cut off at the bottom of its pane, but the pane scrolls.
- The HUD's weapon panel grows to fit the longest weapon line (Noonveil's `ammo = null; // noonveil`).
- The ending's notification pile-up overlaps on purpose.
- Stuck enemies: 0 stuck fallbacks in every run (#129).

## Not fixed (minor, left as they are)

- The Hub menus are 97% opaque like every other in-game window, so the player sprite can be seen faintly through them.
  Nothing collides, so they were left alone.
- One screenshot (`level2_pickup`) shows an empty room, taken while the camera was still moving to the next room. It
  didn't happen in the other run, and the pickup check passed both times.
- `killed_by = "unknown"` on the death screen only happens in the smoke test, which kills the player without a source.
