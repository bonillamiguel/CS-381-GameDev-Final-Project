# Audio

Sound effects come from three Kenney CC0 packs, and Levels 1 and 2 have their own CC0 music tracks (#24). The
remaining sounds are generated placeholders. Credits: [CREDITS.md](CREDITS.md) and the README.

## How it works

One `AudioManager` per scene (`Scripts/Audio`, namespace `Game.Audio`). It listens to **GameEvents only** and plays
what the **SoundBank** asset (`Data/Audio/SoundBank.asset`) says:

| Event | Sound | Clip (Kenney pack) | Volume |
| --- | --- | --- | --- |
| `PlayerAttacked` (ranged weapon) | Shoot | `laserSmall_000`–`003` (Sci-Fi) | 1.0 |
| `PlayerAttacked` (melee weapon) | Swing | generated placeholder (no whoosh in the packs) | 0.7 |
| `PlayerDashed` | Dash | generated placeholder (same) | 0.7 |
| `PlayerDamaged` | Player Hurt | `impactPunch_heavy_000`–`004` (Impact) | 0.8 |
| `PlayerDied` | Player Death (the music drops to 35%) | `lowFrequency_explosion_000` (Sci-Fi) | 0.8 |
| `EnemyDamaged` | Enemy Hit | `impactGeneric_light_000`–`004` (Impact) | 0.6 |
| `EnemyKilled` | Enemy Death | `explosionCrunch_000` (Sci-Fi) | 0.35 |
| `BossDefeated` | Boss Defeated | `lowFrequency_explosion_001` (Sci-Fi) | 0.7 |
| `UpgradePicked` | Upgrade Picked | `confirmation_001` (Interface) | 0.5 |
| `FragmentCollected` | Fragment Collected | `maximize_006` (Interface) | 0.55 |
| `RoomCleared` | Room Cleared (doors open) | `doorOpen_001`, `002` (Sci-Fi) | 0.5 |
| `DialogueStarted` | Dialogue Opened | `open_001` (Interface) | 0.4 |
| any UI button pressed | UI Click (`UiClickSounds`) | `select_001`, `002` (Interface) | 0.6 |
| `FloorStarted` | the floor's `FloorData.Music` | see below | |

A sound with several clips picks one at random (never the same twice in a row), with ±8% pitch, so repeats don't
sound robotic. A sound with **no clips** gets a generated placeholder from `SynthClips`.

Every scene has an AudioManager: Title and the three levels play music; Opening, Hub and Ending are quiet (no music),
but their buttons click and their dialogue blips.

### Music

| Level | Track | Volume |
| --- | --- | --- |
| Title, Level 3 | generated 8-second chiptune loop (`SynthClips.MusicLoop`) | 1.0 |
| Level 1 Cyberjunk 2177 | *Cybershaman* by Ruskerdax (CC0), `Assets/ThirdParty/Cyberjunk/Music` | 0.4 |
| Level 2 Elden Necklace | *Whispers in the Fog* by Ruhinre (CC0), `Assets/ThirdParty/EldenNecklace/Music` | 1.6 |

The track is set on each `FloorData` (**Music**); its volume is in the SoundBank's **Music Volumes** list, since one
track is mastered loud and the other quiet.

## How the volumes were chosen

Each clip's loudness was measured (RMS over its loudest 100 ms, after Unity's import normalisation) and compared with
the placeholder it replaces, so the mix keeps the balance of the placeholder pass (#92): frequent sounds (shots, hits)
quiet, rare ones (death, boss, upgrade) louder. The AudioManager's SFX volume went from 0.55 to 0.8 so the shot could
stay at the placeholder's level without going over 1.

| Sound | Placeholder loudness × 0.55 | Kenney clip loudness | Volume |
| --- | --- | --- | --- |
| Shoot | 0.169 × 0.55 = 0.093 | 0.115 | 1.0 |
| Enemy Hit | 0.083 × 0.55 = 0.046 | 0.110 | 0.6 (a little above: it's the main hit feedback) |
| Enemy Death | 0.131 × 0.55 = 0.072 | 0.314 | 0.35 |
| Player Hurt | 0.354 × 0.55 = 0.195 | 0.306 | 0.8 |
| Player Death | 0.459 × 0.55 = 0.25 | 0.388 | 0.8 |
| Upgrade | 0.296 × 0.55 = 0.163 | 0.407 | 0.5 |
| Boss Defeated | 0.251 × 0.55 = 0.138 | 0.414 | 0.7 (a bit louder on purpose) |

Volume = target ÷ (clip loudness × 0.8). Music: the generated loop has RMS 0.136; Cybershaman 0.381, Whispers in
the Fog 0.093, so the multipliers 0.4 and 1.6 bring both close to the loop. **This was balanced by measurement, not by
ear: listen through once and adjust the SoundBank volumes if anything stands out.**

## Changing a sound

1. Import the file (`.wav`/`.ogg` go through Git LFS, see the README). Third-party packs go in `Assets/ThirdParty/`.
2. Select `Data/Audio/SoundBank` and drag the clip(s) onto the sound; set its volume. No code changes, no scene
   rebuild: every AudioManager points at the same bank.
3. For music, set **Music** on the level's `Data/Floors/Floor_*` asset and add the clip to the bank's
   **Music Volumes** if it needs its own level.

`Tools > Audio > Create Sound Bank` (also run by Build Playable Scenes) only creates the bank when it's missing, and
only sets a floor's music when it's empty: tuned values are never overwritten. `Tools > Playtest > Reset Assets to
Defaults` rewrites the bank from the builder.

Mix settings on the AudioManager component: SFX volume, music volume, music on the death screen, pitch variation,
same-clip cooldown (so 5 enemies hit at once don't play 5 hits), number of voices. Untick **Generate Placeholders** to
make sounds with no clips silent instead. The master volume slider in Settings scales everything (`AudioListener`).

## Smoke test

Each level checks that the AudioManager plays from the bank, that the right music is playing (the floor's track in
Levels 1–2, the loop in Level 3), that UI buttons have the click, and that the shoot, enemy hit, enemy death, room
cleared, upgrade, boss defeated and dialogue sounds actually played a Kenney clip (plus fragment collected in
Level 1).
