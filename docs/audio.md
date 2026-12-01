# Audio

**Placeholder only.** Real SFX and music are Santiago's (#24 / #53). Everything here is built so they can be
swapped in without code changes.

## How it works

One `AudioManager` per scene (`Scripts/Audio`, namespace `Game.Audio`). It listens to **GameEvents only**:

| Event | Slot |
| --- | --- |
| `PlayerAttacked` (ranged weapon) | Shoot |
| `PlayerAttacked` (melee weapon) | Swing |
| `PlayerDashed` | Dash |
| `PlayerDamaged` | Player Hurt |
| `PlayerDied` | Player Death (and the music drops to 35%) |
| `EnemyDamaged` | Enemy Hit |
| `EnemyKilled` | Enemy Death |
| `UpgradePicked` | Upgrade Picked |
| `BossDefeated` | Boss Defeated |
| `FloorStarted` | switches to `FloorData.Music` if the floor has one |

Each slot is a serialized `AudioClip`. **Empty slots get a generated placeholder** from `SynthClips` (square and
noise blips, and an 8-second chiptune loop in A minor). Nothing is stored as an audio file.

## Swapping in real sounds

1. Import the files into `Assets/_Project/Audio/` (`.wav`/`.ogg` go through Git LFS, see the README).
2. Either drag them onto the `AudioManager` slots in the scene, or (better, since Build Playable Scenes rebuilds
   the scenes) set **Music** and **Boss Music** on `Data/Floors/Floor_L1_Cyberjunk`, and change the builder
   (`PlaytestSceneBuilder`) to assign the SFX clips.
3. Untick **Generate Placeholders** to make missing slots silent instead.

Mix settings on the component: SFX volume, music volume, pitch variation (±8% so repeats don't sound robotic),
same-clip cooldown (so 5 enemies hit at once don't play 5 hits), number of voices.
