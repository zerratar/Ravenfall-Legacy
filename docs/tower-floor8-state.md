# Floor 8, the Sunken Fleet: state

Built 2026-12-26. Themes and choices are in `docs/tower-floors-8-9-design.md`; the rules (parts, monsters, bosses, quests,
items) are in RavenNest (`Tower.cs`, `QuestChains.cs`, `ItemManager`).

## Scenes

| Scene | Parts | Kind |
|---|---|---|
| Tower_ShipGraveyard | 8-1, 8-6 | open |
| Tower_KelpForest | 8-2, 8-7 | open |
| Tower_SmugglersCave | 8-3, 8-8 | rooms |
| Tower_SunkenPort | 8-4, 8-9 | open |
| Tower_Flagship | 8-5 | rooms |
| Tower_Maelstrom | 8-10 | open, Captain Fathom |
| Tower_Saltlantern | town | Maren, Haddock, Bess and Pearl |

## Rebuilding a place

Everything is modelled by scripts in `tools/tower/blender/sea`; nothing on the floor comes from a pack except the people
and some monsters.

1. `blender --background --python tools/tower/blender/sea/sea.py -- <project> <Place>`
2. The place's name in `%TEMP%/tower-sea-key.txt`, then `tools/tower/tower-sea-build.cs`. It saves only at `problems 0`.
3. Saltlantern only: `tools/tower/tower-saltlantern-people.cs`.
4. The place's name in `%TEMP%/tower-sea-ducks.txt`, then `tools/tower/tower-sea-ducks.cs` (the hidden duck).

Hand edits made in Ravenfall > Tower Places come back by themselves after a rebuild.

## Captain Fathom's arms

`TowerBoss.Arms` (3) and `ArmsCatch` in the rules. `TowerBossArms` picks the lines, warns with red strips on the ground and
hits whoever still stands in one; `TowerBossArm` bends the straight arm mesh of `KrakenArm.py` every frame: up out of the
sand, back, down, and home again. The mesh and its material sit on the Maelstrom's `TowerSea`. In a scene without them the
strips still warn and hit.

## Numbers

From the simulator (`RavenNest.CombatSimulator tower crowd 40 <step>`), wins for five players at the part's level: mini
bosses 57 to 93%, Fathom 95%. In play, 30 characters of level 800 to 1373 beat Fathom in 4:48.
