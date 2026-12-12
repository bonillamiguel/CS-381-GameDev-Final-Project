# S8: the new script (docs/script-v2.md) and the look

Resume file for the S8 run. One PR per item, stacked (each branch starts from the one before; none merged). After each
item: commit, push, open its PR, update this table, then start the next. The stretch stack below (#142-#153) is merged
into main (Dec 9, 2026, merge commits, in order).

**Source of truth:** `docs/script-v2.md`. `docs/story.md` is rewritten from it (parody names only; Daniel's speaker label
stays `4471`; archived voices are `JACKIE BELLS`, `JOHNNY SILVERWARE`, `ADAM SMASHED`, `NARRATOR`, `CASTLE GUARD`,
`GODRICK`, `MELINDA`). Each item owns its story.md sections.

| # | Item | Branch | PR | Status |
| --- | --- | --- | --- | --- |
| 1 | World and names | `s8-1-world-names` | #154 | done |
| 2 | Opening and day cycle (Workplace scene, work days) | `s8-2-day-cycle` | #155 | done |
| 3 | Hub objects, ASSIST at home, purchase lines | `s8-3-hub` | #156 | done |
| 4 | Levels 1-2 beats, Melinda, 4472's message | `s8-4-levels-1-2` | #157 | done |
| 5 | Fragments as traces of real people | `s8-5-fragments` | #158 | done |
| 6 | Forced Core | `s8-6-forced-core` | #159 | done |
| 7 | Ending, lobby, epilogue, frog game | `s8-7-ending` | #160 | done |
| 8 | Lighting and post-processing | `s8-8-lighting` | #161 | done |
| 9 | Maps: room sets, landmarks, props | `s8-9-maps` | #162 | done |
| 10 | Atmosphere: weather, particles, parallax | `s8-10-atmosphere` | #163 | done |
| 11 | Game feel | `s8-11-game-feel` | #164 | done |
| 12 | Story scenes and UI look | `s8-12-scenes-ui` | #165 | done (S9 reviewed; look pass 3, S10-S11 fixes, the S12 balance pass, the S13 and S14 fixes done; waiting for the S14 build) |

Design decisions (keep to them when resuming):

- Dialogue special speakers (handled by `DialogueRunner`, not shown as a name): `card` (full-screen card), `title`
  (a game's title card: `NAME | tagline`), `system` (system text in the box, terminal style), `choice` (`A | B`
  buttons; the pick is `DialogueRunner.LastChoice`). Everything else is a speaker label.
- The story importer deletes `Data/Dialogue/Story` assets whose id is no longer in `docs/story.md`.
- Never launch Unity. Compile check: `node <scratchpad>/cc/cc.js <repo> <out>` (see S8 build 2 below).
- Builder-made assets are create-only: changing an existing asset needs a one-time migration that writes the field
  directly when it still holds the old value (see `FloorAssetBuilder.MoveToLanding`). Look, dressing and atmosphere
  assets instead carry a `builderVersion`: raise the builder's `Version` and the next build rebuilds them once
  (`EditorAssetUtil.RebuildIfOlder`).
- Push after every commit.
- Shared contract changes (Scripts/Core) are additive only and listed in the PR and below.

Shared contract changes so far: none.

Build-generated files (dialogue assets, floor assets, scenes) are not hand-edited: the user's S8 build regenerates them,
and they are committed afterwards on the top branch.

### Item notes

1. **World and names.** Floors renamed (Konbini Plaza, Arasnacka Tower, Limpgrave; existing assets migrated once by
   `FloorAssetBuilder.RenameFromOld`); the floor builder now always writes each floor's beats from the script (a beat
   the script doesn't have is cleared). Every floor beat rewritten from the script; floor cards and Cyberjunk's
   save-file and title cards are `card` / `title` lines. The bestiary's "inspired by" lines no longer name the real
   games. Title screen: "Prompt // Archive Division, floor 31 // 2241". Smoke: script beat map per floor, cards in
   order, system text, floor names, no retired or real names.
2. **Opening and day cycle.** Opening ends with "ASSIST, mute." and goes to the new Workplace scene (built by
   `MetaSceneBuilder.BuildWorkplace`: office, rows of desks, floor 31, skyline windows; art keys `work.*`). First
   morning: the archive title on his monitor, copied to his implant; first evening at home copies it to the old laptop.
   Every run end (death, quit, sleep()) -> `DayCycle.EndOfRun` -> a work day (tier lines by runs/furthest level,
   details, Core-death line, empty-chair card after note 9, Esc skips) -> `hub-evening`. Old Hub-return tiers and
   opening morning/archive lines are gone. Save: `archiveFound`, `firstEveningSeen`, `workDays`, `lastWorkDetail`,
   `diedInCore`, `emptyChairCardSeen` (older saves with runs upgrade to archive found). Smoke: MetaSmokeFlow covers
   the opening card and mute, first morning/evening, work days 1-3 (polite, Core line, skip), tiers, and the
   threatening day with the empty chair after the full run.
3. **Hub.** `ApartmentObject` (Hub): window, old laptop, fridge door; dragon drawing / dice after their fragments
   (archive.index entry unlocked = picked); laptop opened again after reaching Elden Necklace. E plays each line once
   (`apartmentSeen`); E picks the closest thing in range (`HubInteractable.DistanceToPlayer`). ASSIST at home: one
   line an evening, each once (`assistHomeSeen`). Purchase lines and suspicion lines from the script. Art keys
   `hub.fridge`, `hub.drawing`, `hub.dice`, `hub.laptop`, `hub.laptop.open`. Smoke: `MetaSmokeFlow.Apartment` (first
   evening: window; after the full run: the reopened laptop, drawing/dice match the save), ASSIST's LeetGrind line.
4. **Levels 1-2.** `DialogueRunner` gains the `choice` speaker (`A | B` buttons; `Choose(i)`, `LastChoice`; Advance()
   from code picks the selected one). `StoryTriggers`: Boss Phase 2 line (polls the boss room's `IPhasedBoss`), and
   `IBeatSwap` components on its GameObject can swap a beat. `MelindaGuide` (Level 2, on StoryTriggers): Site of Lace
   in Limpgrave's landing room, meeting + choice (lasts the run), her floor lines, swaps Godrick's outro for
   `floor-2-3-outro-melinda`. `GroundMessages`: fixed messages (warning in Stormfail's landing room + "...It was
   right." after the next combat room clears; 4472's "keep going." two rooms in, "...4472." only with note 4; "you can
   do this. we all did." by Godrick's door), first-message line; the two joke messages cut, Ser_Clank's moved to the
   fixed set. Level 3's phase-2 line is left for item 6. Art keys `l2.melinda`, `l2.lace`. Smoke: `EldenSmokeChecks`.
5. **Fragments.** Bestiary fragments: "archived from" = the trace, new "reminds him of" field (`BestiaryEntryData
   .RemindsHimOf` / `SecondField`, screen `fragmentBodyFormat`), area "unindexed files". Fragment card lines
   (codeLine) from the script, migrated once on existing assets (`StarterUpgradeBuilder.MoveFragmentLines`). His pickup
   line: `FragmentLines` (Story, on StoryTriggers' object) on `GameEvents.FragmentCollected`. Smoke: L1 pick plays it.
6. **Forced Core.** The hijack is the first part of `level-3-intro` (lines before its card): `CoreSequence` (Story, on
   StoryTriggers' object in Level 3) shows a full-screen tear and cuts the music until the card. `PauseMenu`:
   quit_to_hub() disabled from Level 3 ("// logout disabled"). Desk level select stops at Level 2
   (`HubDirector.deskMaxLevel`; -unlockAll still all). ASSIST phase 2 line, swapped for the fragment-won't-run version
   when a fragment was taken. `RunEndScreen` death line by level (`death-lines`; vitals = Core). After ASSIST: hum
   stops on the system line (`AudioManager.StopMusic`, new), debug-port panel uploads the frog game on his last line.
   Smoke: `CoreHijack`, `CoreLogoutDisabled` (also with -unlockAll), phase-2 fragment line, upload, death line, level
   select = 2 levels (a level-select run now starts at Level 2).
7. **Ending.** `EndingSequence` rewritten: Dawn, Notifications (4, stacked, on a black under-canvas so runner cards
   show over it), Lobby (camera moves to `LobbyOrigin` (0, 30): glass wall, ACCESS DENIED, clearer + box at his desk,
   empty chair only with 9 notes), WalkOut, Card, Credits â†’ Epilogue. New `EpilogueSequence` + `Epilogue` scene
   (`MetaSceneBuilder.BuildEpilogue`, office shared with Workplace via `Office()`), `ProgressionData.EpilogueScene`.
   The frog game's title screen is shown (UI); the tiny playable frog level (stretch) is skipped. Art keys
   `ending.box`, `ending.reader`, `epilogue.employee`, `epilogue.dragon`, `frog.frog`. Smoke: `MetaSmokeFlow.Ending`
   + `Epilogue`.
8. **Lighting.** `LevelLookData` (Art; `Data/Art/Look/LevelLook_L1..L3`, create-only via `LevelLookBuilder`, built
   after `ArtApplier.ApplyAll`): global light, player light, room accent lights (L1 flickers), bloom, vignette, colour
   adjustments. `LevelLighting` (Art, "Lighting" object in each level scene with a global Volume; profile built at
   runtime). Level cameras render post-processing (`UniversalAdditionalCameraData`). Player sprites and telegraphs use
   `Sprite-Unlit-Default` (`Telegraph.DefaultMaterial`, static, set by the lighting). `PlaytestSceneBuilder
   .CreateGlobalLight` / `AddLighting` are public so story scenes can reuse them (item 12). Smoke:
   `LookSmokeChecks.Lighting` per level. Tune after the screenshots.
9. **Maps.** Room layouts stay per level (prefabs untouched); each floor's room set is a `FloorDressingData`
   (`Data/Art/Dressing/Dressing_L{l}-{f}`, create-only via `FloorDressingBuilder`, Kenney cells): wall props, open
   props, decals, cover over obstacles, tile tints, a landmark room (StartRoom / EndRoom / NoteRoom) built from fixed
   pieces, Konbini Plaza's alarm lights. `RoomDressing` (Art, in each level scene) places it a frame after generation,
   with its own System.Random (gameplay randomness untouched), no colliders. Table in docs/art.md. Smoke:
   `LookSmokeChecks.Dressing` on every floor (dressed, no room under the minimum, landmark pieces, no colliders,
   alarms) + screenshots `landmark_L*-*` and `rooms_L*-*` (camera peek via `LookSmokeChecks.Peek`).
10. **Atmosphere.** `FloorAtmosphereData` (`Data/Art/Atmosphere/Atmosphere_L{l}-{f}`, create-only via
   `FloorAtmosphereBuilder`): sprite particles (rain, embers, leaves, letters), ripples, neon flicker (the dressing's
   prop lights), glitch (dressing sprites), parallax backdrops + per-room backings. `Atmosphere` (Art,
   `[DefaultExecutionOrder(1000)]`) plays it; own System.Random; table in docs/art.md. Smoke:
   `LookSmokeChecks.Atmosphere` (inside `Dressing`, before the screenshots).
11. **Game feel.** `FeelData` (Combat; `Data/Art/Feel.asset`, create-only via `FeelBuilder`) + `FeelEffects` (Combat,
   in level scenes): death bursts, hit sparks, muzzle flash (`PlayerWeapon.Muzzle` added), dash afterimages, runtime
   hit flash fallback. `SceneFader` (Meta, created BeforeSceneLoad, DontDestroyOnLoad): fade in on every scene,
   `SceneFlow.Load` fades out first (`Pending` until the scene loads; smoke `WaitScene` waits for it).
   `CameraFollow` movement lead; `ScreenShake` Perlin + falloff (no global Random), tuned values from the builder.
   Smoke: `LookSmokeChecks.Feel` after the full run.
12. **Story scenes and UI.** `LevelLookBuilder` place looks (Opening, Workplace, Hub, Ending, Epilogue) applied by
   `MetaSceneBuilder.Look` with point lights (`PointLight`, `OfficeLights`); `Atmosphere` gains a `place` (story scenes,
   no generator) and `FloorAtmosphereBuilder` place motes. `SpeakerStyleData` (Story; `Data/UI/SpeakerStyles.asset`)
   + `DialogueRunner` box / stripe / name colours per speaker. `TitleSkyline` (UI) on the title. Smoke:
   `LookSmokeChecks.Place` in Workplace / Hub / Ending / Epilogue (+ `epilogue_morning` shot), `TitleSkyline`,
   `SpeakerColors` after the full run.

**S8 build 1 (done):** 4 failed checks, 0 errors, 63 screenshots. Findings (fixed on `s8-12-scenes-ui`):
- *The ending opens on the 6:00 AM card*: the game is fine. The smoke auto-advances dialogue every frame, so
  `ending-dawn` ended while `WaitScene` waited out the new 0.18 s + 0.35 s scene fade, before the loop looked.
  `EndingSequence.Visited` now records every phase; the test reads it. The smoke also holds `ending-dawn` and
  `epilogue-morning` open for their screenshots (`PlaytestSmokeTest.HoldDialogueId`) and never shoots mid fade-in.
- *Hub: the workstation closes (unpaused)* and *Hub menu opens for archive.index*: the game is fine. S8 item 3's
  `hub-assist-leetgrind` starts the frame after the workstation closes (a dialogue pauses), and `PauseMenu.CanOpen`
  is false for one frame after any pause (by design: the Esc that closes a dialogue doesn't open the menu). The
  checks now allow ASSIST's line and wait for `CanOpen`.
- *L1 the minimap fades while the player is behind it*: not explained by the log. The fade code, HUD, physics and
  camera are unchanged in S8; the camera lead can't matter (the test turns CameraFollow off) and no room snap fired.
  The test now also holds the room snap, watches every frame and logs positions, camera, colliders and pause state
  on failure. Read that line in the next smoke log.
- Look review: L1 puddle / marble-slab / polished-tile decals were opaque discs and squares (now faint); the L2
  golden tree was a flat yellow block (now smaller, far, faint); L3 bloomed the whole pale floor (bloom 0.35 at
  threshold 1.15, exposure -0.2, softer player light). The generated Look / Dressing / Atmosphere assets were
  deleted (untracked build output) so the next build regenerates them with the new values.

**S8 build 2 (done):** 2 failed checks, 0 errors, 66 screenshots. The build-generated assets (dialogue, floors,
upgrades, look, dressing, atmosphere, Feel, SpeakerStyles, scenes incl. Workplace/Epilogue, EditorBuildSettings) are
committed on `s8-12-scenes-ui`. Findings (fixed on `s8-12-scenes-ui`):
- *L1 the minimap fades while the player is behind it*: the test, not the game. The Pixel Perfect Camera's pixel
  snapping sets the camera's view matrix while it renders, and `ScreenToWorldPoint` keeps using it until the next
  render. The test ran in the frame `LookSmokeChecks.Peek` moved the camera back from the `rooms_L1-1` shot, so the
  panel's spot was worked out from the peeked room at (32, 0) and the player landed at (19.38, -6.53), off-screen
  (exactly the logged numbers at orthographic size 8.44). The test now lets the held camera render twice first. In play
  `MinimapView` does the same conversion every frame, at most one frame behind.
- *L2-3 note 6 lies in the antechamber, apart from the messages*: the note was there and readable (all 9 found, the
  empty chair showed), but 1.2 units from Godrick's "you can do this. we all did." by the boss door, whichever was
  placed first. On a floor with no combat rooms `NoteSpawner` now takes the usual spot only if no readable is within
  Spacing and the player can walk to it (`RoomReachability.Reaches`, new, additive), else the closest such spot on
  rings around it. The check names the closest readable, and a new check walks to every note.
- *The smoke run paused when minimized / unfocused*: `-smoketest` sets `Application.runInBackground` (smoke only;
  checked at start).
- *Title screen*: rain crossed the title and menu (drawn behind the letters, but through their column), the skyline
  ran up behind the buttons and its tile sprites' gaps showed the orange glow as a checkerboard behind the hint text.
  `TitleSkyline` rebuilt: rain first and kept out of the title / menu column (soft edge), a gradient horizon glow,
  near-black block silhouettes (stepped tops, antennas) under the lowest button, few small lit windows, a dark band
  under the hint. Smoke: skyline behind the whole menu and under the lowest button.
- Screenshot review: `level2_pickup` showed only the HUD (the camera was still over the pathing checks' last test
  room; now snapped home first); the work-day, `ending_walk` and `epilogue_morning` boxes were empty (shot the frame the
  line started; now `PlaytestSmokeTest.ScreenshotFullLine`); L3's player light still blew the pale floor out to white
  (0.5 -> 0.3, radius 5 -> 4); L2's golden tree read as a brown face (scale 9 -> 5.5, y 5 -> 5.5, alpha 0.22 -> 0.12).
  The last two are one-time migrations of the committed assets (`LevelLookBuilder.Migrate`,
  `FloorAtmosphereBuilder.MigrateGoldenTree`), only while they still hold the S8 values. Everything else looked right.
- Compile check without Unity: `node <scratchpad>/cc/cc.js <repo> <out>` (Unity's Roslyn, sources / references /
  defines from the generated csproj files).

**Look pass 2 (done, on `s8-12-scenes-ui`, one commit per item):** after the user's review of every S8 shot. Rule:
when something looks bad, replace or redesign it, never just make it smaller or fainter.
- *A floors*: `RoomDressing` redraws every floor tilemap with one plain tile in the floor's colour (about a third of the
  walls' brightness), ~10% sparse variants over a solid underlay, optional checker / stitched floor. Walls untouched.
- *B Elden Necklace*: Limpgrave grass, arches, ruins, campfire camps; Stormfail ramparts and a sealed gate you can't
  miss; Godrick's throne hall with glued statues along the walls. The golden tree is rebuilt as a silhouette (trunk,
  branches, crowns) with a stepped gold glow (`Backdrop.x` puts the pieces together). New: dressing groups, cover
  backing, landmark pieces kept off doorways.
- *C the Core*: no player light (the halo), bloom 0.1 at 1.5, dark blue-grey line art on off-white; Data Lake ripples
  and floating words; Training Set chunks with glitch seams and title screens spelled out; ASSIST's arena near-empty.
- *D Cyberjunk*: no hollow squares or "S" cables; puddles with neon reflections; neon signs, vending rows, food stalls,
  parked cars; Konbini desk, elevators, visible alarm lamps.
- *F one skyline* (`SkylineData` / `SkylineLayout` / `WorldSkyline`) for the title, opening, walk-out and apartment
  window; *E the apartment*: plank floor, rug, warm lamps, lit interactables.
- *G screenshots*: every shot finishes the dialogue line first; landmark shots include the player.
- The S8 Look / Dressing / Atmosphere assets are rebuilt once by the next build (`builderVersion` 2), so values tuned
  on them since S8 build 2 would be replaced (none were). New contracts: none (Scripts/Core untouched).

**S9 build (done):** 1 failed check, 0 errors, 66 screenshots; generated assets committed. *L3-2 0 groups placed*:
`RoomDressing.PlaceGroup` flipped along-wall offsets the wrong way (into the wall), so a group with a piece off its row
never fitted (the Training Set's Cyberjunk chunk, also Cyberjunk's neon signs and food stalls; others hid it). Fixed;
a picked group that doesn't fit falls back to the floor's other groups; the Training Set chunks are one row of 5 (the
6-wide, 2-row chunk had no room beside the Core's doors and spawns). `FloorDressingBuilder.Version` 3 rebuilds the
dressing assets once. New smoke check: every group fits in some room (dry run, `RoomDressing.GroupFits`).
`landmark_L3-2` and `rooms_L3-2` otherwise looked right.

**Look pass 3 (done, on `s8-12-scenes-ui`, one commit per item):** after the user's review of screens-S9. Same rules:
decoration only, no new collisions, Kenney 1-bit only, player / bullets / telegraphs brightest, redesign what looks bad.
1. *Golden tree*: far back and partly behind a line of hills, dark trunk and branches, crowns with a lit edge; the
   Limpgrave "brown patch" was the camp's firelight disc: camps are now tents, a pack, a fire with logs and a flame,
   stumps, against a wall.
2. *Data Lake*: no single letters; whole words drift (some near his path); dotted-circle ripples replaced by soft
   rings that spread and fade (`IdleMotion` Ripple).
3. *Solid props against walls*: cars, stalls, desks, statues... only along walls or in corners in every room set;
   only flat pieces in the open (`RoomDressing.SolidInOpen`, smoke wants 0).
4. *Godrick's hall*: faces the entrance; throne on a wide dais, four braziers with light pools, twenty big glued
   statues along both walls, carpet and floor rings (`landmarkFacesEntrance`, `landmarkFocus`, piece `lift`).
5. *Characters*: `CharacterLook` + `WalkFrames` (walk cycle, breath, facing, shadow, enemy spawn-in).
6. *Bosses*: `BossPresence` (Adam bigger with glow and phase-2 implant, Godrick's glued dragon head, ASSIST's pulse,
   aura and HP-driven glitches); `level{n}_boss_phase2` screenshots.
7. *Motion*: `IdleMotion` Flame / Neon / Pulse / Glow / Sway on fires, neon letters, the Site of Lace, messages,
   notes and the apartment's things.
8. *Rewards*: `PopIn` (fragments, the Noonveil pickup, upgrade cards), `RewardEffects` (coins and "+N" for credits,
   sparkles for upgrades and fragments), a credits chime (`SoundBank.creditsEarned`).
- The next build rebuilds the Dressing assets once (`FloorDressingBuilder.Version` 4) and the Atmosphere assets once
  (`FloorAtmosphereBuilder.Version` 3), re-applies the art library to the prefabs (characters, bosses, notes,
  messages, pickups, fragments) and adds the credits chime to the sound bank. Scripts/Core untouched.

**Next (S10):** the user builds `Builds/Unprompted-S10` and runs the smoke with screenshots to `Builds/screens-S10`
(`smoke-S10.log`): expect 0 failed checks; review the landmark shots (`landmark_L2-1`, `landmark_L2-3`,
`landmark_L3-1`), `level1_boss_phase2`, `level2_boss_phase2`, `level3_boss_phase2`, `level1_combat`,
`level1_credits` and the rest. Then commit the build-generated assets here and merge the S8 stack in order
(#154 -> #165).

**S12: balance pass after the S11 playthrough (done, on `s8-12-scenes-ui`, one commit per item).** The user's first
full run (new save, all 5 Heat) won with no deaths in ~22 min: 31 upgrades, bosses in 10-20 s, so no work-day scenes,
tier lines or Core-death line ever played. Details and numbers: `docs/difficulty.md` "S12 balance pass".

| # | Fix | Commit |
| --- | --- | --- |
| 1 | Bosses: Adam 2600 HP, Godrick 5400, ASSIST 5600 (scaled by the build), vitals 165 s; `PhaseGate` clamps damage at the phase-2 threshold and keeps the boss invulnerable while the phase-2 line plays plus a short transition | `c4cccde` |
| 2 | ASSIST copies the build: HP/damage scale with the player's upgrades and offense; copied upgrades change its attacks (dash, homing, side shots, slam); a fragment still fails for it | `b53cd87` |
| 3 | Curve: Elden Necklace and the Core have at most 2 waves a room, fewer but tougher enemies that hit harder (`EnemyMixData` wave cap, count and damage multipliers) | `a565f40` |
| 4 | Power creep: elite rooms pay 50 credits instead of a pick, shop upgrades cost 55, shorter stacks (crit at most 40%) | `e7c3e38` |
| 5 | Heat: every modifier stronger and pays more (all five: +130% credits) | `68e1670` |
| 6 | Smoke balance sim (`BalanceSim`): boss time-to-kill for low/mid/high builds, no Heat and all Heat; fails if a mid build kills a boss in under 30 s | `698bb2a`, `fd4b868` |
| 7 | Data Lake words float outside the rooms / along the walls (at most 3 near the player inside a room), lighter; Core enemy bullets get a solid dark 2 px ring (`LevelLook_L3`) | `d821dc9` |
| 8 | Credits: "Story, design, programming and art direction" above Harrison; no Claude Code line | `0feaac5` |

- Shared contracts (Scripts/Core): untouched. Other API changes, all additive except one: `IPhasedBoss` gains `Gate`
  and `PhaseTransitionSeconds` (implemented by `BossBase` and `AdamSmashedBoss`); `EnemyBase.FireProjectile`
  (protected) now returns the `Projectile`; `EnemyBase.SetDamageMultiplier`; `Projectile.Launched` (static event,
  visual listeners only); `SpriteOutline.SetStyle`.
- The next build migrates the shipped assets once (bosses' HP, enemy mixes, upgrade stacks, Heat; each field only
  while it still holds its shipped value), rebuilds the Atmosphere (v4), Dressing (v5) and Look (v3) assets, and
  rebuilds the scenes (new `FloorGenerator` / `ShopScreen` / `Atmosphere` defaults) and the credits.

**Next (S12 build):** the user builds `Builds/Unprompted-S12` and runs the smoke with screenshots to
`Builds/screens-S12` (`smoke-S12.log`): expect 0 failed checks; read the `BALANCE` / `DIFFICULTY` lines (mid builds
~49 / 64 / 109 s by the model) and look at `level3_*` shots for the words and outlined bullets. Then commit the
build-generated assets here and playtest a no-Heat first run.

**S12 smoke:** 2 failed checks, 0 errors (L3-1 no Data Lake ripples; ASSIST's phase gate). Generated assets committed
in `a6627a3` (Assets/Settings left out).

**S13: fixes after the S12 smoke (done, on `s8-12-scenes-ui`, one commit per fix).** No Heat is now tuned for an
average player; full Heat is the skilled player's challenge. Numbers: `docs/difficulty.md` "S13 balance pass".

| # | Fix | Commit |
| --- | --- | --- |
| 1 | Data Lake ripples: the first ripple spawns at once; the ripple room falls back from the camera's room to the player's, then the most visible one; a camera jump re-scatters the outside words (the L3-1 shot showed words mid-room). Check waits 6 s of game time and logs why when it sees none | `8a653a9` |
| 2 | Phase gate: it held (7422); phase 2's copied flask (+10% max HP a charge) and max-HP upgrade healed ASSIST to 8966. The check now subtracts heals during the burst (`Health.Healed`). `AssistBoss.CopiesFor` / `CopyHeal` shared with the sim; `healPerCharge` serialized | `9226f74`, `4e4df2a` |
| 3 | Sim plays low/mid/high players at 55/70/85% uptime and counts the copied heal; ASSIST HP 1500 x offense^1.4 (cap x10); Adam 2200, Godrick 4400; fails if a low build at no Heat can't beat ASSIST within the vitals | `bb8e7ed` |
| 4 | Elden Necklace spike: the Smudged Soldier's contact damage (8 -> 3; elite 10.8 -> 4.05); the Core hits x2.0; smoke measures a reference first wave per level and fails if standing still doesn't rise level by level | `29db3c7`, `a00a310` |

- Shared contracts (Scripts/Core): untouched (`Health.Healed` is only subscribed to). Other API changes, additive:
  `AssistBoss.CopiesFor`, `AssistBoss.CopyHeal`, `AssistBoss.hpPowerExponent`; `BalanceSim` inputs gain `PhaseHeal`
  and results `PhaseHeal` / `Uptime`; `EliteVariantBuilder.DamageMultiplier` is public. Changed (editor/smoke only):
  `PlaytestSmokeTest.MeasurePressure` takes a callback.
- `9226f74` doesn't compile on its own (fixed by `4e4df2a`).
- The next build migrates once: the three bosses' HP (from the S11 or S12 values), `Enemy_L2_SmudgedSoldier` and its
  elite's contact damage, the Core mix's damage x1.75 -> x2.0. ASSIST's new scaling is code defaults (no prefab
  override). Expect those assets and the scenes to change.

**Next (S13 build):** the user builds `Builds/Unprompted-S13` and runs the smoke with screenshots to
`Builds/screens-S13` (`smoke-S13.log`): expect 0 failed checks; read the `BALANCE` rows (ASSIST no Heat: low ~28 s and
mid ~45 s of vitals left by the model) and `DIFFICULTY standing still 8 s by level` (target x1 / x2 / x2.5, with the
suggested multipliers). Then commit the build-generated assets here.

**S13 smoke:** 1 failed check (the difficulty curve), 0 errors; ASSIST kept (no Heat: low 28 s, mid 41 s of vitals
left). Generated assets committed in `1b976de`.

**S14: fixes after the S13 smoke (done, on `s8-12-scenes-ui`, one commit per fix).** Numbers: `docs/difficulty.md`
"S14 balance pass".

| # | Fix | Commit |
| --- | --- | --- |
| 1 | Curve = time to die standing still vs each level's reference first wave, with a mid build's expected max HP (Cyberjunk 8+ s, Elden Necklace ~6, the Core ~5). The test counts only the tested enemy (S13's Cyberjunk numbers included the elite room's enemies), keeps the 0.8 s touch rhythm, and uses a fixed spot 6 units away. Enemies no longer deal contact damage while winding up or striking. First-wave enemies retuned one by one (damage, touch, cooldown) | `0bda958` |
| 2 | Smoke fails if an enemy deals over 1.5x its level's median in the one-at-a-time test | `aa33498` |
| 3 | Godrick 4400 -> 3800 HP | `fab52f5` |

- Shared contracts (Scripts/Core): untouched. Other API changes, additive: `EnemyBase.ContactHitDamage`,
  `ContactInterval`, `IsContactHit`; `BalanceSim.ExpectedMaxHealth`. Behaviour change: `EnemyBase` deals no contact
  damage in Telegraph or Attack (bosses too; their attacks deal their own damage).
- The next build migrates once (`EnemyVariantBuilder.S14Retune`): the ten first-wave enemies' data and their elites
  (damage x1.35), and Godrick's HP. Expect those assets to change.

**Next (S14 build):** expect 0 failed checks; read `DIFFICULTY time to die standing still by level` (model: ~10 /
~5.9 / ~4.9 s) and each level's one-at-a-time line (hits and touches per enemy). Then commit the build-generated assets.

**S22: first-run help and the rubric docs (branch `s22-first-run-help`, after v1.0).** An audit of where the game
teaches its controls found that a new player could walk out of Level 1's start room after the first tutorial prompt
(start rooms never lock, and leaving ends the tutorial for good), so they could reach a fight having seen only "move".

| # | Change |
| --- | --- |
| 1 | `ControlsCard` (UI, Level 1): once per save, on the tutorial run, after the opening beat; paused; `controls-card` / `controls-card-gamepad` in docs/story.md; closes with Space / Enter / click / Esc or A / B / Start; `SaveData.controlsCardSeen` |
| 2 | `DeskHint` (Hub): "// the archive is on your desk. [E] desk.open();" under the credits until the desk menu is opened once (`hub-desk-hint` / `-gamepad`; `SaveData.deskOpened`; `DeskMenu.Opened`, new event) |
| 3 | Smoke: the card (opens after `floor-1-1-intro`, keyboard and gamepad text, B closes it, flag saved, not on the next run); the desk line (first evening, [Y] / [E], gone after desk.open()) |
| 4 | docs/playtest-response.md (linked from the README and the feedback log); docs/ui.md |

- Shared contracts (Scripts/Core): untouched. Additive elsewhere: two `SaveData` flags, `DeskMenu.Opened`,
  `MetaSmokeFlow.DeathRun`'s optional gamepad argument. No game values changed.
- The S22 build regenerates the four new dialogue assets, `Level1_Cyberjunk.unity` and `Hub.unity`, and the `.meta`
  files of `ControlsCard.cs` and `DeskHint.cs`: commit those on the branch (not `Assets/Settings`).

---

# Stretch goals: progress (merged)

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

## S3 build and smoke run (Builds/Unprompted-S3)

Landing fix and the 180-layout shop sweep pass. Smoke `16 failed checks, 0 errors`, all from one cause after
`L1 game resumed`: the game stayed paused for the rest of Level 1.

Cause: the retry put the shop off combat room 1, and the smoke test's `MovePlayerInto` (which only avoided fragment
doors) parked the player on the shop's doorway. When the room cleared, the player stepped into the shop
(`RoomEntered S0 Room_L1_Fragment`); the shop waited for the upgrade pick, then opened (paused) and the test never
left it. Not a stale pause: the shop was open and showing, and a real player can leave it (button, B, Esc).

Fixed on 9: `MovePlayerInto` treats shops as side rooms; `ShopScreen` only opens after a pause if the player is still
in that shop, one wait per shop; `GamePause.Holders` and `GamePause.Released` (additive); the smoke test's pause watch
fails any pause holder that keeps the game paused with nothing on screen, every frame of the run, and sums up every
screen and dialogue close at the end.

The three `Floor_L*_2_*` assets (start room -> landing, written by the S3 build) are committed on 5; the three level
scenes (the floor generator's new `layoutAttempts` field) on 11.

## S4 and the review edits

S4: build 694 MB, `git status` clean, smoke `0 failed checks`, pause watch PASS (106 closes, 0 left paused).

Review edits before playtesting:

| Edit | Change | On |
| --- | --- | --- |
| 1 | `ending-4472`: the two reviewed lines | 3 |
| 2 | Fragment rooms counted per level again (about 1.35 a level, as before the floors; it was about 2.7): `Fragment Rooms` (1) on the level's first room floor, `Extra Fragment Room Chance` (35%) on its last room floor, none on boss floors. Same fields and defaults. The layout retry also covers a fragment room that didn't fit. Smoke: 40-seed sweep per level (average within 0.25 of 1.35, each level 1 or 2). Suspicion tiers stay at 1 / 3 / 5. | 1, 9 |
| 3 | "Pop-up Ad": every name the game shows already says it; ids and file names keep `popup` (no renames; saved bestiary keys) | none |
| 4 | Controls lists (keyboard and gamepad): "code editor" | 10 |
| 5 | The "inspired by" lines keep the real games' names | none |
| 6 | Draft markers removed from every line: the 202 this stack added and the 18 drafted before it (reviewed before the Dec 1 playtest). The convention note at the top of `docs/story.md` stays for future drafts. | 3, 11 |

Expected after the S5 build: `ending-4472.asset` (commit on 3), `controls.asset` and `controls-gamepad.asset` (commit on
10) change.
No scene changes (no new fields).

## S5 build, smoke and playtest

S5: build 694 MB, `git status` showed exactly the three regenerated story assets (committed on 3 and 10), smoke
`0 failed checks`, fragment rooms per level 1.35 / 1.33 / 1.35, pause watch 106 closes, 0 left paused.

Playtest fixes:

| # | Fix | On |
| --- | --- | --- |
| 1 | Shop kiosk: E (gamepad Y) within 2.5 of the kiosk opens the shop again while you're in the room (`ShopKiosk`, the ShopScreen's kiosk prompt; the flask doesn't drink there). Smoke: prompt + key claim, reopen with the same stock, no prompt away from it; Y on the virtual gamepad (10). | 9, 10 |
| 2 | Fragment rooms keep their offer until one is taken: leaving takes nothing and the room opens again on the next visit with the same offer; the fragment floats until taken; suspicion only rises on a pick. Smoke: back in after leave() and after a pick. | 1 |
| 3 | Elden Necklace ground messages never repeat within a run (remembered per `RunStats.Current`). Smoke: floors 2 and 3 show none from earlier floors. | 2 |
| 4 | Employee 4472's notes: vivid cyan, 1.35x, a soft breathing glow (`NoteBeacon`, set by the NoteSpawner's Look fields). Smoke: tint and glow on every note; in Elden Necklace a different sprite and a hue 0.2+ from the messages'. | 3 |
| 5 | Code editor tab: the close mark was a mis-encoded multiplication sign in `JavaEditorScreen.tabFormat`; now built from its code. No other mis-encoded text in scripts, docs, data, scenes or prefabs. | 8 |
| 6 | Bestiary: CAPTCHA Turret's inspired_by uses single quotes inside. Smoke: no double quotes in any quoted archived_from / inspired_by. | 6 |

Expected after the S6 build: `Data/Dialogue/Story/bestiary-captcha-turret.asset` (commit on 6) and the five scenes
(`tabFormat` in all; the shop's kiosk prompt and the NoteSpawner's Look fields in the three levels; commit on 11).

## S6 build and smoke run (Builds/Unprompted-S6)

Build 694 MB, 0 errors; `git status` showed exactly `bestiary-captcha-turret.asset` (committed on 6) and the five
scenes (committed on 11). Smoke `1 failed check`, pause watch 108 closes, 0 left paused.

`L2 left without picking: walking back in offers the same 0 again`: by Level 2 the run had taken every imagination
upgrade, so the fragment room offered nothing under a glowing fragment. Fixed on 1: the room offers fallback cards
instead (rest: heals 100%; payday: +40 credits; FragmentScreen's Fallback fields). Taking one spends the room like a
fragment, with no suspicion. The smoke test now empties Level 2's imagination pool on purpose and checks the fallback;
Level 1 checks leave + back in before picking.

Expected after the S7 build: the three level scenes (the FragmentScreen's new Fallback fields; commit on 11).
