# Feedback log

Record play-test feedback here: from teammates, classmates and outside testers. Add the newest entries at the top.

When feedback turns into work, open an issue labeled `playtest-feedback` and put its number in the **Issue** column.

What we changed in response to each play-test, and why, is in [`playtest-response.md`](playtest-response.md).

| Date | Tester | Build / branch | Feedback | Severity | Issue | Status |
| ---- | ------ | -------------- | -------- | -------- | ----- | ------ |
| 2026-12-01 | Playtest | Playtest build | Enemies sometimes get stuck on walls and pillars | major | #129 | fixed |

**Severity:** blocker / major / minor / idea
**Status:** open / planned / fixed / won't fix

## Session notes

### 2026-12-01: playtest
- Observations: enemies sometimes get stuck on walls and pillars instead of coming round them.
- What we'll change: flow-field pathing per room (2x2 clearance like the room validator), straight at the player with
  line of sight, light separation, a sideways nudge when stuck; a smoke test that every enemy type reaches the player
  from behind walls in every room template (#129, docs/enemies.md "Pathing").

<!--
### YYYY-MM-DD: <who played, what build>
- Observations:
- Quotes:
- What we'll change:
-->
