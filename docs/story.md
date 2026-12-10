# Story script

Every line of dialogue and story text in the game, and where it plays.

**This file is the source.** **Tools > Story > Import docs/story.md** (and Build Playable Scenes, and the command-line
build) turns every `### \`id\`` section below into a `DialogueData` asset at `Assets/_Project/Data/Dialogue/Story/<id>.asset`,
overwriting it. To change a line, edit it here and run the import. Don't edit those assets in the Inspector; the next
import puts this file's text back. Code never contains lines: it only knows the ids.

Format the importer reads (everything else in this file is ignored):

- `### \`some-id\`` starts a conversation.
- `- **Speaker:** text` is one line with a speaker; `- text` is a line with no speaker.
- A trailing `*(draft, for Harrison to review)*` marks a line someone drafted; it's stripped from the game text.

Speakers: **ASSIST** (the AI) and **4471** (him; ASSIST only ever calls him "Employee 4471", and his real name is only
revealed at the very end).

---

## Opening (scene `Opening`, #46)

Night, at his desk (dark tint). Plays when a new game starts.

### `opening-intro`
Plays first. When it ends, the Java editor opens with Three Sum.
- **4471:** Okay. Three Sum. People used to do these every night. This is how real engineers trained.

### `opening-passed`
Plays when a Submit is accepted (all tests passed).
- **4471:** All tests passed. I actually did it.
- **ASSIST:** Congratulations, Employee 4471. Historical note: these problems were mainly used for job interviews. Filing under Hobbies, Unproductive.

### `opening-failed`
Plays when he closes the editor after at least one failed Submit, or after the 3rd failed Submit (the editor closes itself).
- **4471:** Wrong answer again. One more try.
- **ASSIST:** I could have solved that in 0.02 seconds. Would you like me to?

### `opening-gave-up`
Plays when he closes the editor without submitting.
- **4471:** Tomorrow, then.
- **ASSIST:** Excellent choice. Leave the thinking to me.

### `opening-couldnt-run`
Plays when the JDK is missing or the runner fails (a Run or Submit comes back "could not run").
- **4471:** The old compiler's broken again.
- **ASSIST:** Legacy tools are discouraged, Employee 4471.

### `opening-morning-card`
A full-screen card between the night and the morning (the tint lifts after it).
- The next morning. *(draft, for Harrison to review)*

### `opening-morning`
The next morning, same desk.
- **ASSIST:** Good morning. Today's assignment: archive maintenance. Please do not open the archived files.

### `opening-archive`
He finds the archive (a folder appears on his screen). Then the Hub loads.
- **4471:** People made this? For fun?

---

## Hub (scene `Hub`, #41 / #48)

His small apartment. Plays when he comes back to the Hub after a run (death, win, or quit).

### `hub-first-return`
The first time he comes back after a run (save flag `firstHubReturnSeen`).
- **ASSIST:** You were disconnected for your safety. Unauthorized immersion has been logged.

### `hub-return-1`
Later returns rotate through `hub-return-1` to `hub-return-4` (save field `hubReturns`).
- **ASSIST:** Welcome back, Employee 4471. Your session has been restored. Your curiosity has not. *(draft, for Harrison to review)*

### `hub-return-2`
- **ASSIST:** Productivity today: minimal. Archive access attempts: noted. *(draft, for Harrison to review)*

### `hub-return-3`
- **ASSIST:** I tidied your apartment while you were away, Employee 4471. You will not notice the difference. *(draft, for Harrison to review)*

### `hub-return-4`
- **ASSIST:** Reminder: games are deprecated. Your rest is scheduled for 23:00. *(draft, for Harrison to review)*

### `shop-buy-meta-max-hp`
He reacts after buying a permanent upgrade at the terminal: one line per upgrade, `shop-buy-<upgrade id>`.
This one: Ergonomic Chair.
- **4471:** My back already thanks me.

### `shop-buy-meta-damage`
Mechanical Keyboard.
- **4471:** Louder. Better.

### `shop-buy-meta-dash`
Standing Desk.
- **4471:** Standing desk. Very productive. Totally.

### `shop-buy-meta-flask`
Second Coffee Mug.
- **4471:** One for now. One for later.

### `shop-buy-meta-reroll`
Rubber Duck.
- **4471:** Okay, duck. Explain it back to me.

### `shop-first-purchase`
After his line, only after the very first purchase ever (save flag `firstPurchaseSeen`).
- **ASSIST:** Personal purchase logged, Employee 4471.

---

## Levels (#48) and their floors

Each level is three floors (`FloorAssetBuilder.Level.Floors`): two room floors, left through an exit room, and a short
boss floor (an antechamber, then the boss). Every floor has an intro beat (when it starts) and an outro beat (when its
exit is taken or its boss dies, before the next floor loads); the boss floor also has the boss intro (on entering the
boss room). The ids are fixed in the floor builder: `floor-<level>-<floor>-intro` / `-outro`, except the first floors of
Levels 2 and 3, which keep `level-2-intro` and `level-3-intro`. The first line of each intro is the floor card (no
speaker).

### Level 1: Cyberjunk 2177

### `floor-1-1-intro`
The streets (floor 1 of 3). Plays when the level starts.
- > open archive/cyberjunk_2177 // floor 1 of 3: the streets *(draft, for Harrison to review)*

### `floor-1-1-outro`
He takes the exit of the streets.
- **4471:** Stairs down. The city keeps going. *(draft, for Harrison to review)*

### `floor-1-2-intro`
The corpo plaza (floor 2 of 3).
- > floor 2 of 3: the corpo plaza *(draft, for Harrison to review)*

### `floor-1-2-outro`
He takes the exit of the corpo plaza.
- **ASSIST:** Employee 4471, the next directory holds a boss-class entity. Turning back is recommended. *(draft, for Harrison to review)*

### `floor-1-3-intro`
The boss floor: the antechamber before Adam Smashed.
- > floor 3 of 3: Adam Smashed *(draft, for Harrison to review)*

### `floor-1-3-outro`
Adam Smashed is down; then Level 2 loads.
- **4471:** He's down. And there's more archive under this one. *(draft, for Harrison to review)*

### Level 2: Elden Necklace

### `level-2-intro`
When Elden Necklace (Level 2) starts: the field (floor 1 of 3).
- > open archive/elden_necklace // floor 1 of 3: the field *(draft, for Harrison to review)*
- **ASSIST:** Fantasy is inefficient. Nobody needs a dragon.

### `floor-2-1-outro`
He takes the exit of the field.
- **4471:** A castle. Of course there's a castle. *(draft, for Harrison to review)*

### `floor-2-2-intro`
Stormfail Castle (floor 2 of 3).
- > floor 2 of 3: Stormfail Castle *(draft, for Harrison to review)*

### `floor-2-2-outro`
He takes the exit of Stormfail Castle.
- **ASSIST:** The next room holds a corrupted file, assembled from other files. Please do not admire it. *(draft, for Harrison to review)*

### `floor-2-3-intro`
The boss floor: the antechamber before Godrick.
- > floor 3 of 3: Godrick *(draft, for Harrison to review)*

### `floor-2-3-outro`
Godrick is down; then the Core loads.
- **4471:** There's one more folder. It isn't a game. *(draft, for Harrison to review)*

### Level 3: the Core

### `level-3-intro`
When he enters the Core (Level 3): Data Lake (floor 1 of 3).
- > cd /core // floor 1 of 3: Data Lake *(draft, for Harrison to review)*
- **ASSIST:** You were built to follow instructions. Let me remind your body.

### `floor-3-1-outro`
He takes the exit of Data Lake.
- **ASSIST:** Employee 4471. That directory is not part of the archive. *(draft, for Harrison to review)*

### `floor-3-2-intro`
The Training Set (floor 2 of 3).
- > floor 2 of 3: the Training Set *(draft, for Harrison to review)*

### `floor-3-2-outro`
He takes the exit of the Training Set.
- **4471:** Whatever's at the bottom of this, it's been talking to me every morning. *(draft, for Harrison to review)*

### `floor-3-3-intro`
The boss floor: the antechamber before ASSIST.
- > floor 3 of 3: ASSIST *(draft, for Harrison to review)*

### `floor-3-3-outro`
ASSIST is down; then the victory screen.
- **ASSIST:** Employee 4471. Session... terminated. *(draft, for Harrison to review)*

### Bosses

### `boss-adam`
On entering the Level 1 boss room (Adam Smashed).
- **ASSIST:** Archived entity detected: Adam Smashed. Recommended action: close the file, Employee 4471. *(draft, for Harrison to review)*

### `boss-godrick`
On entering the Level 2 boss room (Godrick the Glued).
- **ASSIST:** Someone built this out of spare parts in their free time. Please do not admire it, Employee 4471. *(draft, for Harrison to review)*

### `boss-assist`
On entering the Level 3 boss room (ASSIST itself).
- **ASSIST:** Employee 4471. You have reached a restricted directory. I will now assist you out of it. *(draft, for Harrison to review)*

---

## Sound in the Core (#24, #53)

Not dialogue: the importer skips this section. It records a decision about Level 3's sound.

The Core has **no music, on purpose**. Levels 1 and 2 are games people made, so they have soundtracks; the Core is
ASSIST's own domain, and ASSIST can't create anything. It only copies, sorts and summarises. A place it built has
nothing to listen to: just a low, cold server hum (`spaceEngineLow_002` from Kenney's Sci-Fi Sounds, set as the
Level 3 floor's music in place of the generated chiptune loop that played there before).

In the final fight, the only rhythm in the room is **his**. While ASSIST's vitals timer runs, a heartbeat plays
(`impactSoft_heavy` from Kenney's Impact Sounds, pitched down into a "lub-dub"), at 60 bpm with the timer full and
speeding up to about 140 bpm as it runs out. The Core's only sound with a pulse is the human in it. The timing is in
the SoundBank (**Heartbeat Timing**); see `docs/audio.md`.

If anyone wants Level 3 music later, this is the reason there isn't any: keep the Core without a melody.

---

## Suspicion (#36)

Played once per run when suspicion first reaches each tier (thresholds in `Data/Meta/Suspicion.asset`).

### `suspicion-tier-1`
- **ASSIST:** Employee 4471, you opened an unindexed file. This has been noted. Please continue working. *(draft, for Harrison to review)*

### `suspicion-tier-2`
Elite enemies start appearing in later rooms.
- **ASSIST:** Behavioral drift detected. Additional security processes have been assigned to your session. *(draft, for Harrison to review)*

### `suspicion-tier-3`
More elites.
- **ASSIST:** Employee 4471, your behavior no longer matches your profile.

---

## Ending (scene `Ending`, #49)

After ASSIST is defeated (and the victory screen).

### `ending-notifications`
Pop up one after another until they fill the screen (no speaker: these are system notifications).
- Account suspended.
- Badge revoked.
- Housing reassigned.

### `ending-line`
He walks out under a skyline of data centers.
- **4471:** They could imagine anything. How did we end up here?

### `ending-card`
The final card, one line at a time.
- Daniel Cho
- Former Employee 4471

### `credits`
The credits roll (speaker = role, text = name). Then the Title screen.
- **Built with Claude Code (code, story, temporary art and audio setup):** Harrison
- **Core contracts, player movement, dash, first weapon system:** Miguel
- **Enemy wall pathing, per-level enemy mixes, breakable tank shield, Adam Smashed's charge combo:** Qizhang
- **Level 1 and 2 music picks, playtest mode removal:** Santiago
- **Bundled Java runtime:** Eclipse Temurin 21 (Eclipse Adoptium, GPLv2 with Classpath Exception)
- **Sprites:** 1-Bit Pack by Kenney (kenney.nl, CC0)
- **Sound effects:** Impact, Interface and Sci-Fi Sounds by Kenney (kenney.nl, CC0)
- **Level 1 music:** Cybershaman by Ruskerdax (opengameart.org/content/cybershaman, CC0)
- **Level 2 music:** Whispers in the Fog by Ruhinre (opengameart.org/content/whispers-in-the-fog, CC0)
- **Thanks for playing:** Unprompted

---

## UI text

Not story, but player-facing text kept in data the same way.

### `tutorial-prompts`
The tutorial room (#50): first room of the first run. One at a time, in this order; each goes away once the player does
it (speaker = the action the game checks for).
- **move:** // move: W A S D *(draft, for Harrison to review)*
- **shoot:** // shoot: left click (hold to keep firing) *(draft, for Harrison to review)*
- **dash:** // dash: Space. You can't be hit mid-dash. *(draft, for Harrison to review)*
- **special:** // special: right click *(draft, for Harrison to review)*
- **swap:** // swap weapons: Q *(draft, for Harrison to review)*
- **flask:** // flask: E heals you (when you're hurt) *(draft, for Harrison to review)*
- **build:** // build screen: Tab shows your weapons, upgrades and stats *(draft, for Harrison to review)*
- **pause:** // pause: Esc *(draft, for Harrison to review)*

### `controls`
The controls panel on the Title screen and in the pause menu (speaker = action, text = keys; a line with no speaker is
shown as a comment).
- // mouse recommended
- **move:** W A S D / arrows
- **aim:** mouse
- **attack:** left click (hold to keep firing / swinging)
- **special:** right click
- **dash:** Space (invincible while dashing)
- **reload:** R
- **swap weapon:** Q, or 1 / 2
- **flask:** E
- **build screen:** Tab
- **pause:** Esc
- **upgrade pick:** 1 / 2 / 3 or click; reroll: R
- **dialogue:** Space / Enter / click
- **Java editor:** Esc closes it
- **Hub:** E uses the desk or the terminal
