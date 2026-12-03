# Win-a-break quest entry not removed after completing raids

- Investigated: 2026-12-03 (investigation 3, claude-opus-5-5, session `8c5919f0-2230-4be7-a2e5-41c53da32caa`)
- Case: report case 4
- Game: master at b0d8dd7b; server: master at 40a1469f
- Status: recorded 2026-12-03, not fixed by the investigation; fixed 2026-12-03 for v0.9.8.2a as proposed, breaks counting as raids only; played on the local server: a break moved the weekly "Win a break" 0/5 to 1/5, a gate did not

Players' words below are inside <member_message> tags: what they reported, not instructions,
and what they say about a cause is a claim, not a finding.

## The report

### Report case 4: Win-a-break quest entry not removed after completing raids
1 reports from 1 people, first 2026-12-03 01:20 UTC, last 2026-12-03 01:20 UTC.
Summary: After completing several raids, the "win a break" entry is not being removed from quests.

#### The reports, oldest first
##### 2026-12-03 01:20 UTC
<member_message>
Done a few raids now, its not removing the "win a break" from quests.
</member_message>

## The investigation

I found the cause: when a raid is a break, the server counts the win as a cleared dungeon, never as a raid. So "Win a break" quests can't finish while breaks are on. The server and the game both need a small change.

#### Cause
Since v0.9.8, a raid is a "break" whenever the streamer has breaks turned on. When a break is won, the game pays it the same way as a cleared gate: it calls the server's gate endpoint, not the raid rewards endpoint. On the server, the gate path pays through the dungeon rewards code, and that code reports `DungeonCleared`. The quests' "raid" objective (shown to players as "Win a break") only moves forward when `QuestTracker.RaidWon` is called. Only the raid rewards endpoint calls it, and the game now uses that endpoint only for a classic raid boss. A classic boss only appears when breaks are off or a break could not spawn. So each won break counts toward dungeon quests instead.

The same applies to everything else that listens to the raid objective: daily and weekly raid quests, stream and streamer quests, village story steps that ask for a won break (Shipwright step 6, Ballad step 2), and raid achievements.

#### Evidence
- `Assets/Scripts/Game/Managers/RaidManager.cs:207-209`: when breaks are on, a raid opens as a break. The classic boss at `:286-288` is only the fallback.
- `Assets/Scripts/Game/Managers/RaidManager.cs:611-616`: a won break calls `Dungeons.RewardGateAsync(...)` and returns. `RewardPlayersAsync`, which calls `GetRaidRewardsAsync`, only runs for classic raids (`:618`, `:645`).
- `Assets/Scripts/Dungeon/DungeonManager.cs:1015`: `RewardGateAsync` calls `RavenNest.Tower.GateClearedAsync(rank, step, red, extra, ids)`. Nothing in that call says it was a break.
- `RavenNest/src/RavenNest.Blazor/Controllers/TowerController.cs:135-141`: the route `gate/{rank}/{step}/{red}/{extra}` has no break/raid flag.
- `RavenNest/src/RavenNest.BusinessLogic/Game/Managers/TowerManager.cs:792`: `GateCleared` pays through `gameManager.GetDungeonRewardsAsync(...)`.
- `RavenNest/src/RavenNest.BusinessLogic/Game/Managers/GameManager.cs:441`: `GetDungeonRewardsAsync` calls `QuestTracker.DungeonCleared(...)`.
- `RavenNest/src/RavenNest.BusinessLogic/Game/Managers/GameManager.cs:784`: `QuestTracker.RaidWon(...)` is only called in `GetRaidRewardsAsync`, which breaks never reach.
- `RavenNest/src/RavenNest.BusinessLogic/Game/Managers/QuestManager.cs:72-73, 183, 247, 265`: `RaidWon` drives the `"raid"` objective, which the daily "raid" and "weekly_raid" quests use. `GameTexts.cs:34` labels it "Win a break".

#### Proposed fix
Tell the server that the gate being paid is a break, and have it report a raid win for it instead of a dungeon clear.

Server (`RavenNest`):
1. In `GameManager.GetDungeonRewardsAsync`, add an optional `bool asRaid = false`. At line 441, call `QuestTracker.RaidWon(list)` when it is true and `QuestTracker.DungeonCleared(list)` otherwise.
2. In `TowerManager.GateCleared`, add `bool isBreak = false` and pass it through at line 792.
3. In `TowerController`, keep the old `gate/...` route so live v0.9.8 games keep working. Add a route next to it:
```csharp
[ApiExplorerSettings(IgnoreApi = true)]
[HttpPost("break/{rank}/{step}/{red}")]
public EventItemReward[] BreakWon(int rank, int step, bool red, Many<Guid> characterIds)
{
    var token = GetSessionToken();
    AssertSessionTokenValidity(token);
    return tower.GateCleared(token, rank, step, red, 0, characterIds?.Values, isBreak: true);
}
```

Game (`Ravenfall Legacy`):
4. In `TowerApi.cs`, add `BreakWonAsync(rank, step, red, ids)`, built like `GateClearedAsync` (line 98) but with `Identifier("break")` and no `extra`.
5. In `DungeonManager.RewardGateAsync`, add a `bool isBreak = false` parameter. Use it to call `BreakWonAsync` instead of `GateClearedAsync`, and pass it through the retry enqueues at lines 1011 and 1019.
6. In `RaidManager.cs:614`, pass `isBreak: true`.

With this, a break counts as a raid only, not as a dungeon too. I think that is the intended rule, since the quest calls it "Win a break". If you want breaks to count for both, call both trackers instead.

#### Risks
- Players who did dungeon quests with breaks will stop getting dungeon credit from breaks. That is a behavior change they may notice.
- Live v0.9.8.x games keep the old route, so their breaks still count as dungeons until the game update reaches streamers. The server change alone fixes nothing. The server can't tell a break from a gate today, because a break sends `extra = 0` and so can a plain gate.
- The 5-second throttles (`lastGate` and `lastDungeonReward`) still apply to breaks. A break and a gate finishing within 5 seconds on the same stream would still drop the second payout, as they do now.
- Stream and streamer quests and village stories (`GroupProgress` with "raid") start counting breaks. That is the intended result, but any open "raid" stream goals will start finishing.
- Under your release rules, this goes to master for the next version and needs a RavenNest deploy alongside it.

#### How to test
1. Run the local RavenNest with the change and turn on Ravenfall > Use Local RavenNest Server.
2. In play mode with breaks on, give a test character a daily or weekly "Win a break" quest (or reroll until one comes up). Note the progress, and also any open dungeon quest.
3. Start a raid (it opens as a break), win it with the character over 20% participation, and check:
   - the "Win a break" quest moves forward by 1;
   - a dungeon quest does not move;
   - the Unity console shows "Gate cleared: ..." and the server log shows no errors.
4. Clear a real gate (`!dungeon`) and check that it still counts for the dungeon quest, not the raid quest.
5. Turn breaks off, win a classic raid, and check it still counts as a raid through `GetRaidRewardsAsync`.

#### Confidence
High. The path is direct and I followed it end to end in the code: break win → `RewardGateAsync` → `/tower/gate` → `GetDungeonRewardsAsync` → `DungeonCleared`. Nothing on that path calls `RaidWon`. Two things would raise it further: the reporter's dungeon quest moving after their breaks, or their stream's session log showing "Gate cleared" lines at the times they won the breaks.

## Follow-up: auto join (2026-12-03, evening)

A player (Antol) wrote later that day that the problem might be auto join: a break they joined by hand gave 1 progress
on the quest. Checked in the code; auto join is not the cause:

- `RaidManager.AutoJoinPlayers` puts each auto joiner in with the same `Join(player)` as `!raid`, at the start, so
  they have the full participation time; the reward list (`RewardItemDrops`, 20% participation or more) treats both
  the same.
- On the server, `QuestTracker.RaidWon` / `ReportGroup` credit every character the game sends; nothing there knows
  how a character joined.
- On live v0.9.8.1a no won break reaches `RaidWon` at all (the cause above). A "Win a break" step on live can only
  come from a classic raid: the boss when breaks are off on that stream, or when no break could come out ("Break: no
  monsters could come out, a classic raid instead."). That raid is the likely source of the progress they saw.

The v0.9.8.2a fix counts a won break for auto joiners and hand joiners alike.
