# Stacking timed items and auto use of scrolls (design draft, 2026-12-13)

From the owner's Discord promises: stacking potion effects with an overfill cut (2026-12-09, "maybe a 25% reduction"), Ferry
scroll stacking to 60-120 min (F4shn3k, 2026-12-05), and `auto use <item>` for players with hundreds of raid and dungeon
scrolls (Luan and others, 2026-12-09).

## Built 2026-12-13 (unplayed)

Owner's calls: cap 2 hours FOR NOW (likely raised later; it is one constant, `EffectStacking.MaxSeconds`, and every extra hour
already costs items); a weaker item over a stronger running buff is kept with a reply, and using it again within 30 s swaps to
it anyway (someone going away may want a long weaker buff); auto use open to everyone; 50 per queue; auto re-use of potions,
food AND ferry scrolls is in now; fix the bugs.

- RavenNest.Combat `EffectStacking` (Apply, UseArg/ParseUseArg, tests); server `PlayerManager.UseItem` plans the effects before
  taking the item, "weaker"/"full" outcomes keep it. The game sends "stack" with every timed use, so an older game keeps the old
  replace behavior and never shows a kept item as used. Server 9af7b5f8 + follow-up.
- Game: `TimedItemUse` (one path for !use, !ferry boost and auto use; "now lasts" wording, the swap offer), `ScrollEventStarter`
  (RaidForce, DungeonForce, the server's start events, the queue), `AutoUseManager` (states/auto-use.json, ticks every 2 s from
  `GameManager.Update`, players forgotten 10 min after leaving, round robin for scrolls, item uses are silent, scroll starts send
  one line, the "Turn off auto use" setting pauses it), the ferry boost kept in states/ferry-boost.json.
- Bugs fixed: `!ferry boost` reset a running boost; the ferry boost was lost on a restart; `ActivateDungeon` said true when
  nothing opened; the server's start events ignored "no raids"/"no dungeons"; the server's effect time left went negative;
  `FormatTime` dropped exactly 1 minute; effect replies used the minutes part only (wrong past an hour).
- Bots: `!auto use ...` forwards the words (the game parses them); `!raid start 50` / `!dungeon start 50` queue.
- Not done: play testing; release notes and the wiki; the server deploy (deploy the server before the game).


## Today

- Timed items (all seeded in RavenNest `GameData.Entities.cs`, `EnsureItemEffects`): Ferry Scroll (`IncreasedFerrySpeed`, 900 s,
  5x), the stat potions (120 s, +20%), Great potions (600 s, +40%), Regen Potion (`HealOverTime`, 15 s), food (heal plus one or
  two buffs, 60-600 s; Red Wine also a `ReducedHitChance` debuff; Kraken/Sea Serpent +12/14% exp).
- Exp Multiplier Scroll is a separate system that already stacks (+1x and 5 min per scroll up to 100x). Left alone.
- Personal buffs: server `PlayerManager.UseItem` -> `CreateCharacterEffect` replaces the effect of the same type (timer back to
  full, amount overwritten, so a weaker item downgrades a stronger buff). Saved to the DB, counted down by
  `GameProcessor.UpdateActiveStatusEffects`, resent on join. So personal buffs already survive restarts.
- Ferry boost (one for the whole stream): kept by the game (`FerryController.ApplyFerryBoost`), refused while running
  (`UseItem.cs` 180-188).
- Bugs found:
  - `!ferry boost` (`UseFerryBoostScroll.cs`) skips that check: it takes the scroll and resets the boost to 15 min.
  - The ferry boost is lost on a game restart (no `IncreasedFerrySpeed` case in `PlayerController.UpdateEffect`, nothing in
    `GameCache`).
  - `GameProcessor.UpdateActiveStatusEffects` line 392 sets `TimeLeft = utcNow - ExpiresUtc` (negative); should be
    `ExpiresUtc - utcNow`.
  - `DungeonManager.ActivateDungeon` returns true when `Events.TryStart` fails (line 504): a scroll can be taken with no dungeon
    and no refund.
  - Server-sent start events ignore `DisableRaids` / `DisableDungeons`.
  - `Utility.FormatTime` drops the minutes when they are exactly 1 ("1h 1m" shows "1h").
- Raid/dungeon scrolls: `RaidForce` / `DungeonForce` refuse when raids/dungeons are off, a scroll is mid-use, one runs, a raid war
  or another event is on. The server takes the scroll in `GameManager.UseScroll` (backpack then stash); the game refunds a failed
  start. Every end goes through `GameEventManager.End(IEvent)`.
- `!auto use` is half built and broken: the game's `AutoUse` handlers are empty Patreon-gated stubs, and both bots
  (`ROBot.Core/Chat/Commands/Auto.cs`, `RavenBot.Core.Ravenfall/Commands/AutoCommandProcessor.cs`) drop the item name and send
  only a number. `!auto raid N` already means auto JOIN N raids, so wording must not clash.

## 1. Stacking timed effects

- One pure function in RavenNest.Combat (`EffectStacking.cs`) so server and game agree: `Overfill = 0.75`, `MaxSeconds = 7200`.
- Stacks: every `Increased*` and `AttackAttribute*` buff, `IncreasedFerrySpeed`, and a `Reduced*` debuff from the same item.
  Not: instant `Heal`, `Damage`, `TeleportToIsland`; `HealOverTime` keeps its refresh (its tick math uses Duration).
- `Apply(remaining, duration, curAmount, newAmount, cap)`:
  - Fresh: `TimeLeft = duration`.
  - Extended (same amount): `TimeLeft = remaining + 0.75 * duration`.
  - Full (over the cap): refused, item KEPT.
  - Upgraded (stronger): replaces at its own full duration (as today).
  - Weaker: the timed part is skipped; food still heals and is used; refused and kept if nothing applies.
- Numbers: ferry 15 min then +11m 15s per scroll (5 scrolls = 60 min, 10 = 1h 56m, the 11th refused); Great potion +7.5 min,
  potion +90 s. Stacking costs 33% more items than re-drinking, so no crowd-wide edge.
- Server: `CreateCharacterEffect` runs `Apply` and sets TimeLeft/Duration/ExpiresUtc; `UseItem` works out the effects BEFORE
  removing the item and returns `Outcome = "full" | "weaker"` without taking it (Outcome is already a string, no model change).
  Ferry: the game sends its boost seconds left as the use argument; the server clamps and runs the same `Apply`.
- Game: drop the ferry refusal, send the ferry argument, handle the outcomes, "now lasts" replies; one shared
  `FerryBoostUse.UseAsync` for `!use ferry scroll` and `!ferry boost`; `FerryController` uses `TimeLeft` and gets
  `RestoreFerryBoost`; `GameCache.RestorableGameState` gets `FerryBoostSecondsLeft`/`FerryBoostAmount` (also copied in
  `SetState`, which today keeps only Created and Players).
- Texts: "Ferry boost extended. It now lasts {boostTime}.", "The ferry boost is close to its {cap} limit ({boostTime} left), so
  your Ferry Scroll was kept.", "{effectType} +{effectPercent}% now lasts {timeLeft}.", "{effectType} is close to its {cap} limit
  ({timeLeft} left), so your {itemName} was kept.", "Your {effectType} +{activePercent}% is stronger and has {timeLeft} left, so
  your {itemName} was kept." Fix the Ferry Scroll description ("cannot be stacked").
- Deploy the server first (an old game with the new server just shows longer times).
- Tests: `RavenNest.Combat.Tests/EffectStackingTests.cs`, server UseItem tests, a GameCache round trip.

## 2. `!auto use` (a scroll queue)

- `!auto use raid scroll 50`, `!auto use dungeon scroll all` (also `!raid start 50`, `!dungeon start 50`), `!auto use status`,
  `!auto use stop`, `!auto use raid stop`; streamer/mods `!auto use clear`.
- One entry per player and kind, a limit of 50 (`all` = 50). Nothing set aside: each start goes through the server's
  `use-scroll`, one scroll at a time.
- The next scroll is used in the first Update where every `RaidForce` check passes and the 60 s event cooldown is over; manual
  starts skip the cooldown so they always come first. Round robin across players and kinds after each use, so one player with
  300 scrolls cannot shut others out.
- Stops: out of scrolls (server answer, stash included), limit reached, the player leaves, raids/dungeons or the new "Allow auto
  scroll use" setting turned off, a streamer/mod `!raid stop`/`!dungeon stop` on a queued one (clears that kind, one line), two
  errors in a row. A failed start is refunded and does not count.
- Game: pull the start logic into `ScrollEventStarter.TryStartRaidAsync` / dungeon version (used by the bot handlers, the queue and
  `PlayerStart*EventHandler`, which fixes the ignored settings); fix `ActivateDungeon`; new plain C# `AutoUseQueue` (EditMode
  tested) driven by `AutoUseManager` from `GameManager.Update`; an `Ended` event on `GameEventManager.End`; rewrite the `AutoUse`
  handlers as `ChatBotCommandHandler<string>` (old bots' numbers still parse); save the queue in `RestorableGameState`;
  `PlayerSettings.DisableAutoScrolls` with a switch next to "No raids" / "No dungeons".
- Bots (both): `AutoUseAsync(User, string query)` forwarding the whole text; `start <number>` on `Raid.cs`/`Dungeon.cs`; help
  texts; the mock connection.
- Texts: "Auto use on: up to {count} {itemName}, one at a time when nothing else is running. Type !auto use stop to end it.",
  "Auto use: {itemName} {used} of {total} used.", "Auto use done: {used} {itemName} used.", "Auto use stopped: no {itemName} left
  ({used} used).", "Auto use: {itemName}, {used} of {total} used, number {place} in line.", "The streamer has turned off auto use
  of scrolls.", "{player} stopped the raid, so queued raid scrolls were cleared.", "Auto use works with Raid Scrolls and Dungeon
  Scrolls." One owner reply per start plus the normal raid announcement.
- Auto join players pay coins for every raid in a long run; `!auto limit` caps that.
- Not in v1: auto re-use of timed items (the ferry never, it would keep 5x running all the time; potions/food "re-drink when it
  runs out" in v2 on the same manager).

## Order

RavenNest.Combat `EffectStacking` + tests -> server `UseItem` + deploy -> game release with stacking and the shared starter ->
`AutoUseQueue` and handlers -> both bots.

## Owner's calls (default first)

| # | Call | Default |
|---|---|---|
| 1 | Overfill share | 75% of the duration |
| 2 | Cap | 2 hours for every effect (or about 1 hour for potions/food) |
| 3 | At the cap | refuse and keep the item |
| 4 | Weaker item on a stronger buff | skip and keep the item (today it downgrades) |
| 5 | Ferry timer | in the game, sent as the use argument, saved in GameCache |
| 6 | Patreon-only auto use | open to everyone |
| 7 | Most per queue | 50 |
| 8 | Gap between auto starts | the 60 s event cooldown, manual starts first |
| 9 | Wording | `!auto use <scroll> N` plus `!raid start N` / `!dungeon start N`, no `!queue` |
| 10 | Keep the queue across restarts | yes |
| 11 | Stop when the owner is idle | no, only when they leave |
| 12 | Streamer control | "Allow auto scroll use" switch (on), stopping a queued raid clears that kind |
| 13 | Auto re-use of timed items | later, potions and food only, never the ferry |
