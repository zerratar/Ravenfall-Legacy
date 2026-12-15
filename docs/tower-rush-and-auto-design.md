# Tower boss rush and the tower going on by itself (design draft, 2026-12-13)

From two Discord threads the owner promised to work on: Tower Boss Rush (2026-12-07, "I will definitely try to work this out") and
the tower progressing as a group without the streamer (Admiral_Ner, 2026-12-09, "make it more seamless"). The
owner's calls are at the end.

Status: Built 2026-12-13 with the owner's defaults (all calls in the table below); not played yet. As built: section 25
of docs/tower-design.md.

## What exists today (and the traps)

- After the last clear `AllCleared` is true and `StreamFloor` sticks at 60 (6-10); from then on the tower only holds beaten bosses.
- Beaten bosses: `IsBeaten`, `BossBackIn`, `BossArea`, `CanFightAgain`; respawn 30/60/120 min (RavenNest.Combat `TowerRepeat`).
  Server `BossWon` repeat path: half coins, 50% chest, rare finds 1 in 4. `UseScroll(0)` calls back every away boss.
- Votes: `AddVote`/`UpdateVotes`/`PassVote`; one voice passes after 60 s, a majority of `ActivePlayers()` at once.
- `Join` sends a player to `fightArea` only in a Countdown. Gap: while a boss VOTE for a beaten part is open, `!tower` still sends
  people to the climb's part (the "we end up at the climb's end" complaint).
- `AfterClearRoutine` moves everyone to the town; nothing happens after that until a mod or vote calls `Climb()` (which takes
  everyone, resting players too).
- Training is never lost: town and parts pay island rate (`TowerHandler.TrainsAway`).
- Traps a rush must handle: the server refuses a clear within 30 s of the last one per session; `Update()` ends every route rally
  not on `fightArea`; rooms floors need the route opened before arrival; do not touch `IsClimb` (`TowerFloor.FollowNeeds` uses it);
  `WorldTowerCamera.Gather` uses `fight ?? PushArea`; `CallBoss` on one's own beaten part would take the one fight slot.

## A. Boss rush

- Commands: `!tower rush` (default range), `!tower rush 4` (floor 4), `!tower rush 3-1`, `!tower rush 3-1 4-10`, `!tower rush all`,
  `!tower rush stop|end`, `!tower rush skip` (mods), `!tower rush info`.
- Start: streamer/mod at once, viewers by vote like `!tower boss` (key "rush f t", group only). Stop: mods at once, viewers
  majority only (so one troll cannot end it).
- Any time over beaten bosses, mainly after completion; mid-climb the group goes back to the climb's part at the end. With the whole tower cleared it stays on the last part to train, and chat says so.
- Default range: 3-1 (`Legendary.TowerStep` 21, where Legendaries start) to the highest beaten part; 1-1 if 3-1 is not beaten.
- Order ascending; away bosses skipped (one line at the start), a sweep at the end picks up skipped ones that came back (e.g.
  after `!tower scroll`). The rush never reads a scroll itself. Nothing back: refused, naming the next boss and when.
  Pure function `TowerRush.Next(from, to, cursor, done, backIn)` in RavenNest.Combat, unit tested.
- Each boss: move the group (`MoveGroup`, route opened so arrivals land in the boss room), gather (loaded and nobody pending, 30 s
  at most), 20 s countdown (no intro on repeats), fight. Win: one rush line, a break of max(10 s, fall + 1.5 s), at least 32 s
  between wins. Loss: the normal 120 s regroup, one retry, a second loss ends the rush. A refused clear skips the boss.
- Joining: plain `!tower` from anywhere goes to the rush's current part; `!auto tower` too. Resting and own-town players stay.
- Refused during a rush: viewer `!tower boss`, `!tower climb`, `!tower all`, bosses on other parts. The panel's Challenge and a
  mod's `!tower boss` start the rush countdown now.
- Rewards: plain repeat rewards, no rush bonus. Repeat kills count for the climber achievement.
- Ends: range done, a boss held twice, stop, `!tower close` or TowerOpen off, nobody with the rush for 30 s.
- Stream: tower panel rush mode ("Boss rush - floor 4, part 7, Big Gorp", "Rush 5 / 38", gather/countdown/next lines), the group
  camera follows the rush, a gold "Boss rush complete" banner ("36 bosses in 1:24:10") via `TowerHudView.ShowRecord`.
- About 2 min a mini boss, 3 a floor boss: a 40-boss rush runs 85-100 min (said at the start).
- Server: the 30 s guard in RavenNest `TowerManager.BossWon` becomes per (session, floor) for repeats.

## B. The tower going on by itself

- Setting "Tower goes on by itself" (Settings > World, next to "Tower open to chat"), on by default; off = today exactly.
- Automatic boss call (climb's part only): objectives done, not complete, no attempt/rush/vote/cutscene, regroup over, at least
  3 players (5 for a floor boss) and half the group on the part, at least one active player (a command in 15 min). Then a
  2 minute timer (said in the existing "objectives are done" line), then the normal 60 s countdown. Not ready anymore: timer
  clears; ready again: a fresh 60 s timer, no new line.
- Retries: after a loss, 30 s after the regroup; after 2 losses in a row on a part it pauses (one line) until the part gains
  max(2, a quarter more) players, a manual `!tower boss`, or a clear.
- Automatic climb: after a clear, a town break of 3 min (5 after a floor boss, counted after the arrival fly-over), said in the
  town line; then town players go up through `Join`. Resting, own-town and knocked-out players stay. A manual climb still takes
  everyone.
- `!tower wait` / `hold`: anyone +5 min once per timer; streamer/mod hold until a manual boss/climb or `!tower wait off`.
- Votes pause the timers; rush turns them off; complete towers get no automatic boss on 6-10, only a rush hint (every 30 min).
- Sigil floors (4+): objectives are not done until the gates bring sigils, so it never fires early.

## Chat and UI texts

Drafted in full by the planner (MSG_TOWER_RUSH_*, MSG_TOWER_*_AUTO, MSG_TOWER_WAIT_*, UI_TOWER_RUSH_*, UI_TOWER_AUTO_*,
UI_SETTINGS_TOWER_AUTO(_HINT)); written into Localization.cs when built. Key lines:

- "Boss rush! {count} bosses from floor {fromfloor}, part {frompart} to floor {tofloor}, part {topart}. The group goes to each
  part in turn, and !tower takes you to the rush from anywhere."
- "Rush {index}/{count}: {boss} falls in {time} with {players} player(s). Each got {coins} coins, and the chest held {items}
  item(s). Next: {next}."
- "The objectives of floor {floor}, part {part} are done! The {kind}, {boss}, is called on its own in {minutes} min with at
  least {needed} players on the part. !tower boss calls it sooner, !tower wait holds it."
- "Everyone is in {town}, training as on their islands. Floor {floor}, part {part}, {name}, is next: everyone climbs on in
  {minutes} min (players resting by the campfire stay). !tower climb goes sooner, !tower wait holds the break."

## Implementation order

1. RavenNest.Combat `TowerRush.cs` (numbers, `DefaultFrom`, `Next`, `EstimateMinutes`) + tests; rebuild the dll into the game.
2. Server: per-(session, floor) 30 s guard for repeats in `BossWon`.
3. Game refactors: `StartCountdown(area, seconds, line)`, `MoveGroup(step, group, out target, rally)`, route opened before
   arrival, `GroupArea => fightArea ?? rush?.Area ?? PushArea`, `Join` target (countdown > rush > open boss vote > climb, fixes
   the vote-time gap), `Room`/`Idle`/`EndRally`/`UpdateAutoJoin`/`WorldTowerCamera.Gather` use the rush area.
4. `TowerManager.Rush.cs` partial (state, start/stop/skip, update, won/lost/failed hooks in `Won`, `Lost`, `PassVote`, `Close`,
   `CallBoss`, `Climb`, `RequestMove`).
5. `TowerCommand.cs`: `rush`, `wait`/`hold`, help text.
6. `TowerHudView.cs`: rush block, vote text, auto timer lines.
7. `TowerManager.Auto.cs` partial (timers, pause, wait) hooked into `SetState`, `AfterClearRoutine`, `Lost`, `Won`, `Climb`,
   `CallBoss`, `Close`.
8. Settings: `PlayerSettings.TowerAutoProgress`, `SettingsApplier` default true, `SettingsWindow` switch.
9. Localization; 10. ROBot `Tower.cs` description/usage/inputs; 11. docs + release notes.
12. Play tests with bots on the local server (DevSetStep 61, 20 bots, scroll mid-rush, two-loss end, joins from world/town/own
    part, rooms floors, wins under 32 s; feature B timers, retries, pause, break with resting players, wait as viewer and mod).

## Owner's calls (recommended default first)

| # | Call | Default |
|---|---|---|
| A1 | When a rush is allowed | any time over beaten bosses, not only after completion |
| A2 | Default range | 3-1 to the highest beaten part |
| A3 | Start/stop | mods at once, viewers by vote; viewers stop by majority only |
| A4 | Pace | 20 s countdown, 10 s break, 32 s between wins |
| A5 | Retries | one retry a boss, second loss ends it |
| A6 | Away bosses | skipped, swept at the end, no automatic scroll |
| A7 | Rewards | plain repeat rewards, no rush bonus or record yet |
| A8 | Balance | keep drop chances, log repeat kills per stream/day (about 10 Legendary rolls per 40-boss rush with 25 players) |
| A10 | `!tower rush 4` | floor 4 |
| B1 | Setting | on by default, one switch |
| B2 | Automatic boss | 2 min after objectives, 3+ players (5 floor boss), half the group on the part |
| B4 | Retries | twice, then wait for more players or a call |
| B5 | Town break | 3 min (5 after a floor boss), resting players stay |
| B6 | Nobody active | no progress (idle overnight crowds keep training) |
| B7 | `!tower wait` | viewers +5 min once per timer, mods hold |
