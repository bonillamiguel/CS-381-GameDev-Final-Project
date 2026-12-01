# Devlog 3: Sprint 2, M2 Phase A: content for all three levels (2026-12-01)

**Author:** Qizhang (drafted with Claude Code from the git history, the PRs and the issues; Qizhang to review)
**Milestone:** M2 Final

Covers M2 Phase A: PRs #95-#105, all merged on Nov 30, and PR #106, which is in review. A full run now goes
Level 1 (Cyberjunk 2177), then Level 2 (Elden Necklace), then Level 3 (the Core), and ends when you beat
ASSIST.

## Done since last entry

- **Three levels in one run (#37, PR #95).**
  - Each level has its own floor data, chained Level 1 → 2 → 3.
  - Beating a boss loads the next level after 2.5 s.
  - Your upgrades and weapons carry over, along with your HP plus 35% of max HP.
  - Beating ASSIST ends the run with `Build succeeded.`
  - The smoke test now plays all three levels.
- **Level 2 and 3 rooms (#38, PR #96).** Eight rooms each, built by the Tools menu. Elden Necklace has
  gray stone with moss; the Core has white and pale gray with blue circuit lines. Each room has its own
  wave settings.
- **New enemy roles (#33, PR #97):**
  - **Tank**, MinTac Officer: a shield in front blocks 90% of damage, so you have to get round it.
    It telegraphs a shield bash.
  - **Summoner**, Netstroller: spawns Pop-up Ads, up to a cap, and they die with it.
  - **Exploder**, Flatbread: lights a fuse that flashes faster and faster, then explodes.
- **Enemy variants for Levels 2 and 3 (#34, PR #98).** Prefab Variants of the Level 1 enemies with new
  colours and stats:
  - Elden Necklace: Rotten Stray, Lord-Sworn-At Archer, Crucible Night-Shift Knight, Spirit Mailer Snail,
    Leaky Jar.
  - Core: Autocomplete, Suggestion Bot, Firewall, Content Farm, Fork Bomb.
- **Godrick the Glued, the Level 2 boss (#30, PR #99).** A delayed axe slam, a circular sweep, and
  orbiting necklaces that fire, each shot with its own aim line. At 50% HP he adds a fire-breath cone.
- **ASSIST, the final boss (#31, PR #100):**
  - shots that aim where you're going;
  - walls that close off part of the arena, with one gap;
  - a ring of tokens with a safe gap.
  - In phase 2 it copies up to three of your upgrades and tells you which ones
    (`// ASSIST.copy("Ruin Arc", ...)`).
- **Vitals timer (#32, PR #101).** The ASSIST fight has a 3-minute timer, tunable in a data asset. If it
  reaches zero, you die.
- **Noonveil, the third weapon (#29, PR #102).** A wide katana slash. Its special, **Transient
  Noonlight**, fires a glowing wave that passes through every enemy in a line. It's a pickup in the
  Level 2 start room.
- **23 upgrades (#39, PR #103).** Cyberjunk and Elden Necklace items:
  - Sandwichvistan: slows time after a dash.
  - Mono-Wi-Fi: chain hits.
  - Creeks of Ketchup: bleed.
  - Assassin's Crimson Spork: heal on crit.
  - Bloodhound's Shuffle: enemies lose you after a dash.
  - Smart-ish Link: homing bullets.
  - Flask of Mild Sadness: a healing flask.
  - plus stat upgrades.
- **Regenerated assets (PR #104).** Every scene, prefab and data asset the builders make, committed once
  at the end of the stack so the stacked PRs didn't fight over scene files.
- **Playtest fixes (PR #105).** Two rounds of fixes from playing the full run; see "Problems and fixes".
  - Every cooldown is on the HUD.
  - Upgrades have clear stacking rules: 16 stackable with a cap, 7 unique.
  - Each card shows `// owned: 1 -> 2 (max 3)` or `// unique`.
- **Builders no longer overwrite tuning (PR #106, in review).**
  - The Tools-menu builders only create assets that don't exist yet, so values tuned in the Inspector
    are kept.
  - **Tools > Playtest > Reset Assets to Defaults** asks first, then overwrites them with the defaults.

The smoke test now plays the whole three-level run by itself: **79 checks pass, 0 fail**.

## Problems and fixes

- **Melee hit through walls.** The Knives and Noonveil could hit enemies on the other side of a wall.
  - **Fix:** a shared `LineOfSight` check (a `Physics2D.Linecast` from the attacker to each target),
    used by:
    - player melee, the Pounce landing, the Step Over path and chain hits;
    - enemy and boss area attacks: slams, lunges, the tank bash, and Godrick's slam and sweep.
  - Explosions still go through walls on purpose.
  - The smoke test checks that a swing through a test wall does no damage, and that the same swing
    without the wall does.
- **Slow motion slowed the player too.** Sandwichvistan slowed the whole game, including our own fire
  rate, swings, reload and bullets.
  - **Fix:** a `PlayerClock` that runs faster by the same factor the world slows down. Movement, dash,
    firing, bursts, swings, reload, specials, the camera and our bullets use it; enemies and their
    bullets stay slowed.
  - The smoke test measures the real time between bursts: 0.295 s normally and 0.296 s in slow motion.
- **Two tank shields flashed at once.** We expected a shared material, but there wasn't one: every flash
  is per enemy. The second tank was really being hit, by a wide swing, the wave, or a chain hit.
  - The smoke test now hits one tank and checks that the other neither flashes nor takes damage.
- **No way to see cooldowns.**
  - **Fix:** the HUD shows each of these in the code-editor style, with a bar:
    - the special: `special = ready` or `special = 2.4s`;
    - the reload: `reloading... 0.6s`;
    - the flask: `flask = 1/1 [E]`;
    - each dash upgrade: `active 1.2s` while it runs, then `ready [Space]`.
  - It's driven by one new event, `GameEvents.PlayerAbilityChanged`.
  - The new smoke check also found an older bug: the HUD was told "not reloading" at the start of every
    reload.
- **Cooldown bars didn't show up.** The first bars were 6 px tall, and the fill's inset took 3 px off
  each side, leaving nothing visible. All bars are 10 px now.
- **The HUD was unreadable on Level 3's pale floor,** especially the weapon, special and ammo text in
  the bottom-right.
  - **Fix:** every HUD text group sits on a semi-transparent dark panel that sizes itself to its text,
    on every level.
  - The smoke test checks that every HUD text has a backing.
- **Some paths were only 1 tile wide.** The Level 3 server racks and queue barriers left 1-tile strips
  against the wall, and so did the Level 2 chapel altar.
  - **Fix:** a `RoomValidator` runs before any room is built and fails the build if a room breaks
    either rule:
    - every floor cell must be part of a free 2×2 block;
    - a flood fill from each door must reach every door, entry point and spawn point.
  - It found exactly those three rooms, and we fixed them.
  - The smoke test checks every placed room again at runtime with the player's real collider, on all
    three levels.
- **Unclear upgrade stacking.** Taking an upgrade twice did different things for different upgrades.
  - **Fix:** each one now has a max stack count. The full table is in `docs/upgrades.md`.
- **Rebuilding overwrote tuning.** Every rebuild reset the numbers on weapons, enemies and upgrades, and
  made thousands of lines of git noise in the prefabs. PR #106 fixes both.
- **Smaller things:**
  - ASSIST's phase-2 heal could save it from a killing blow, so we added a guard.
  - The Noonveil pickup sat on the door's entry point, so we moved it.
  - One smoke check was flaky because it measured a bullet fired before slow motion started.

## Who did what

The issue owner is credited below. **All Phase A code was written with Claude Code in one session from
Harrison's account.**
- Harrison set the order, played the full run twice and wrote the playtest feedback that became PR #105.
- Harrison merged the stack after testing it.
- The owners were requested as reviewers on their PRs.

- **Miguel (weapons and bosses):** Noonveil (#29, PR #102), Godrick the Glued (#30, PR #99, with
  Qizhang), ASSIST (#31, PR #100, with Qizhang), the vitals timer (#32, PR #101), and reviewer for the
  upgrade pool (#103) and the playtest fixes (#105).
- **Qizhang (enemies):** tank, summoner and exploder (#33, PR #97), the Level 2 and 3 enemy variants
  (#34, PR #98), and the Godrick and ASSIST fights together with Miguel (#30, #31).
- **Harrison (levels and progression):** floors and level switching (#37, PR #95), the Level 2 and 3
  rooms (#38, PR #96), the upgrade pool (#39, PR #103), the regenerated assets (PR #104), the playtest
  fixes (PR #105), and the create-only builders (PR #106).
- **Santiago (UI, art, audio):** no Phase A issues. The HUD changes in PR #105 build on his HUD (#21).
  His art direction (#3, PR #75) is still open.

## How we used coding agents

- **We gave Claude Code the full Phase A list in order.** It worked through it as stacked branches, one
  PR per issue, and stopped for us only on real questions.
- **It checked each PR in batchmode with Unity closed:** a compile, a full build, and the three-level
  smoke test.
- **People decided what to change.** Harrison played the full run twice and wrote the feedback (items
  1-9), and merged only after testing.
- **What worked:** the smoke test caught a real bug (the reload event), and the room validator found
  the narrow paths by itself.
- **What didn't:**
  - The agent can't see the game, so problems like the unreadable HUD and the 1-tile paths only showed
    up when a person played.
  - Each batchmode build and smoke run takes several minutes, so checking every change was slow.

## In progress

- PR #106 (create-only builders): waiting for review.
- #24: real SFX and music. #25: the lab-machine test and feedback form. #26: the Java runner prototype.
- #3 and PR #75: art direction and the art assets.

## Blockers / risks

- **Still placeholder art and audio,** with two weeks to the final build (Dec 14).
- **Reviews:** Phase A was reviewed by playing it, but no reviews were submitted on GitHub. Owners should
  review their areas there.
- **New risk with PR #106:** builder changes no longer reach existing assets on their own. After changing
  a builder, run **Reset Assets to Defaults**, or delete that asset and rebuild.

## Decisions made

- **Stacked PRs, one per issue, with the generated assets in a final PR (#104).** The stacked PRs never
  conflicted over scene files, and we merged them in order with merge commits.
- **A "wall" is any solid collider that can't take damage.** Adding a Wall layer would mean editing
  ProjectSettings, which `AGENTS.md` doesn't allow.
- **The player runs on its own clock** during slow motion, instead of every script compensating on its
  own.
- **Every upgrade is either stackable (with a cap) or unique.** The rules are in `docs/upgrades.md`.
- **A room that the player can't walk through fails the build,** instead of only logging a warning.
- **Builders create missing assets and never overwrite tuning.** Resetting is a separate, explicit menu
  item (PR #106).

## Playtest results (Dec 1)

<!-- TODO: fill in after the Dec 1 playtest. Who played which build, what worked, what broke, quotes, and the
     issues we filed (label playtest-feedback). Log each note in docs/feedback-log.md too. Devlog 4 (#59) covers
     the playtest in full. -->

- TODO

## What's next: Phase B

A proposal based on the open M2 issues; change it as we plan.

- **Opening and coding:** the Java runner prototype (#26), the Three Sum test harness (#44), the Java
  editor UI (#45), and the opening scene branches with ASSIST lines (#46).
- **Story and UI:** the dialogue system (#47), ASSIST lines (#48), the ending (#49), the tutorial room
  (#50), the pause menu (#51), and the victory and defeat screens (#52).
- **Run structure:**
  - fragment side rooms (#40) and AI suspicion (#36);
  - the hub with permanent upgrades and saving (#41), level select (#42), and door icons and a minimap
    (#43);
  - the difficulty curve (#35).
- **Art and audio:** real art in place of the placeholder shapes (#3, PR #75), real SFX and music (#24,
  #53), and credits.
- **Process:**
  - review and merge PR #106;
  - triage the playtest notes into issues (#28);
  - finish the lab test and feedback form (#25);
  - the bug bash, Dec 10-13 (#54);
  - the final build and `v1.0` tag by Dec 14 (#55);
  - Devlogs 4 and 5 (#59, #60).

## Screenshot / GIF

- TODO: Godrick's fire breath and the ASSIST fight with the walls and vitals timer.
