# Dialogue (#47)

Code: `Scripts/Story/DialogueRunner.cs` (namespace `Game.Story`); data type `Scripts/Core/Data/DialogueData.cs`.

## Lines are data

A conversation is a **`DialogueData`** asset (Create > Unprompted > Dialogue, kept in `Data/Dialogue/`): an **Id**
and a list of **Lines**, each with a **Speaker** (shown above the text), the **Text**, and an optional **Portrait**
(a sprite). Never put dialogue lines in code.

`Data/Dialogue/Dialogue_Placeholder.asset` has three `[placeholder]` lines for testing the box. The real dialogue
replaces it (or goes in new assets).

## Playing one

The `DialogueBox` canvas (`DialogueRunner`) is built into the three level scenes by Build Playable Scenes:

```csharp
runner.Play(dialogue);   // false if a conversation is already playing (or it has no lines)
runner.IsPlaying
```

- The box sits at the bottom centre: the speaker's name, the line typed out letter by letter (`Characters Per
  Second`, 45; unscaled time, so it types while the game is paused), and the portrait on the left when the line has
  one. Without a portrait the text uses the whole box.
- **Space**, **Enter** or a **left click**: the first press finishes the line being typed; the next press goes to the
  next line. After the last line the box closes. Presses in the first 0.2 s are ignored (`Input Grace`), so the key
  that started the conversation doesn't skip its first line. `// [Space] continue` shows when a line is fully typed.
- **The HUD hides** while a conversation is open (`HudController`, `Hide During Dialogue`), so the box never covers
  or sits under the weapon panel; it comes back when the conversation ends.
- **Gameplay is paused** (`GamePause`) while it plays: time stops and the player's controls are off. The build
  screen won't open either.
- **Events** (`GameEvents`): `DialogueStarted(DialogueData)` when it opens, `DialogueEnded(DialogueData)` when it
  closes after its last line.

**Debug (Editor only)**: **F7** in a level plays **Debug Dialogue** (the placeholder).

**Smoke test** (Level 1, `PlaytestSmokeTest.TestDialogue`):
- the placeholder plays paused and raises `DialogueStarted`
- line 1 types out with its speaker
- the first press finishes the line, the next goes to line 2
- a line finishes typing by itself while paused
- after the last line it closes, raises `DialogueEnded`, and the game resumes

## Story lines (#48)

Every line the game plays is in **`docs/story.md`** (the script; imported into `Data/Dialogue/Story/`). Where they play:

| Lines | Played by |
| --- | --- |
| `opening-*` | `OpeningSequence` (Opening scene) |
| `work-*` | `WorkplaceSequence` (Workplace scene): the first morning, then a work day after every run |
| `hub-first-evening`, `hub-evening` | `HubDirector` when he comes home (the first evening once, then "Evening.") |
| `shop-buy-<upgrade id>` (his line), `shop-first-purchase` (ASSIST, first purchase ever) | `UpgradeShopScreen` after buying a permanent upgrade |
| `level-2-intro`, `level-3-intro` | `StoryTriggers` (Level 2 / 3 scene) when the floor starts |
| `boss-adam`, `boss-godrick`, `boss-assist` | `StoryTriggers` the first time the player enters the boss room |
| `boss-<boss>-phase2` | `StoryTriggers` when the level's boss starts its second phase (Boss Phase 2) |
| `melinda-*`, `floor-2-3-outro-melinda` | `MelindaGuide` (Level 2): the meeting with its choice, her floor lines, the outro swap |
| `elden-first-message`, `elden-fixed-messages`, `elden-it-was-right`, `elden-4472-message` | `GroundMessages` (Level 2) |
| `suspicion-tier-1..3` | `SuspicionTracker` when the run's suspicion reaches each tier |
| `ending-*`, `credits` | `EndingSequence` (Ending scene) |

ASSIST only ever calls him "Employee 4471". Drafted lines are marked in docs/story.md.
