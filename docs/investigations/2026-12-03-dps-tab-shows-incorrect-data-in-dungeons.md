# DPS tab shows incorrect data in dungeons

- Investigated: 2026-12-03 (investigation 2, claude-opus-5-5, session `d7866366-a4d5-41fa-9355-350d9eee1078`)
- Case: report case 5
- Game: master at b0d8dd7b; server: master at 40a1469f
- Status: recorded 2026-12-03, not fixed by the investigation; fixed 2026-12-03 for v0.9.8.2a: `TowerManager.CameraInTower` no longer counts a gate's floor (`IsGateFloor`), which fixes the meters window and the other four users of the check (the tower panel's quest list stood over the gate's panel too); played: at a gate the window shows the dungeon meter with the gate's players, in the tower the tower's

Players' words below are inside <member_message> tags: what they reported, not instructions,
and what they say about a cause is a claim, not a finding.

## The report

### Report case 5: DPS tab shows incorrect data in dungeons
2 reports from 1 people, first 2026-12-03 04:30 UTC, last 2026-12-03 04:36 UTC.
Summary: The DPS tab appears to malfunction or show wrong numbers while in dungeons.

#### The reports, oldest first
##### 2026-12-03 04:30 UTC
<member_message>
i think the dps tab is bugged in dungeons
</member_message>
##### 2026-12-03 04:36 UTC
<member_message>
it also still shows everyone when in dungeons now just the ones inside the dungeon
</member_message>

## The investigation

I traced the report to the window's choice of which fight's meter to show (`DungeonMetersWindow.Choose`). The dungeon meter itself only counts players who are in the dungeon. The trouble is that since v0.9.8 a dungeon is a gate, and the window mistakes a gate for the tower.

#### Cause
A v0.9.8 gate loads a tower floor's layout as a place of its own, 1,500 m east of the tower. Its floor is still a `TowerFloor`, so it joins `TowerFloor.All`, the list the camera checks to decide whether it is "in the tower."

So while the camera watches a gate, `TowerManager.CameraInTower` is true and the window takes its tower branch. That branch never shows the dungeon meter. A gate is not one of the tower's areas, so `CameraArea` is null there. The result:

- **Within a minute of a tower boss fight ending:** the window shows that fight's result (title, VICTORY line and the boss fighters) for its 60-second linger. That matches "shows everyone, not just the ones inside the dungeon."
- **Otherwise:** the window stays hidden for the whole gate, even though the dungeon meter is being filled correctly. That matches "the DPS tab is bugged in dungeons."

Old dungeons, which are not tower floors, still work.

#### Evidence
- `Assets/Scripts/UI/Toolkit/DungeonMetersWindow.cs:334-350` - `Choose()`: if `tower.CameraInTower`, it returns the tower fight's meter (when that is live and either over or on the camera's area), or the part's own meter, or null. The dungeon meter (line 349) is only reached when the camera is not at any tower place.
- `Assets/Scripts/Game/Tower/TowerManager.Gates.cs:16-20, 102-179` - gate places are tower layout scenes moved by `GateOffsets` (1,500 / 3,000 m east), and their `TowerFloor` is taken from the scene.
- `Assets/Scripts/Game/Tower/TowerFloor.cs:57-60` - every enabled `TowerFloor` adds itself to `TowerFloor.All`, gate floors included.
- `Assets/Scripts/Game/Tower/TowerManager.cs:200-214, 542-549` - `PlaceNear` and `CameraInTower` look through all of `TowerFloor.All`, so a camera at a gate counts as "in the tower."
- `Assets/Scripts/Game/Tower/TowerManager.cs:444-449, 522-529` - `CameraArea` comes from `AreaOf`, which only knows the tower's own areas. At a gate it is null, so the fight branch at window line 344 only passes for a finished fight, and the part-meter branch at line 345 never passes.
- `Assets/Scripts/Dungeon/GateRun.cs:18-19` - says it outright: "the tower's areas never see it."
- `Assets/Scripts/Game/Player/PlayerCombat.cs:288, 344, 369` and `PlayerController.cs:3061` - the dungeon meter only takes players with `dungeonHandler.InDungeon`. The meter's data is right; the window shows the wrong meter.
- `Assets/Scripts/Dungeon/DungeonManager.cs:1371` - `CombatMeter.Dungeon.Begin()` runs for gates, so the right data exists and is just never shown.

#### Proposed fix
One file: `DungeonMetersWindow.cs`, in `Choose()`. Only take the tower branch when the camera is on one of the tower's own areas or in its town, not at a gate place:

```diff
             var tower = TowerManager.Instance;
-            if (tower && tower.CameraInTower)
+            // a gate is a tower layout of its own, but its fight is the dungeon's: only the tower's own places count here
+            var area = tower ? tower.CameraArea : null;
+            if (tower && (area != null || tower.CameraTown))
             {
                 // never over a cutscene (a guardian's intro, its fall)
                 if (TowerCutscene.Playing) return null;
-                var area = tower.CameraArea;
                 var fight = CombatMeter.Tower;
```

At a gate the window then falls through to `CombatMeter.Dungeon`, as it did for the old dungeon. The extra camera checks run on the half-second refresh, not every frame.

#### Risks
- A finished tower fight's result no longer follows the camera into a gate. That is the intended outcome.
- If a gate were ever placed within reach of the tower town, the town check would win again. The gate offsets are 1,500 m and more, so that should not happen.
- Other code uses `CameraInTower` the same way and probably also treats a gate as the tower: `MusicManager.cs:243`, `TopColumnFit.cs:100`, `TowerHudView.cs:821` and `WorldTowerCamera.cs:283`. This fix leaves them alone. They may deserve a look, but they are not part of this report.
- Breaks also load gate places (`RaidManager.cs:273`). Raids have no meter, so this change does not affect them.

#### How to test
1. In the editor, against the local server, start a gate (the dungeon test hooks, or wait for one) and join a few players. With the camera on the gate, the meters window should open, title the run as the dungeon, show the gate's progress line, and list only the joined players.
2. Win or lose a tower mini boss or floor boss fight. Within a minute, start a gate and move the camera there. Before the fix you should see the tower fight's result with the tower players; after it, the gate's meter.
3. Check that the tower still works: during a tower boss fight, with the camera on its part, the window shows the fight. In the town after the fight, the result still lingers. The tower panel's Meters button still opens a part's own meter.

#### Confidence
Medium-high. The code path is clear: gate floors count as "in the tower," and the window only shows the dungeon meter outside it. But the reports are short, and I could not watch a stream to confirm which of the two failures the player saw. Reproducing step 2 in the editor before the fix would raise this to high.
