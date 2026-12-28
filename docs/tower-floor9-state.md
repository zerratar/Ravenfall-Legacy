# Floor 9, the Everlasting Noon: state

Built 2026-12-28. Themes and choices are in `docs/tower-floors-8-9-design.md`; the rules (parts, monsters, bosses, quests,
items) are in RavenNest (`Tower.cs`, `QuestChains.cs`, `ItemManager`).

## Scenes

| Scene | Parts | Kind |
|---|---|---|
| Tower_SunSteps | 9-1, 9-6 | open |
| Tower_Vineyards | 9-2, 9-7 | open |
| Tower_Baths | 9-3, 9-8 | rooms |
| Tower_Forum | 9-4, 9-9 | open |
| Tower_Senate | 9-5 | rooms |
| Tower_Colosseum | 9-10 | open, Emperor Solarius |
| Tower_Longnoon | town | Titus, Nona, Lucilla and Vesper |

## Rebuilding a place

Everything the floor is made of is modelled by scripts in `tools/tower/blender/noon`. Only the people and most of the
monsters are a pack's (Ancient Empire), dressed up with parts of our own.

1. `blender --background --python tools/tower/blender/noon/noon.py -- <project> <Place>`
2. The place's name in `%TEMP%/tower-noon-key.txt`, then `tools/tower/tower-noon-build.cs`. It saves only at `problems 0`.
3. Longnoon only: `tools/tower/tower-longnoon-people.cs`.
4. The place's name in `%TEMP%/tower-noon-ducks.txt`, then `tools/tower/tower-noon-ducks.cs` (the hidden duck).

Hand edits made in Ravenfall > Tower Places come back by themselves after a rebuild.

## The monsters

`Monsters.py` makes the sour grapes and what everybody else wears (snakes, scrolls, the tax book, the crown and the staff).
`tower-monsters.cs` with `noon-` in `%TEMP%/tower-monsters-only.txt` makes the nine that are pack people, bare; then
`tower-noon-monsters.cs` dresses them and makes the grapes, the calf and the bunny. Always in that order, and rebuild the six
fight places afterwards only if a monster is new.

## Emperor Solarius' sun

`TowerBoss.Shades` (6) and `ShadeMissed` (0.3) in the rules. `TowerBossShades` opens the shades, sends the group running
(`PlayerController.TakeShelter`) and burns whoever is still in the light when the sun lands; the one who holds him is spared.
`TowerNoon` lets the floor's own sun drop on its chains and pulls it up again. When he is beaten it sets, and the Colosseum
and Longnoon have their first evening in a thousand years.

## Looks

- Gold let into the floor is worn (no shine): polished, it flared under the high sun and hid the fight.
- Steam in the Baths is particles and is off in potato mode.
