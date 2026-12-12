# Scope: what the Nov 17 plan promised, and what shipped

Our approved plan (Nov 17) split the game into **committed**, **should-have** and **stretch** features, plus design
details for levels, bosses, weapons, enemies and the parody references. This page checks each one against the shipped
game (v1.0, Dec 12) and lists what we added beyond it.

**Status:** **Done** = in the game as planned. **Changed** = in the game, but different from the plan (the reason is
given). The plan's content-draft appendix says every name in it is a placeholder; the parody references below came
from it, so each is marked changed, with what replaced it.

## Features

| Promised | Tier | Status | PRs | Notes |
| --- | --- | --- | --- | --- |
| Combat | Committed | Done | #71, #72, #74, #76, #77, #78, #87 | 8-direction movement and mouse aim, a dash with invincibility, ranged and melee weapons with right-click specials, red attack telegraphs, hit feedback (knockback, flash, shake, hit-stop). |
| 3 levels and 3 bosses | Committed | Done | #82, #83, #95, #96, #86, #99, #100; #143 | Cyberjunk 2177, Elden Necklace and the Core, with Adam Smashed, Godrick the Glued and ASSIST. Since #143 each level is three floors (see Design details). |
| Tech and imagination upgrades | Committed | Done | #85, #89, #103, #109 | Pick 1 of 3 after a fight, with reroll. The pool has 24 upgrades, tech and imagination. |
| Hub and save data | Committed | Done | #117, #156 | His apartment: the desk starts runs, the terminal sells permanent upgrades for credits. The save is JSON. |
| The Three Sum opening | Committed | Done | #110, #111, #112, #117, #155 | A bundled JDK runs off the main thread with a timeout that kills the process. Problems and hidden tests live in data. The story reacts to pass, fail or give up. |
| AI dialogue at key moments | Committed | Done | #113, #119, #154-#160 | A dialogue system with every line in data (`docs/story.md`). ASSIST speaks at level and boss intros, phase 2, deaths and the ending. Rewritten in script v2. |
| Level select | Committed | **Changed** | #124, #159 | The desk offers every unlocked level, with free upgrade picks for skipped ones, but **never the Core**. Script v2 made the Core a forced hijack: after Godrick, ASSIST pulls Daniel in. Choosing to enter would undo the story's point that ASSIST decides, not him. `-unlockAll` still offers every level for grading. |
| The ending | Committed | Done | #125, #160 | Rewritten in script v2: notifications at 6:00 AM, ACCESS DENIED at the lobby, the walk out, the credits, then an epilogue. |
| Fragment rooms with suspicion | Should-have | Done | #123, #126, #158, #143 | Pick 1 of 2 imagination upgrades. Each raises suspicion (tiers at 1 / 3 / 5). Fragments became traces of real people in #158. Since the S5 playtest a room keeps its offer until one is taken. |
| The vitals timer | Should-have | **Changed** | #101, #165 | Planned for ASSIST's phase 2; it runs for the **whole final fight** (165 s), so the fight is a race from the start. Since S19 it counts real time, so slow motion can't stretch it. |
| LeetGrind in the Hub | Stretch | Done | #149 | A workstation with coding problems that pay credits once each. |
| Python and C++ | Stretch | Done | #150, #153 | Bundled CPython and g++, with the same timeout and kill rules as Java. |
| AI dialogue escalating across runs | Stretch | **Changed** | #146, #155 | First as ASSIST's Hub-return lines (#146). Script v2 moved the escalation to a short work scene after every death: polite, then firm, then threatening, by runs and how far you got. The Hub stays quiet. |
| Shop and elite rooms | Stretch | Done | #151, #165 | One shop per room floor, one elite room per room floor. Since S12, elite rooms pay credits instead of an extra pick. |
| Heat-style modifiers | Stretch | Done | #151, #165 | Five modifiers at the desk's `heat.config()`, each paying extra credits. Made stronger in S12. |
| Controller support | Stretch | Done | #152 | Full gamepad support. On-screen key labels and the controls lists switch with the device in use. |

## Design details

| Promised | Status | PRs | What the code does |
| --- | --- | --- | --- |
| 3 levels of 6-8 rooms plus a boss | **Changed** | #82, #143 | Each level is **three floors**: two room floors, then a boss floor (an antechamber and the boss). Combat rooms per level: Cyberjunk 4-6, Elden Necklace 5-6, the Core 5-7. Each room floor also has a start room, an exit, a shop and fragment rooms, so a level has more rooms than planned. Cyberjunk and Elden Necklace can roll fewer than 6 *combat* rooms. |
| Dying returns you to the Hub with currency | Done (changed path) | #117, #155 | You keep the credits earned (per room and per boss). Since script v2 a death goes to a short work scene the next day, then home to the Hub. |
| Higher suspicion adds elite enemies | Done | #123 | From tier 2, enemies in later rooms (from the 2nd combat room) can be swapped for elites: 25% at tier 2, 50% at tier 3. |
| One extra ASSIST attack pattern per suspicion tier | Done | #123 | Tier 1 adds Spiral, tier 2 Fan, tier 3 DoubleRing (`AssistBoss.ExtraPatterns`). |
| Beating a boss lets runs start at the next level | **Changed** | #124, #159 | Beating Adam lets the desk start at Elden Necklace (with free picks). Beating Godrick doesn't add the Core: see Level select. |

### Bosses

| Boss | Promised | Status | PRs | What the code does |
| --- | --- | --- | --- | --- |
| Adam Smashed | Shotgun spread, charge, turret | Done | #86, #128 | Plus a 3-charge combo (#128) and a mortar when the player keeps away (S19, #165). |
| | Phase 2: implant + radial missile burst | Done | #86, #165 | The implant is a visual (a bolted-on spinning gear, #165). The radial burst is a ring of bullets rather than missiles. Phase 2 also adds a mortar barrage. |
| Godrick the Glued | Delayed axe slam, circular sweep, orbiting necklaces | Done | #99, #165 | The axe lands a beat later than it looks. S19 added follow-up swings and a glue lob. |
| | Phase 2: dragon head + fire-breath cone | Done | #99, #165 | The glued-on dragon head is a visual (#165). Phase 2 also adds shockwave rings and glue rain. |
| ASSIST | Predictive shots, "suggestion" walls | Done (renamed) | #100 | The shots aim where you're going. The walls are **partition walls**: a line across the arena with one gap, two at once in phase 2. Nothing in the game calls them "suggestions". S19 added the cursor, relocate and gridlock. |
| | Phase 2: vitals timer, copies your upgrades | Done / **changed** | #100, #101, #165 | Copies your most-held Tech upgrades and their behaviours (dash, homing, multishot, slam); fragments fail for it. Since S12 its HP also scales with your build. The vitals timer runs the whole fight (see above). |

### Weapons and enemies

| Promised | Status | PRs | What the code does |
| --- | --- | --- | --- |
| The Debugger plus two found weapons | **Changed** | #74, #76, #77, #102 | Three weapons. The Debugger and the Mantis Butter Knives are both carried **from the start**; only the Noonveil is **found**, a pickup in Level 2's start room. |
| Rushers, ranged, tanks, exploders, summoners | Done | #79, #80, #97, #98, #147 | All five roles. Each area has its own roster since #147. Tank shields break, and summoners alternate melee and ranged minions (#128). |

### Parody references

| Promised | Status | What the code does |
| --- | --- | --- |
| Teddies / Ruins currency | Changed (placeholder from the content-draft appendix, which says every name there is a placeholder) | One currency, **credits**, in every level and the Hub, to match the code-style UI everywhere (`credits = 120;`). |
| The Ripoffdoc shop | Changed (placeholder from the content-draft appendix, which says every name there is a placeholder) | Two shops: the **`shop.exe` vending machine** in a run ("somebody left a vending machine running": upgrades and a heal for credits, #151) and the **Hub terminal** for permanent upgrades (#117). |
| A "Welcome to Night-ish City" card | Changed (placeholder from the content-draft appendix, which says every name there is a placeholder) | Script v2's **save-file card** ("archive/cyberjunk_2177. Save file found: \"Kay\". 212 hours played.") and the game's **title card** ("CYBERJUNK 2177", with its tagline) open Level 1 (#154). |
| Sites of Grace Period that heal | Changed (placeholder from the content-draft appendix, which says every name there is a placeholder) | The **Site of Lace** in Limpgrave is Melinda's meeting spot (#157), not a heal. Healing is the **flask**'s job (the Flask of Mild Sadness upgrade), which refills when each level starts; the shop's heal and the fragment room's "rest" card help too. |

## Added beyond the plan

| Addition | PRs |
| --- | --- |
| Three floors per level, each ending in an exit, and a short boss floor | #143 |
| Area storylines, and other players' messages on the ground in Elden Necklace | #144, #157 |
| Employee 4472's nine notes, saved and reread at the desk | #145 |
| Each area's own enemies | #147 |
| `archive.index`, a bestiary of everything you meet | #148 |
| Script v2: the world of Prompt (2241), the day cycle with work scenes, Melinda, fragments as traces of real people, the forced Core, the lobby, the epilogue and his college frog game | #154-#160 |
| Look passes: lighting per level, dressed maps with landmark rooms, weather and parallax, game feel, story-scene and UI looks | #161-#165 |
| Balance passes S12-S21: boss HP, phase gates, ASSIST copying your build, the difficulty curve, power creep, stronger Heat, StrikeField boss patterns | #135, #165, #168 ([`difficulty.md`](difficulty.md)) |
| Flow-field enemy pathing (from the Dec 1 playtest) and per-level enemy mixes | #128, #131 |
| Tutorial room, pause menu, settings, build screen (Tab), door icons and minimap, victory and defeat screens | #118, #120, #140, #109, #122, #121 |
| First-run controls card and the Hub's "go to the desk" line | S22 (this PR) |
| Kenney 1-bit art for everything, tinted per place | #127 |
| Audio: Kenney sound packs, CC0 music, the Core's hum and heartbeat, final mix | #137, #166 |
| A smoke test that plays the whole game alone (1,200+ checks, a balance model, screenshots), a watchdog, and builds that leave `git status` clean | #94, #132, #133, #165, #168 |
| `-unlockAll` launch flag for demos and grading | #134 |
