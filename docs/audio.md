# Audio

Sound effects come from four Kenney CC0 packs, and Levels 1 and 2 have their own CC0 music tracks (#24, #53). Level 3
has a server hum and a heartbeat during ASSIST's vitals timer (see `docs/story.md`, "Sound in the Core").
Empty cue slots fall back to generated sounds. See [asset credits](CREDITS.md) and the README.

## How it works

One `AudioManager` per scene (`Scripts/Audio`, namespace `Game.Audio`). It listens to **GameEvents only** and plays
what the **SoundBank** asset (`Data/Audio/SoundBank.asset`) says:

| Event | Sound | Clip (Kenney pack) | Volume |
| --- | --- | --- | --- |
| `PlayerAttacked` (ranged weapon) | Shoot | `laserSmall_000`–`003` (Sci-Fi) | 1.0 |
| `PlayerAttacked` (melee weapon) | Swing | `knifeSlice`, `knifeSlice2` (RPG Audio) | 0.7 |
| `PlayerDashed` | Dash | `doorOpen_000` (Sci-Fi) | 0.7 |
| `PlayerDamaged` | Player Hurt | `impactPunch_heavy_000`–`004` (Impact) | 0.8 |
| `PlayerDied` | Player Death (the music drops to 35%) | `lowFrequency_explosion_000` (Sci-Fi) | 0.8 |
| `EnemyDamaged` | Enemy Hit | `impactMetal_004` (Sci-Fi) | 0.945 |
| `EnemyKilled` | Enemy Death | `explosionCrunch_000` (Sci-Fi) | 0.8925 |
| `BossDefeated` | Boss Defeated | `lowFrequency_explosion_001` (Sci-Fi) | 0.7 |
| `UpgradePicked` | Upgrade Picked | `confirmation_001` (Interface) | 0.5 |
| `FragmentCollected` | Fragment Collected | `maximize_006` (Interface) | 0.55 |
| `RoomCleared` | Room Cleared (doors open) | `doorOpen_001`, `002` (Sci-Fi) | 0.5 |
| `DialogueStarted` | Dialogue Opened | `open_001` (Interface) | 0.4 |
| any UI button pressed | UI Click (`UiClickSounds`) | `select_001`, `002` (Interface) | 0.6 |
| `VitalsTimerChanged` (running) | Heartbeat: a lub and a quieter dub, faster as the timer runs down | `impactSoft_heavy_000`–`004` (Impact), pitched 0.7 / 0.8 | 0.7 |
| `FloorStarted` | the floor's `FloorData.Music` | see below | |

A sound with several clips picks one at random (never the same twice in a row), with ±8% pitch, so repeats don't
sound robotic. A sound with **no clips** gets a generated placeholder from `SynthClips`.

Every scene has an AudioManager: Title and Levels 1–2 play music, Level 3 plays its hum; Opening, Hub and Ending are
quiet (no music), but their buttons click and their dialogue blips.

### Music

| Level | Track | Volume |
| --- | --- | --- |
| Title | *Cybershaman* by Ruskerdax (CC0) | 0.4, with a Title-only base volume of 0.25 |
| Level 1 Cyberjunk 2177 | *Cybershaman* by Ruskerdax (CC0), `Assets/ThirdParty/Cyberjunk/Music` | 0.4 |
| Level 2 Elden Necklace | *Whispers in the Fog* by Ruhinre (CC0), `Assets/ThirdParty/EldenNecklace/Music` | 1.6 |
| Level 3 the Core | **no music**: a low server hum, `spaceEngineLow_002` (Kenney Sci-Fi, a 5-second loop) | 0.45 |

### The heartbeat (final fight)

While ASSIST's vitals timer runs (`GameEvents.VitalsTimerChanged`), the AudioManager plays a heartbeat on two voices
of its own, so shots never cut it off. It counts game time, so it stops while the game is paused, and it stops when
the timer stops (ASSIST or the player dies). The SoundBank's **Heartbeat Timing** holds every number:

| Setting | Default | Meaning |
| --- | --- | --- |
| Slowest / Fastest Interval | 1.0 s / 0.42 s | seconds between beats with the timer full / at zero (60 → about 140 bpm) |
| Curve | 1.6 | urgency = (fraction of the timer used)^curve: gentle at first, steep near the end |
| Dub Delay / Dub Volume | 0.3 / 0.6 | the dub comes 0.3 of a beat after the lub, at 60% of its volume |
| Lub / Dub Pitch | 0.7 / 0.8 | below 1 makes the thud deeper |
| Volume At Start / End | 0.55 / 1.0 | gets louder as the timer runs down |

With no clips in the Heartbeat sound, a generated thud plays (`SynthClips.Heartbeat`).

The track is set on each `FloorData` (**Music**); its volume is in the SoundBank's **Music Volumes** list, since one
track is mastered loud and the other quiet.

## How the volumes were chosen

For the initial SoundBank pass, clip loudness (RMS over the loudest 100 ms after Unity import normalisation) was
compared with the generated placeholder. The AudioManager's SFX base is 0.8. The final enemy hit and death cues use
the previously approved one-shot volumes of 0.756 and 0.714 at full SFX volume. Dividing those by 0.8 gives the
bank gains of 0.945 and 0.8925. Swing and dash start at 0.7 and should be auditioned against combat and music.

| Sound | Placeholder loudness × 0.55 | Kenney clip loudness | Volume |
| --- | --- | --- | --- |
| Shoot | 0.169 × 0.55 = 0.093 | 0.115 | 1.0 |
| Player Hurt | 0.354 × 0.55 = 0.195 | 0.306 | 0.8 |
| Player Death | 0.459 × 0.55 = 0.25 | 0.388 | 0.8 |
| Upgrade | 0.296 × 0.55 = 0.163 | 0.407 | 0.5 |
| Boss Defeated | 0.251 × 0.55 = 0.138 | 0.414 | 0.7 (a bit louder on purpose) |

Volume = target ÷ (clip loudness × 0.8). Music: the generated loop has RMS 0.136; Cybershaman 0.381, Whispers in
the Fog 0.093, so the multipliers 0.4 and 1.6 bring both close to the loop. **This was balanced by measurement, not by
ear: listen through once and adjust the SoundBank volumes if anything stands out.**

The Level 3 hum (0.45) and the heartbeat (0.7) were **not** measured: they were set to sit low, under the combat
sounds. Check them by ear first.

## Changing a sound

1. Import the file (`.wav`/`.ogg` go through Git LFS, see the README). Third-party packs go in `Assets/ThirdParty/`.
2. Select `Data/Audio/SoundBank` and drag the clip(s) onto the sound; set its volume. No code changes, no scene
   rebuild: every AudioManager points at the same bank.
3. For music, set **Music** on the level's `Data/Floors/Floor_*` asset and add the clip to the bank's
   **Music Volumes** if it needs its own level.

`Tools > Audio > Create Sound Bank` (also run by Build Playable Scenes) only creates the bank when it's missing, and
only sets a floor's music when it's empty: tuned values are never overwritten. Sounds added after the bank was made
(the heartbeat, the Level 3 hum's volume) are filled in while they're still empty. `Tools > Playtest > Reset Assets to
Defaults` rewrites the bank from the builder.

For #53, run **Tools > Audio > Apply Final Combat Mix** once to update the four cues in the existing bank. It changes
swing, dash, enemy hit and enemy death only. Then run **Tools > Playtest > Build Playable Scenes** to regenerate
Title with Cybershaman and import the revised credits. Audition the music, both melee variants, dash, hit and kill
in Play mode, followed by the Core hum, final-fight heartbeat and UI clicks.

Mix settings on the AudioManager component: SFX volume, music volume, music on the death screen, pitch variation,
same-clip cooldown (so 5 enemies hit at once don't play 5 hits), number of voices. Untick **Generate Placeholders** to
make sounds with no clips silent instead. The player's `settings()` (Title and pause menu) scale this mix: master volume scales everything (`AudioListener`),
music volume scales the music source (tracks, the title loop, Level 3's hum) and sound-effects volume scales every
one-shot (including UI clicks and the heartbeat). They're `GameSettings`, saved in PlayerPrefs.

## Smoke test

Each level checks that the AudioManager plays from the bank, that the right music is playing (the floor's track in
Levels 1–2, the hum in Level 3, never the generated loop), that UI buttons have the click, and that the shoot, enemy
hit, enemy death, room cleared, upgrade, boss defeated and dialogue sounds actually played a Kenney clip (plus
fragment collected, melee swing and dash in Level 1). In the ASSIST fight it checks that the heartbeat beats with a Kenney clip, follows the
timer and speeds up as it runs down, and stops when ASSIST dies; Levels 1–2 must play no heartbeat.
