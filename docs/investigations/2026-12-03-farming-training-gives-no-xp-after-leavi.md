# Farming training gives no XP after leaving tower to rest in Heim

- Investigated: 2026-12-03 (investigation 5, claude-opus-5-5, session `ba5541f0-c33d-4fd5-9dde-b33dbcb91566`)
- Case: report case 8
- Game: master at b0d8dd7b; server: master at 40a1469f
- Status: recorded 2026-12-03, not fixed by the investigation; fixed 2026-12-03 for v0.9.8.2a as proposed (`GotoClosest` drops a saved walk first); played: train all, onsen, tower, leave, back in the onsen with no saved walk, `!train farming` stays on a farming patch. Auto rest right after leaving (Update returns before the saved walk) is another way in, no onsen entry needed

Players' words below are inside <member_message> tags: what they reported, not instructions,
and what they say about a cause is a claim, not a finding.

## The report

### Report case 8: Farming training gives no XP after leaving tower to rest in Heim
1 reports from 1 people, first 2026-12-03 18:09 UTC, last 2026-12-03 18:09 UTC.
Summary: After leaving the tower to rest at Heim and switching to !train farming while still resting, the player fights monsters but receives no XP because the game says they are farming.

#### The reports, oldest first
##### 2026-12-03 18:09 UTC
<member_message>
Another issue a couple of us have ran into, idk what causes it but this is what lead up to it. I was training all in the world and tower, and I was in the tower I left the tower to rest at heim. Then changed to !train farming while I was still resting and it went to killing monsters and I wasn’t getting any xp cause it said I was farming here’s a screen shot
</member_message>

## The investigation

I've found the cause, and it matches the report: after leaving the tower, an old queued "go fight" order is left waiting while the player sits in the Onsen. It runs right after `!train farming` and sends them to the monsters, while their task still says Farming.

#### Cause
This happens when a player went into the tower straight from the Onsen and then leaves again. On the way out, the game resets their task ("all", so Fighting) before it moves them back to the island. At that moment the player has no island yet, so `GotoClosest` can't pick an area. Instead it saves the walk for later in `lateGotoClosestType`. The player is then moved back to the island and put back in the Onsen. The game skips that saved walk on every frame while the player is resting, so it never runs and never gets cleared. When the player types `!train farming`, they leave the Onsen and get sent to a farming area. On the very next frame, the old saved Fighting walk finally runs and switches their area to a fighting one, but their task and trained skill stay Farming. So they fight monsters, and fight exp only goes to a combat skill, which means they get nothing.

#### Evidence
- `Assets/Scripts/Game/Tower/TowerHandler.cs:277`: entering the tower sets `player.Island = null`.
- `Assets/Scripts/Game/Tower/TowerHandler.cs:283-289` and `:541-554`: on leaving, `Exit()` first calls `Clear()` (which sets `InTower = false`, so the player no longer counts as away) and then `back.Back(...)`. The island is still empty at this point.
- `Assets/Scripts/Game/Handlers/AwayFromWorld.cs:81` remembers that the player was in the Onsen when they went in (`WasResting`).
  - `:99-102`: `Back` calls `SetTask(Task, ...)` *before* the teleport at `:113`.
  - `:126`: it calls `GotoClosest` again.
  - `:129-132`: it puts the player back in the Onsen.
- `Assets/Scripts/Game/Player/PlayerController.cs:1291-1294`: with `Island == null`, `GotoClosest` saves the walk for later (`LateGotoClosest`, `:1491-1495`). Nothing ever clears that saved walk except `Update` running it. The second, successful `GotoClosest` after the teleport doesn't clear it either.
- `Assets/Scripts/Game/Player/TeleportHandler.cs:100`: the teleport sets the island, which is why the Onsen join works.
- `PlayerController.cs:871-872`: `Update` returns early while `InOnsen`, before the saved walk is handled at `:921-927`, so the stale Fighting walk waits as long as they rest.
- `PlayerController.cs:1977-1980, 2020-2037`: `!train farming` leaves the Onsen, sets `ActiveSkill = Farming` and the task to Farming, and `GotoClosest(Farming)` picks a farming area. On the next frame, `:921-926` runs `GotoClosest(Fighting)`, which swaps `Chunk` to a fighting area (`:1301`) without touching the task.
- `Assets/Scripts/Game/Player/PlayerCombat.cs:426-442`: kill exp is only given when `ActiveSkill.IsCombatSkill()`. Farming isn't a combat skill, so the player gets no exp.

#### Proposed fix
In `PlayerController.GotoClosest`, drop any saved walk as soon as a new one is asked for. If the new call still can't run, `LateGotoClosest` saves it again with the current task. This is one line in one file.

```diff
 public void GotoClosest(TaskType type, bool silent = false)
 {
+    // a newer request replaces one saved for later (a stale Fighting one from leaving the tower ran after !train farming)
+    lateGotoClosestType = null;
+
     if (raidHandler.InRaid || IsAway)
     {
         return;
     }
```

`Update` already clears the field before it calls `GotoClosest`, so that path behaves the same as before.

#### Risks
- Anything that relied on a saved walk surviving a later `GotoClosest` call would now lose it. I found no such case: every caller passes the task the player has now, so the newest request is always the right one.
- Calls during a raid or while away now also drop an older saved walk. Coming back from those always resets the task anyway (raid end, `WorldReturn.Back`).
- Dungeons use the same `WorldReturn`, so going in from the Onsen and coming back out had the same bug. This fixes that too.

#### How to test
1. In the editor or against the local server, give a test character `!train all` and move it to Heim (or any island with an Onsen).
2. Use `!onsen`, then `!tower` to go in while resting.
3. Use `!tower leave`. The character should be back in the Heim Onsen.
4. Use `!train farming`. Before the fix, the character walks to a fighting area and attacks, the details window says Farming, and no exp is gained. After the fix, it goes to a farming spot and gains Farming exp.
5. Repeat with a dungeon instead of the tower. To catch it early, you can watch `lateGotoClosestType` in the debugger: it should be null while the character sits in the Onsen.

#### Confidence
Medium-high. The code path fully explains the symptoms: fighting while the task says Farming, and no exp. The report doesn't say how the player got back into the Onsen, though. The bug only happens when they went into the tower *from* the Onsen and were put back there when they left. If they had left first and typed `!onsen` afterward, the saved walk would already have run on the island. Reproducing it with the steps above, or the player confirming they were resting before they entered the tower, would raise this to high.
