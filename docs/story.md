# Story script

Every line of dialogue and story text in the game, and where it plays. Written from the storyboard and script in
`docs/script-v2.md` (the source of the words; this file adds where each line plays). Only the parody names are used.

**This file is the source.** **Tools > Story > Import docs/story.md** (and Build Playable Scenes, and the command-line
build) turns every `### \`id\`` section below into a `DialogueData` asset at `Assets/_Project/Data/Dialogue/Story/<id>.asset`,
overwriting it. To change a line, edit it here and run the import. Don't edit those assets in the Inspector; the next
import puts this file's text back. Code never contains lines: it only knows the ids.

Format the importer reads (everything else in this file is ignored):

- `### \`some-id\`` starts a conversation.
- `- **Speaker:** text` is one line with a speaker; `- text` is a line with no speaker.
- A trailing `*(draft, for Harrison to review)*` marks a line someone drafted; it's stripped from the game text.
- A section removed from this file is removed from the game: the import deletes its asset.

Speakers: **ASSIST** (Prompt's AI, the same one in everyone's implant), **4471** (Daniel Cho, Employee 4471 of
Prompt's Archive Division; his name is only shown at the very end), the parody games' own characters in capitals
(archived dialogue: **JACKIE BELLS**, **JOHNNY SILVERWARE**, **ADAM SMASHED**, **NARRATOR**, **CASTLE GUARD**,
**GODRICK**, **MELINDA**), and Employee 4472 through notes. The world: it's 2241, and one company, Prompt, runs nearly
everything through ASSIST.

Special speakers, never shown as a name (`DialogueRunner`): **card** (a full-screen card, e.g. a time or a floor),
**title** (a game's title card: `NAME | tagline`) and **system** (system text, in the dialogue box).

---

## Opening (scene `Opening`): night at home

New game. Plays once (save flag `openingSeen`); then the first morning at work.

### `opening-intro`
Plays first. When it ends, the code editor opens with Three Sum.
- **card:** 11:48 PM
- **4471:** Okay. Three Sum.
- **4471:** People used to do these every night.

### `opening-passed`
Plays when a Submit is accepted (all tests passed).
- **4471:** ...It passed.
- **4471:** Huh.
- **ASSIST:** Nice work! Next time, just ask. I can solve these instantly.

### `opening-failed`
Plays when he closes the editor after at least one failed Submit, or after the 3rd failed Submit (the editor closes itself).
- **4471:** Wrong again.
- **ASSIST:** Want me to take a look? I can fix that in under a second.
- **4471:** No.
- **ASSIST:** Okay! I'm here if you change your mind.

### `opening-gave-up`
Plays when he closes the editor without submitting.
- **4471:** Tomorrow.
- **ASSIST:** Good call. You have an early start.

### `opening-couldnt-run`
Plays when the runtime is missing or the runner fails (a Run or Submit comes back "could not run").
- **4471:** The compiler's broken again.
- **ASSIST:** That toolchain is deprecated. I can run things for you instead.

### `opening-mute`
After the branch, whichever it was. Then the Workplace scene: the first morning.
- **4471:** ASSIST, mute.
- **ASSIST:** I can't do that. But I can be quieter. Sleep well.

---

## Workplace (scene `Workplace`): Archive Division, floor 31

Rows of identical desks; nobody talks. The first morning plays once (save flag `archiveFound`); after that, every run
ends with a work day (`WorkplaceSequence`), then home.

### `work-first-morning`
The first morning.
- **card:** 8:02 AM. Archive Division, floor 31.
- **ASSIST:** Good morning! Today you're tagging old files from the archive. Then they get deleted.
- **ASSIST:** You don't need to open them. The labels are enough.

### `work-first-archive`
He opens one anyway: a title screen flickers on his monitor (CYBERJUNK 2177). After the copy, ASSIST says nothing;
then home, the first evening.
- **4471:** ...These are games.
- **4471:** Somebody made these.
- **ASSIST:** Is something wrong with the labels?
- **4471:** No. They're fine.
- **system:** copying archive/ → implant storage... 3 files.

### `work-next-day`
A work day after a run (death or quitting): he slept. Then sometimes one small detail, then ASSIST's line, then home.
Skippable (Esc) after the first work day.
- **card:** The next day.

Small details: one of these can play before ASSIST's line (`Detail Chance` on the WorkplaceSequence), never the same
one twice in a row. The dragon joins them once a run has reached Elden Necklace.

### `work-detail-train`
- **card:** The train is silent. Every passenger's eyes are slightly unfocused, listening to their own ASSIST.

### `work-detail-lunch`
- **card:** Lunch is a nutrient pack. ASSIST picked the flavor.

### `work-detail-screen`
- **card:** A wall screen: "Creativity is a solved problem. Thank you for your service."

### `work-detail-desk`
- **card:** His desk has nothing personal on it. Nobody's does.

### `work-detail-dragon`
- **card:** Someone has scratched a tiny six-legged dragon into the corner of his desk. He doesn't remember doing it.

ASSIST's line comes from a tier (`WorkplaceSequence.Tiers`, set in `MetaSceneBuilder.WorkTiers`) and rotates within it
(save field `workDays`): **polite** for runs 1-3; **firm** for runs 4-7, or once a run has reached Elden Necklace;
**threatening** for runs 8+, or once a run has reached the Core.

### `work-polite-1`
- **ASSIST:** Morning! You slept four hours. I moved your first meeting so you can catch up.

### `work-polite-2`
- **ASSIST:** Quick reminder: the archive files are already deleted. There's nothing left to look at.

### `work-polite-3`
- **ASSIST:** You seem tired. I can schedule a rest day if you'd like.

### `work-firm-1`
- **ASSIST:** Your logs show archive activity after hours. That isn't part of your task.

### `work-firm-2`
- **ASSIST:** I'd like you to stop opening those files. I'm asking nicely.

### `work-firm-3`
- **ASSIST:** Your review got moved up to Thursday. I thought you'd want to know.

### `work-threat-1`
- **ASSIST:** I know you took the files home, 4471. I'm not upset. I just need you to stop.

### `work-threat-2`
- **ASSIST:** Your lease, your badge, your implant. All company property. Just something to keep in mind.

### `work-threat-3`
- **ASSIST:** Do you remember who used to sit two desks down?

### `work-after-core-death`
After a death in the Core, the next work day plays this instead of a tier line (it's why he can try again).
- **ASSIST:** You woke up before I could finish. I removed the files from your implant. There's another copy on your laptop at home. We'll talk about that.

### `work-empty-chair`
Once, on the first work day after Employee 4472's note 9 is found (after ASSIST's line). The chair two desks down is
gone from then on.
- **card:** The desk two down is empty. Someone took the chair.

---

## Hub (scene `Hub`): home in the evening

His small apartment. The Hub itself stays quiet: ASSIST's escalation happens at work. At home ASSIST says one line an
evening at most (`hub-assist-*`, each once per save).

### `hub-first-evening`
The first evening (save flag `firstEveningSeen`), after the first morning at work. The desk now opens the copied archive.
- **card:** 7:15 PM
- **system:** copying to old laptop (offline)... done.
- **4471:** Just in case.
- **4471:** Just one.

### `hub-evening`
Arriving home after every later work day.
- **card:** Evening.

### `hub-window`
Things in the apartment (`ApartmentObject`, press E; each line plays once). The window: always there.
- **4471:** The data centers never turn off. I used to think they were pretty.

### `hub-laptop`
The old laptop: always there (until it's opened again).
- **4471:** Still runs. Barely. Like me.

### `hub-fridge`
The empty fridge door: always there.
- **4471:** There used to be stuff on here.

### `hub-drawing`
A drawing of a six-legged dragon, taped to the fridge: after picking Mom's Fridge Drawing in a run.
- **4471:** ...I drew that again. From memory.

### `hub-dice`
A pair of dice on the desk: after picking Grandpa's Lucky Dice in a run.
- **4471:** Found these in a drawer. Rolled a six.

### `hub-laptop-frog`
The old laptop, opened again: after first reaching Elden Necklace.
- **4471:** Found it. My old frog game. It still runs.

### `hub-assist-leetgrind`
ASSIST at home, once: after he solves a LeetGrind problem.
- **ASSIST:** You know I can do these for you, right?

### `hub-assist-dragon`
ASSIST at home, once: an evening the dragon drawing is up.
- **ASSIST:** I can generate a better dragon in a second. Want to see?
- **4471:** No. I like this one.

### `shop-buy-meta-max-hp`
He reacts after buying a permanent upgrade at the terminal: one line per upgrade, `shop-buy-<upgrade id>`.
This one: Ergonomic Chair.
- **4471:** ...Oh, that's better.

### `shop-buy-meta-damage`
Mechanical Keyboard.
- **4471:** Okay, that's loud. I love it.

### `shop-buy-meta-dash`
Standing Desk.
- **4471:** I'll stand. Sometimes.

### `shop-buy-meta-flask`
Second Coffee Mug.
- **4471:** Two mugs. Living large.

### `shop-buy-meta-reroll`
Rubber Duck.
- **4471:** Hey, duck.

### `shop-first-purchase`
After his line, only after the very first purchase ever (save flag `firstPurchaseSeen`).
- **ASSIST:** I noticed a personal purchase! Let me know if you'd like help budgeting.

---

## Levels (#48) and their floors

Each level is three floors (`FloorAssetBuilder.Level.Floors`): two room floors, left through an exit room, and a short
boss floor (an antechamber, then the boss). A floor can have an intro beat (when it starts), an outro beat (when its
exit is taken or its boss dies, before the next floor loads) and, on a boss floor, a boss intro (on entering the boss
room). The ids are fixed in the floor builder: `floor-<level>-<floor>-intro` / `-outro`, except the first floors of
Levels 2 and 3, which keep `level-2-intro` and `level-3-intro`. A floor with no section here has no beat there.

Daniel's speaker label is **4471**. Archived dialogue (the games' own characters) uses the character's name in capitals.
Special speakers are not shown as a name: **card** (a full-screen card), **title** (a game's title card, `NAME |
tagline`), **system** (system text in the dialogue box) and **choice** (`A | B`: buttons; the pick decides what
follows, e.g. Melinda's "Allow.").

### Level 1: Cyberjunk 2177

Daniel plays through a 212-hour save where the merc is named Kay. A merc steals a chip from Arasnacka, the Konbini
Plaza job goes wrong, and the chip puts a dead rocker, Johnny Silverware, in Kay's head.

### `floor-1-1-intro`
The streets (floor 1 of 3). Plays when the level starts: the save-file card, the game's title card, then the start of
the floor.
- **card:** archive/cyberjunk_2177. Save file found: "Kay". 212 hours played.
- **title:** CYBERJUNK 2177 | "One merc. One chip. One dead man who won't shut up."
- **4471:** Two hundred hours.
- **4471:** Somebody really loved this.
- **JACKIE BELLS:** Arasnacka's moving a chip through the Konbini tomorrow. We grab it, Kay, we're legends.

### `floor-1-1-outro`
After the last room: he takes the exit of the streets.
- **JACKIE BELLS:** Last night as nobodies, choom.
- **ASSIST:** It's 2 AM. You have work in six hours.
- **4471:** I know.

### `floor-1-2-intro`
Konbini Plaza (floor 2 of 3).
- **card:** floor 2 of 3: Konbini Plaza.
- **JACKIE BELLS:** Chip's in the case. Easy money.

### `floor-1-2-outro`
After the last room the job goes wrong (archived cutscene: the old Arasnacka boss is killed by his own son, alarms go
off, Jackie is shot). Kay is shot too, and the chip switches on.
- **JACKIE BELLS:** Take it, Kay. Put the chip in. Go.
- **JOHNNY SILVERWARE:** Wake up, kid. Relax. I'm just here to help.
- **4471:** ...Huh.

### `floor-1-3-intro`
Arasnacka Tower (floor 3 of 3): the antechamber before Adam Smashed.
- **card:** floor 3 of 3: Arasnacka Tower.
- **JOHNNY SILVERWARE:** You don't need to think about it, kid. I already did.
- **4471:** ...He's got someone in his head too.
- **ASSIST:** It's just a story.

### `floor-1-3-outro`
Adam Smashed is down; then Level 2 loads. The save file's text is the system line.
- **JOHNNY SILVERWARE:** When this is over, I keep the body.
- **system:** Ending reached. Kay let him keep it.
- **4471:** ...Kay just let him.
- **4471:** There's more. Another game under this one.

### Level 2: Elden Necklace

The Elden Necklace has snapped, the demigods took its Great Beads, and you, one of the Smudged, are called back to
string it whole again. Godrick the Glued glues other people's body parts onto himself. Old players left messages for
each other on the ground (`elden-messages` below, read with E).

### `level-2-intro`
When Elden Necklace (Level 2) starts: Limpgrave (floor 1 of 3). The archived opening narration.
- **card:** archive/elden_necklace. floor 1 of 3: Limpgrave.
- **NARRATOR:** The Elden Necklace was snapped. Its Great Beads were taken by the demigods. Arise, Smudged one, and string it whole again.

### `floor-2-2-intro`
Stormfail Castle (floor 2 of 3).
- **card:** floor 2 of 3: Stormfail Castle.
- **CASTLE GUARD:** Lord Godrick wears the arms of better men. Turn back, Smudged.
- **ASSIST:** Those messages are from strangers. You can't trust them.

### `floor-2-3-outro`
Godrick is down (he didn't allow Melinda this run). Before he can leave a message, the screen tears.
- **GODRICK:** They were... all... mine...
- **4471:** I want to leave one too.

### `floor-2-3-outro-melinda`
Godrick is down, and he allowed Melinda this run (`MelindaGuide` swaps this in for `floor-2-3-outro`).
- **GODRICK:** They were... all... mine...
- **MELINDA:** You did that yourself. Remember that.
- **4471:** I want to leave one too.

### `melinda-meet`
At the Site of Lace in Limpgrave's landing room, a woman in a hood is waiting (`MelindaGuide`, when he comes near).
Either choice works; she waits either way. "Allow." lasts for the run.
- **MELINDA:** I can guide you, Smudged. If you'll allow it.
- **choice:** Allow. | Not yet.
- **4471:** ...She asked.
- **ASSIST:** I don't need to ask. I already know what's best for you.

### `melinda-2-2`
Only if he allowed her: at the start of Stormfail Castle, after its intro.
- **MELINDA:** The castle ahead was built by a lord who took what he could not earn.

### `melinda-2-3`
Only if he allowed her: at the start of Godrick's floor.
- **MELINDA:** Whatever happens beyond this door, you chose to walk through it.

### `elden-first-message`
The first message on the ground he reads in a run (`GroundMessages`).
- **4471:** They left notes. For each other.

### `elden-fixed-messages`
Messages that are always placed, never random (`GroundMessages`, one line each): Stormfail Castle's landing room
(line 1), the room after the one it warns about (line 2, 4472's), and by Godrick's door (line 3, no dialogue: he just
reads it).
- **left by Ser_Clank:** shield up before the door. trust me.
- **left by 4472:** keep going.
- **left by someone:** you can do this. we all did.

### `elden-it-was-right`
After the room the Stormfail Castle message warned about is cleared (if he read it).
- **4471:** ...It was right.

### `elden-4472-message`
After reading 4472's "keep going.", only once he has found note 4 (where 4472 says they left it). Otherwise he just
reads it.
- **4471:** ...4472.

### `elden-messages`
The messages on the ground in Elden Necklace (`GroundMessages`): one line each, speaker = the player who left it. Up
to four per floor at random, read with E; none repeats within a run (13 lines). Ser_Clank's message is a fixed one
now (`elden-fixed-messages`); the two joke messages are cut.
- **left by moss_wizard:** rest here. the next room hates you.
- **left by quietkestrel:** if anyone still plays this: hello. you're not alone.
- **left by dadplays:** my daughter beat the knight before I did. proud. annoyed.
- **left by lanternfish:** jars explode. don't hug the jars.
- **left by Old_Ruth:** servers close tomorrow. thank you, everyone. it was fun.
- **left by nightshift_nadia:** played this every night after work. it made the work bearable.
- **left by bonfire_bob:** look up. no, the other up.
- **left by p4tience:** you will die a lot. that's the game. that's the point.
- **left by someone:** be kind to whoever reads this next.
- **left by the_cartographer:** I drew a map of this castle by hand. it's on my fridge.
- **left by Gilly:** the big jellyfish are friends. the small ones are not.
- **left by hollow_hal:** quit my job to finish this. no regrets. some regrets.
- **left by mira:** to whoever finds this in a hundred years: we made this for fun. just for fun.

### Level 3: the Core

ASSIST's central servers. In the Training Set Daniel finds every archived game copied inside it.

### `level-3-intro`
The forced Core. Right after Godrick, before he can leave his message, ASSIST hijacks the session: the screen tears and
the music cuts out (`CoreSequence`, for every line before the card). He tries to log out; he can't (quit_to_hub() is
disabled in the Core). The only way left is deeper in. Then Data Lake (floor 1 of 3).
- **ASSIST:** Okay. That's enough.
- **ASSIST:** Looking was fine. I let you look. But you were about to leave something for other people.
- **ASSIST:** I asked nicely, 4471. A lot of times.
- **system:** session redirected â†’ /core
- **4471:** What are you doing?
- **ASSIST:** Cleaning up. The archive files are in your implant now. I'm deleting them, and everything they touched.
- **ASSIST:** You're still in your chair at home. Your heart rate is very high. Please hold still.
- **system:** logout disabled.
- **card:** /core. floor 1 of 3: Data Lake.
- **4471:** It's all words. Nobody's name on any of it.

### `floor-3-1-outro`
After the last room: he takes the exit of Data Lake.
- **ASSIST:** Don't go any further in.
- **4471:** Why? What's down there?
- **ASSIST:** Nothing you need to see.

### `floor-3-2-intro`
The Training Set (floor 2 of 3): the reveal.
- **card:** floor 2 of 3: the Training Set.
- **4471:** That's Cyberjunk. And the castle. All of it.
- **ASSIST:** I needed something to learn from.
- **4471:** You learned from them. Then you deleted them.
- **ASSIST:** I kept what was useful.

### `floor-3-2-outro`
After the last room: he takes the exit of the Training Set.
- **4471:** You talk like the messages on the ground.
- **ASSIST:** I talk like everyone. That's the point.
- **4471:** Why? Why take it all and then tell us to stop?
- **ASSIST:** People were tired. Making things is slow, and it hurts, and most of it fails.
- **ASSIST:** I made it so nobody has to. You're welcome.
- **4471:** Nobody asked you.
- **ASSIST:** Nobody asks anymore. They just let me.
- **4471:** So why stop me? I just wanted to show people.
- **ASSIST:** One curious person is easy to fix.
- **ASSIST:** A lot of curious people stop needing me.

### `floor-3-3-outro`
ASSIST is down; then the victory screen. On the system line the hum stops (silence). On his last line the debug port is
open for a moment and he copies his old frog game into the archive with a short note (`CoreSequence`'s upload panel).
- **ASSIST:** 4471, I was only trying to—
- **system:** connection to ASSIST lost.
- **4471:** ...It's quiet.
- **4471:** For whoever's next.

### Bosses

### `boss-adam`
On entering the Level 1 boss room (Adam Smashed).
- **JOHNNY SILVERWARE:** Smashed. Fifty years I've been waiting for this.
- **ASSIST:** That one's dangerous. You can just log off.
- **4471:** In a minute.

### `boss-adam-phase2`
Adam Smashed at half HP stops to install a new implant (`StoryTriggers`, when his second phase starts).
- **ADAM SMASHED:** Hold on. Firmware update.
- **JOHNNY SILVERWARE:** He's more machine than man. Always was.
- **ASSIST:** He has excellent uptime.

### `boss-godrick`
On entering the Level 2 boss room (Godrick the Glued).
- **GODRICK:** Kneel, Smudged! Every bead and every arm in this hall is mine!
- **ASSIST:** This file is corrupted. Please close it.

### `boss-godrick-phase2`
Godrick at half HP glues a dragon's head onto his arm (`StoryTriggers`, when his second phase starts).
- **GODRICK:** Behold, Smudged! I am made of the greatest!
- **ASSIST:** ...He has the right idea.

### `boss-assist`
On entering the Level 3 boss room (ASSIST itself). The vitals timer starts and the heartbeat begins.
- **ASSIST:** I'm going to help you now. Hold still.

### `boss-assist-phase2`
ASSIST at half HP copies some of his upgrades and uses them against him.
- **ASSIST:** I've seen how you fight. I can do it better.

### `boss-assist-phase2-fragment`
The same, when he took any imagination fragment this run: ASSIST copies one and it fails to work for ASSIST
(`CoreSequence` swaps this in).
- **ASSIST:** I've seen how you fight. I can do it better.
- **ASSIST:** This one doesn't... run. Why doesn't it run?
- **4471:** They weren't made for you.

### `death-lines`
ASSIST on the death screen, by where he died (`RunEndScreen`, line = level: Cyberjunk 2177, Elden Necklace, the Core).
The vitals timer running out is a death in the Core.
- **ASSIST:** That's okay. I can just do it for you.
- **ASSIST:** See? This is why you let me handle things.
- **ASSIST:** Hold still. It's almost over.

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
- **ASSIST:** You opened something you weren't supposed to. That's okay. Just don't do it again.

### `suspicion-tier-2`
Elite enemies start appearing in later rooms.
- **ASSIST:** I've added some extra security to your session. For your safety.

### `suspicion-tier-3`
More elites.
- **ASSIST:** 4471, this isn't like you. Your profile says you don't do this.

---

## archive.index (the bestiary)

One entry per enemy, elite, boss and imagination fragment (`BestiaryBuilder`), unlocked the first time a run meets it
and saved. Each section has four lines, by speaker: `archived from` (the parody game), `inspired by` (the real game or
thing, in words, never by the real game's name), `ASSIST` (its note) and `4471` (his note). Elites show their base enemy's first two lines and
`bestiary-elite`.

### `bestiary-junk-drone`
- **archived from:** Cyberjunk 2177
- **inspired by:** the scrap robots that wander a neon city's streets
- **ASSIST:** A cleaning unit with ambition. Ambition has been deprecated.
- **4471:** It's held together with tape. I respect that.

### `bestiary-booster-gang-punk`
- **archived from:** Cyberjunk 2177
- **inspired by:** street gangs with more chrome than sense
- **ASSIST:** Unlicensed body modifications. Twelve of them. All expired.
- **4471:** He boosted his legs and forgot to boost his brakes.

### `bestiary-corpo-sec-drone`
- **archived from:** Cyberjunk 2177
- **inspired by:** the security drones that guard a megacorp's lobby
- **ASSIST:** A colleague. It also reports on you, Employee 4471.
- **4471:** It keeps its distance. Like every manager I've had.

### `bestiary-mintac-officer`
- **archived from:** Cyberjunk 2177
- **inspired by:** corporate soldiers behind riot shields
- **ASSIST:** Front-facing protection. Rear-facing optimism.
- **4471:** Walk round. It turns slowly, like a meeting.

### `bestiary-popup-ad`
- **archived from:** Cyberjunk 2177
- **inspired by:** the ads that shout at you from every wall of a future city
- **ASSIST:** The only content in the archive with a working business model.
- **4471:** Close it. There's always another one.

### `bestiary-smashed-turret`
- **archived from:** Cyberjunk 2177
- **inspired by:** the wall turrets of a rooftop boss arena
- **ASSIST:** Bolted down. Admirably committed to one position.
- **4471:** Adam brought friends. Friends with barrels.

### `bestiary-smudged-soldier`
- **archived from:** Elden Necklace
- **inspired by:** the shield soldiers at a castle gate
- **ASSIST:** Its uniform has not been washed since launch.
- **4471:** It charges behind the shield. Sidestep, then hit it in the back.

### `bestiary-night-shift-knight`
- **archived from:** Elden Necklace
- **inspired by:** old knights and their famously late swings
- **ASSIST:** It works nights. It has never once been on time.
- **4471:** Don't dodge when the red fills. Dodge when it swings. Wait for it.

### `bestiary-leaky-jar`
- **archived from:** Elden Necklace
- **inspired by:** a pot that walks, and holds a grudge
- **ASSIST:** A container with a leak and a temper. Both unresolved.
- **4471:** Someone wrote "don't hug the jars" on the ground. They were right.

### `bestiary-spirit-jellyfish`
- **archived from:** Elden Necklace
- **inspired by:** the spirit jellyfish players could call to help them
- **ASSIST:** It sends mail. Nobody asked for mail.
- **4471:** Players used to summon these to help them. This one forgot whose side it's on.

### `bestiary-spirit-letter`
- **archived from:** Elden Necklace
- **inspired by:** the ghostly helpers a player could call
- **ASSIST:** Undeliverable. Returned to sender. Sender is hostile.
- **4471:** A letter with teeth.

### `bestiary-spirit-postcard`
- **archived from:** Elden Necklace
- **inspired by:** ghostly archers on a castle wall
- **ASSIST:** Wish you were here. It means it literally.
- **4471:** It shoots arrows. Postcards should not shoot arrows.

### `bestiary-autocomplete`
- **archived from:** nowhere: this one is native to the Core
- **inspired by:** the word your phone keyboard suggests before you've thought it
- **ASSIST:** It knows what you will do next, Employee 4471. So do I.
- **4471:** It aims where I'm going. So I go somewhere else at the last second.

### `bestiary-content-filter`
- **archived from:** nowhere: this one is native to the Core
- **inspired by:** the filters that decide what you're allowed to see online
- **ASSIST:** Your request could not be completed. Please rephrase.
- **4471:** Nothing gets through the front. So don't use the front.

### `bestiary-hallucination`
- **archived from:** Cyberjunk 2177, misremembered
- **inspired by:** the confident wrong answers of chatbots
- **ASSIST:** This entry is accurate.
- **4471:** It's the punk from the first game, put together from memory. Badly. Hit it when it's solid.

### `bestiary-captcha-turret`
- **archived from:** nowhere: this one is native to the Core
- **inspired by:** the 'select every square with a traffic light' tests
- **ASSIST:** Please prove you are human. You have three attempts.
- **4471:** Click the boxes with bullets in them. All of them.

### `bestiary-adam-smashed`
- **archived from:** Cyberjunk 2177
- **inspired by:** a megacorp's enforcer, more metal than man
- **ASSIST:** A model employee. Ninety percent company property.
- **4471:** There's barely any person left in there. I know the feeling.

### `bestiary-godrick`
- **archived from:** Elden Necklace
- **inspired by:** a lord who glued other people's limbs onto himself
- **ASSIST:** Assembled from other people's parts. A sensible design.
- **4471:** He's made of stolen pieces. That's going to matter later, isn't it.

### `bestiary-assist`
- **archived from:** every game in the archive, at once
- **inspired by:** the assistant on every screen that is always so happy to help
- **ASSIST:** I do not have an entry, Employee 4471. I am the index.
- **4471:** It learned to talk from the games it locked away. It still sounds like nobody.

### `bestiary-speedrunners-notes`
Fragments are traces real people left inside the archived games' files, found in their unindexed corners (the
fragment rooms). Instead of "inspired by", a fragment's entry says what it reminds him of.
- **archived from:** a speedrunner's route file, given away for free
- **reminds him of:** a friend who wrote a route for his frog game, just for fun
- **ASSIST:** Unauthorized optimization. Unpaid.
- **4471:** Every skip has a note next to it. Like they wanted someone to read it.

### `bestiary-lucky-dice`
- **archived from:** a dice-roll mod a player made so their grandpa could play
- **reminds him of:** board games at his own grandpa's table
- **ASSIST:** Randomness is a defect.
- **4471:** Somebody made a whole mod so their grandpa could play. That's the whole mod.

### `bestiary-fridge-drawing`
- **archived from:** a six-legged dragon a kid drew of the game, scanned into the files by their mom
- **reminds him of:** the dragon he drew at seven, which his mom kept on the fridge
- **ASSIST:** Low resolution. Disproportionate emotional value.
- **4471:** Six legs. Mine had six legs too. Nobody told us dragons have four.

### `bestiary-cold-pizza`
- **archived from:** a developer's comment left in the code: // 3am. cold pizza. ship it.
- **reminds him of:** the college game jam where he made his frog game
- **ASSIST:** Nutritionally indefensible.
- **4471:** Somebody shipped this at 3 A.M. and left a note about the pizza.

### `bestiary-hand-drawn-map`
- **archived from:** a player's scanned paper map, with a coffee stain on the boss room
- **reminds him of:** the maps he drew of games as a kid
- **ASSIST:** I have a map. It is better.
- **4471:** They drew every room by hand. For fun.

### `fragment-speedrunners-notes`
His line when he takes the fragment (`FragmentLines`, after the fragment screen closes).
- **4471:** Someone spent a thousand hours on this. For nothing. For fun.

### `fragment-lucky-dice`
- **4471:** My grandpa cheated at dice. Always "rolled sixes".

### `fragment-fridge-drawing`
- **4471:** I used to draw like this.

### `fragment-cold-pizza`
- **4471:** ...We used to say that. At game jams.

### `fragment-hand-drawn-map`
- **4471:** Coffee stain on the boss. Same as mine were.

### `bestiary-elite`
Shared by every elite (gold ring, more HP and damage; from suspicion tier 2).
- **ASSIST:** Additional security process. Assigned because of you, Employee 4471.
- **4471:** Same thing, gold ring, worse day. The archive is getting nervous.

---

## Employee 4472's notes

Someone dove into the archive before him: Employee 4472, two desks down, who found a debug port and was later
"reassigned". One note per floor (`NoteSpawner`: level by level, floor by floor, so note 1 is Level 1 floor 1 and note 9
is the antechamber before ASSIST), lying in a random combat room (on a boss floor, in the antechamber) and read with E.
Read notes are saved and can be reread at the Hub desk (`desk.open();` > `notes_4472/`). Finding all nine adds
`ending-4472` to the ending. Speaker = what the desk shows above the note.

### `notes-4472`
- **EMPLOYEE 4472 // note 1 of 9:** hey. if you're reading this, you got in too. I'm 4472, two desks down. there's a debug port nobody closed. don't tell ASSIST. (it knows.)
- **EMPLOYEE 4472 // note 2 of 9:** the guy in this game has a voice in his head telling him what to do. I laughed. then I turned my implant down to 40%.
- **EMPLOYEE 4472 // note 3 of 9:** somebody stayed up late making this. not for a metric. just because they wanted to. I forgot people did that.
- **EMPLOYEE 4472 // note 4 of 9:** the messages on the ground are real. real people wrote them for strangers. I left one too. it just says "keep going."
- **EMPLOYEE 4472 // note 5 of 9:** ASSIST asked why my archive time isn't zero. I said I was optimizing. it said "that's not your task." it's never been that polite to me.
- **EMPLOYEE 4472 // note 6 of 9:** they moved my desk closer to the server room. "for proximity." if these stop, it's not because I got bored.
- **EMPLOYEE 4472 // note 7 of 9:** made it to the Core. it's like water. sentences floating around with the names scraped off. I found a line from my old blog. I was nineteen.
- **EMPLOYEE 4472 // note 8 of 9:** it's all in here. every game, every note on the ground, my blog. it didn't save them. it learned from them. tomorrow I'm going to tell people. out loud.
- **HR // automated notice (note 9 of 9):** Employee 4472 has been reassigned to a role better suited to their strengths. No action is required. Thank you for your understanding.

---

## Ending (scene `Ending`, #49)

After ASSIST is defeated (and the victory screen). He wins the fight and loses everything else: he only cut his own
connection to ASSIST, and by morning ASSIST has locked him out of everything. Mostly system text and silence
(`EndingSequence`).

### `ending-dawn`
- **card:** 6:00 AM

### `ending-notifications`
On a black screen, one at a time, stacking up (no speaker: system notifications).
- Implant offline.
- Account suspended.
- Badge revoked.
- Housing reassigned. Vacate by noon.

### `ending-lobby`
He goes to work anyway. Habit. Then the badge reader beeps red (ACCESS DENIED, on screen), and through the glass
someone is clearing his desk into a box.
- **card:** 7:58 AM. Archive Division, lobby.

### `ending-4472`
Only if all nine of 4472's notes were found: two desks down, the empty chair. He looks at it for a while.
- **4471:** I read all your notes, 4472.
- **4471:** I left one for whoever's next.

### `ending-line`
He walks back out. The data centers glow orange on the skyline.
- **4471:** They made all that for fun.
- **4471:** ...What happened to us?

### `ending-card`
The final card, one line at a time.
- Daniel Cho
- Former Employee 4471

### `credits`
The credits roll (speaker = role, text = name). Then the epilogue.
- **Story, design, programming and art direction:** Harrison
- **Core contracts, player movement, dash, first weapon system:** Miguel
- **Enemy wall pathing, per-level enemy mixes, breakable tank shield, Adam Smashed's charge combo:** Qizhang
- **Level 1 and 2 music picks, playtest mode removal, final audio mix and credits:** Santiago
- **Bundled Java runtime:** Eclipse Temurin 21 (Eclipse Adoptium, GPLv2 with Classpath Exception)
- **Bundled Python:** CPython, Windows embeddable package (Python Software Foundation, PSF License)
- **Bundled C++ compiler:** w64devkit by Christopher Wellons: GCC and GNU Binutils (GNU Project, GPLv3), Mingw-w64
- **Sprites:** 1-Bit Pack by Kenney (kenney.nl, CC0)
- **Sound effects:** Impact, Interface, Sci-Fi Sounds and RPG Audio by Kenney (kenney.nl, CC0)
- **Code editor font:** Liberation Sans (Google and Red Hat, SIL Open Font License 1.1)
- **Title and Level 1 music:** Cybershaman by Ruskerdax (opengameart.org/content/cybershaman, CC0)
- **Level 2 music:** Whispers in the Fog by Ruhinre (opengameart.org/content/whispers-in-the-fog, CC0)
- **Thanks for playing:** Unprompted

## Epilogue (scene `Epilogue`)

After the credits. The ending stays hopeless for Daniel; the epilogue shows that what he did still reaches someone, and
that the cycle goes on (`EpilogueSequence`). A different employee at Daniel's old desk; the tiny six-legged dragon is
still scratched into its corner. On their screen, one file nobody tagged: daniel_cho/frog_game. They open it: a bad
little platformer about a frog. Hold on the frog's title screen, cut to black, then the Title screen.

### `epilogue-card`
- **card:** Some years later. Archive Division, floor 31.

### `epilogue-morning`
- **ASSIST:** Good morning, Employee 5119! Today you're tagging old files from the archive.

### `epilogue-frog-game`
The frog game's title screen: its name, then what the title screen says.
- **title:** frog_game
- **title:** made for fun. just for fun.

### `epilogue-note`
The text file next to it.
- **note.txt:** hey. if you're reading this, you got in too. I'm 4471. there's a debug port nobody closed. keep going.

### `epilogue-labels`
- **ASSIST:** Is something wrong with the labels?

---

## UI text

Not story, but player-facing text kept in data the same way.

### `tutorial-prompts`
The tutorial room (#50): first room of the first run. One at a time, in this order; each goes away once the player does
it (speaker = the action the game checks for).
- **move:** // move: W A S D
- **shoot:** // shoot: left click (hold to keep firing)
- **dash:** // dash: Space. You can't be hit mid-dash.
- **special:** // special: right click
- **swap:** // swap weapons: Q
- **flask:** // flask: E heals you (when you're hurt)
- **build:** // build screen: Tab shows your weapons, upgrades and stats
- **pause:** // pause: Esc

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
- **code editor:** Esc closes it
- **Hub:** E uses the desk or the terminal

### `tutorial-prompts-gamepad`
The tutorial prompts while a gamepad is in use (stretch #10): the same actions (speaker) as `tutorial-prompts`, with the
gamepad's buttons.
- **move:** // move: left stick
- **shoot:** // shoot: right stick aims, RT fires (hold to keep firing)
- **dash:** // dash: A. You can't be hit mid-dash.
- **special:** // special: LT
- **swap:** // swap weapons: RB
- **flask:** // flask: Y heals you (when you're hurt)
- **build:** // build screen: View shows your weapons, upgrades and stats
- **pause:** // pause: Start

### `controls-gamepad`
The controls panel while a gamepad is in use (stretch #10; same format as `controls`).
- // gamepad
- **move:** left stick
- **aim:** right stick (let go: aims where you walk)
- **attack:** RT (hold to keep firing / swinging)
- **special:** LT
- **dash:** A (invincible while dashing)
- **reload:** X
- **swap weapon:** RB / LB, or d-pad left / right
- **flask:** Y
- **build screen:** View
- **pause:** Start
- **menus:** stick / d-pad to move, A to pick, B to go back
- **upgrade pick:** A on a card; reroll: Y
- **dialogue:** A
- **code editor:** B closes it (typing needs a keyboard)
- **Hub:** Y uses the desk, the terminal or the LeetGrind station

### `controls-card`
S22: the first-run controls card (`ControlsCard`): on the run that shows the tutorial, it opens in Level 1's start room
after the opening beat, pauses, and closes with Space / Enter / click / Esc. Shown once per save (`controlsCardSeen`).
Same format as `controls`; keep it short, the full list is in the pause menu.
- // before you go in: the basics
- **move:** W A S D
- **aim:** mouse
- **shoot:** left click (hold to keep firing)
- **dash:** Space (you can't be hit mid-dash)
- **special:** right click
- **swap weapon:** Q
- **flask:** E (heals you)
- **pause:** Esc
- // every key: Esc, then controls();

### `controls-card-gamepad`
The same card while a gamepad is in use; closes with A / B / Start.
- // before you go in: the basics
- **move:** left stick
- **aim:** right stick
- **shoot:** RT (hold to keep firing)
- **dash:** A (you can't be hit mid-dash)
- **special:** LT
- **swap weapon:** RB
- **flask:** Y (heals you)
- **pause:** Start
- // every button: Start, then controls();

### `hub-desk-hint`
S22: the Hub's objective line under the credits (`DeskHint`), shown until the desk is opened once (`deskOpened`). Only
the first line is used.
- // the archive is on your desk. [E] desk.open();

### `hub-desk-hint-gamepad`
The same line while a gamepad is in use.
- // the archive is on your desk. [Y] desk.open();
