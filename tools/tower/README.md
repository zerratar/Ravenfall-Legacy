# Tower scene builders

Editor scripts that build the tower's floor layouts and towns (docs/tower-design.md). Run one with the Unity CLI while
MainWorld is the active scene and the editor is not in play mode (the floors copy MainWorld's enemies as templates and
the towns copy an island NPC):

```
unity command eval_file "<full path>\tools\tower\tower-glacier-build.cs"
```

Each writes its log to `%TEMP%/<name>.txt` (the eval call itself times out after 5 s while the build keeps going).

| Script | Scene | Band |
|---|---|---|
| tower-overgrown-build.cs | Tower_Overgrown (floors 1, 2, 5, 6) | 1 |
| tower-marsh-build.cs | Tower_Marsh (3, 8) | 1 |
| tower-crypt-build.cs | Tower_Crypt (4, 7, 9, 10) | 1 |
| tower-mossgate-build.cs | Tower_Mossgate (town, its resting place and work places) | 1 |
| tower-glacier-build.cs | Tower_Glacier (11, 12, 15, 16, 19) | 2 |
| make-vault.py -> tower-frostvault-build.cs | Tower_FrostVault (13, 14, 17, 18, 20), generated from the crypt's builder | 2 |
| tower-rimeholt-build.cs | Tower_Rimeholt (town, its resting place and work places) | 2 |
| tower-greathall-build.cs | Tower_GreatHall: the first floor of rooms (docs/tower-design.md section 22), not in the climb yet; its wall stubs and rune circle from blender/tower_great_hall.py | 4 (v0.9.8) |
| tower-citadel-build.cs | The citadel kit: Tower_Dungeons, Tower_Ossuary, Tower_Ramparts, Tower_Bailey and Tower_ThroneRoom (the layout's key in `%TEMP%/tower-citadel-layout.txt`). A layout is a table of rooms in route order (rectangle on a 5 m grid, kind of dressing, monster spots, indoors or open to the sky); walls, cut-away stubs, gates, zones, dressing by room kind and the walkable ground come from it. A new layout is a new table. Also writes `%TEMP%/tower-citadel-shots.txt` for tower-capture2.cs | 4 (v0.9.8) |
| tower-lingerwick-build.cs | Tower_Lingerwick (floor 4's town, the ghost quarter: flat cobbles inside walls, its walkable ground a slab blocked by boxes as the kit's rooms) | 4 (v0.9.8) |
| tower-forge-build.cs | The forge kit, on the citadel kit's method with the dwarven set of the Dungeon Realms pack: Tower_Mines, Tower_Foundry and Tower_RuneVault (the layout's key in `%TEMP%/tower-forge-layout.txt`). A room may be several rectangles (its main one and more, no wall between them): tunnels with branches and dead ends, a hall with an alcove. Its monster templates are one list near the end (docs/tower-floor5-handoff.md) | 5 (v0.9.8) |
| tower-forge-open-build.cs | The forge's open places: Tower_AshRoad, Tower_SlagPits and Tower_Crucible (the key in `%TEMP%/tower-forge-open-layout.txt`). Land (discs and strips that may climb) and bridges from a short table, on a terrain in a lake of lava inside a crater; its own lava texture and material; nothing walkable below the lava (a NavMeshModifierVolume). The same template list | 5 (v0.9.8) |
| tower-keep-build.cs | The keep kit: floor 6's places of rooms, Tower_Dojo and Tower_Pagoda (the key in `%TEMP%/tower-keep-layout.txt`), on the forge kit's method with the Samurai Empire pack: plank floors and a court of raked gravel as squares with the pack's own materials, two of its 2.5 m walls to a 5 m piece, sliding screens for gates, stairs that are only seen in the pagoda | 6 (v0.9.8) |
| tower-keep-open-build.cs | The keep's open places: Tower_CastleTown, Tower_Gardens, Tower_CastleWalls and Tower_Tenshu (the key in `%TEMP%/tower-keep-open-layout.txt`), on the forge's open method with water for lava: a canal town of the pack's houses, a path round a pond with an island, a wall walk in switchbacks over a deep moat (a flat timber bridge), a stair under torii to the keep's court. The pack's arched bridge is walked on by its own mesh | 6 (v0.9.8) |
| tower-elven-build.cs | The elven rooms kit: floor 7's places of rooms, Tower_StarLibrary and Tower_Observatory (the key in `%TEMP%/tower-elven-layout.txt`), on the keep kit's method with the Elven Realm pack frosted: board, marble and paving floors, two of its 2.5 m walls to a 5 m piece (tall windows on the rooms that are looked through), carved double doors for gates sealed with a rune of light, shelves and desks, telescopes and the pack's orrery. No roofs: the rooms stand over a cloud sea under the stars | 7 (v0.9.8) |
| tower-elven-open-build.cs | OLD, replaced by tower-astra-build.cs (it refuses to run over the new places). The court's open places: Tower_SilverStair, Tower_Glade, Tower_BoughBridges and Tower_StarThrone (the key in `%TEMP%/tower-elven-open-layout.txt`): white terraces with waterfalls into pools, a moonlit ruined garden round a fallen star's crater, platforms and stone bridges round a colossal silver tree over a cloud sea, the queen's court on the highest crown. All at night (TowerSky's stars and shooting stars). Any of the pack's materials is swapped for a frosted copy made once into `Assets/World/Tower/Elven/Frost` (roofs turned teal); our grass where there is terrain | 7 (v0.9.8) |
| tower-astra-build.cs | Floor 7's open places as they are now (since 2026-12-15): Tower_BoughBridges, Tower_Glade, Tower_StarThrone and Tower_SilverStair (the key in `%TEMP%/astra-key.txt`). Puts the models of `blender/astra` (silverwood.py: the trees; court.py: a place's decks, houses, rails and lamps, from its own layout file) into the saved scene and keeps its spawns, templates and sky. Everything is modelled from scratch, in `Assets/World/Tower/Astra/Own`. Walking is on mesh decks with colliders, no terrain. Run only with MainWorld open | 7 |
| tower-sea-build.cs | Floor 8's places under the sea (the key in `%TEMP%/tower-sea-key.txt`, ShipGraveyard, KelpForest, SmugglersCave, SunkenPort, Flagship, Maelstrom and the town Saltlantern). The models are our own: `blender/sea/sea.py` (toolkit) and `blender/sea/<key>.py` (the layout) make `Assets/World/Tower/Sea/Own/<key>.fbx` and `<key>.txt` (spots, lights, vents), run with `blender --background --python sea.py -- <project> <key>` from that folder. Saves only when the audit says `problems 0` and every crossing works by itself. The light of the sea, the whale and the fish are `Assets/World/Tower/Sea/*.shader` and `TowerSea.cs`; whatever stands between the camera and the player it follows opens in a hole of dots (`SeeThrough` in TowerSea.shader). The Maelstrom also gets `blender/sea/KrakenArm.py`, the arm Captain Fathom calls down (TowerBossArms, TowerBossArm bends it). | 8 |
| tower-sea-monsters.cs | Floor 8's own monster models from `blender/sea` as enemy templates. Run it before the places that use them | 8 |
| tower-saltlantern-people.cs | Puts Saltlantern's four people on the marks the builder left. Safe to run again; run it after a rebuild | 8 |
| tower-sea-ducks.cs | Hides the duck in a diving helmet (`blender/sea/DiverDuck.py`) in the places named in `%TEMP%/tower-sea-ducks.txt`. Safe to run again; run it after a rebuild | 8 |
| tower-astra-library.cs | Adds the books, desks and lamps to Tower_StarLibrary, once. A rebuild by tower-elven-build.cs drops them: run this again after it | 7 |
| tower-glimmerroot-build.cs | Tower_Glimmerroot (floor 7's town): a village in the roots of a great silver tree, its models made from scratch by `blender/astra/glimmerroot.py` (which also writes the lights, `glimmerroot.txt`). The houses are named "Treehouse ..." so the game's tree fade takes them out of the camera's way and leaves their furnished floors. Refuses to run over a town with people or hand edits in it | 7 |
| tower-glimmerroot-people.cs | Puts Glimmerroot's four people on the marks the builder left (`People Marks`). Safe to run again; run it after a rebuild | 7 |
| tower-elven-kit.cs | Merges the assembled buildings of the Elven Realm demo scene (towers, houses, bridges, the palace) into one prefab each in `Assets/World/Tower/Elven`, the meshes merged per material and saved as a binary FBX in `Models` (git LFS; as mesh assets they were 500 MB of text). Names in `%TEMP%/tower-elven-kit.txt` as `DemoName=KitName`, for example `Tower (1)=Tower_Slim`, `Tower_01=Tower_Tall`, `Tower_02=Tower_Tall2`, `Tower_03=Tower_Low`, `Main_Building=Palace`, `House_01`. The open places' backdrop. The pack is heavy: the palace is 357k triangles, use the big ones sparingly | 7 (v0.9.8) |
| tower-bellowsend-build.cs | Tower_Bellowsend (floor 5's town, v0.9.8): one round cavern hall of 74 m round the great forge, a lava moat in stone curbs round the square with four bridges, the Molten Mug with its mug sign, the workshop with its brass sentries, a pond with the brass wheel, the giant mushroom grove; the cavern's cliffs close it in, houses in the rock. On Lingerwick's method (a slab blocked by boxes), the people on the Barkeep idle with IslandNpc | 5 (v0.9.8) |
| tower-mistwillow-build.cs | Tower_Mistwillow (floor 6's town, v0.9.8): a hot spring town at night, one lantern-lit street of 72 m up three terraces to the closed castle gate; the rice cake shop, the leaning tea house, the steaming pool, the koi pond and the red bridge, the Sleeping Carp bathhouse, the dojo court and the smithy; bath huts on the hill and the castle behind the wall, a moon. Its ground is a terrain (the ways painted into it, the pools dug in and cut from the navmesh by volumes), the bridge walked over on its own shape; steam puffs of its own under Fx; willows are the cherry tree's shape in the bamboo's leaves (the packs' willows do not draw in this pipeline) | 6 (v0.9.8) |
| tower-rooms-route.cs | The route of rooms for Tower_Crypt and Tower_FrostVault (the scene's name in `%TEMP%/tower-route-scene.txt`): a gate in every doorway, the rooms as zones, the route on the floor. Changes the saved scene, so run it after that layout's own builder; it can be run again | 1, 2 |

A gate's seal is a curtain of light across the doorway (`TowerWard`) with the place's own barrier in it (thorns,
ice); its two leaves are the pack's pair (leaf 01 on the right hinge, leaf 02 on the left) and swing into the next
room. The audit checks every leaf: shut in the doorway, open in the next room.
A floor of rooms (`TowerRoute`) has its gates' NavMeshObstacles saved disabled, so the audit walks the whole route;
the game shuts them when it fills the floor. The audit also checks every room's arrival and every room's monster
spots, and that no gate was saved shut.

The crypt and the frost vault are floors of rooms since v0.9.7 (docs/tower-worlds-proposal.md section 13). Their
builders make the rooms; `tower-rooms-route.cs` adds the gates and the route to the saved scene and must be run after
either builder. It leaves the baked navmesh alone: the wall pieces it adds beside each gate carve it at run time. Its
seals have their own materials (`GateWard.mat`, `GateIce.mat`). `make-vault.py` is from before the two builders went
their own ways (2026-11-20) and no longer applies to the crypt's builder as it is.

Ravenfall > Tower Places (docs/tower-places-editor.md) is the window for reviewing and fixing every place by hand: it opens
a place beside MainWorld with markers, runs the audit (Check), rebakes the navmesh and plays a part. Every builder ends with
`TowerPlaceEdits.AfterBuild`, which gives the objects their fixed ids and puts the owner's hand edits back from
`tools/tower/layouts/<Scene>.edits.json` (written when a tower scene is saved), so a rebuild keeps them.

`tower-audit.cs` checks a scene (path in `%TEMP%/tower-audit-scene.txt`): every monster spot, the boss, the people, rest
spots, strolls, work stands and road points can be walked to from the arrival, and where each road ends; it writes
`%TEMP%/tower-audit.txt`. Run it after every rebuild. The town builders also log props standing on a lane and work stands
nobody can reach.

`tower-cutscene-preview.cs` renders frames along a town's cutscene path (`TowerCutscene`) in edit mode, from poses in
`%TEMP%/tower-cutscene.txt` or the scene's own (header says how); the town builders place the poses (`Cutscene/Arrival`,
Mossgate's `Opening`).

`tower-monsters.cs` makes the monsters floors 5 to 8 need that the game did not have (forge-imp, forge-golem,
forge-automaton, forge-rock in `Assets/World/Enemies/Forge`; sam-ashigaru, sam-kunoichi, sam-tengu, sam-oni in
`Assets/World/Enemies/Samurai`; elf-knight, elf-rogue, elf-oracle, elf-queen in `Assets/World/Enemies/Elven`), each from the Ravebridge skeleton enemy with a Synty character's body, the way
`tools/dark-fortress/dark-fortress-enemies.cs` makes the Dark Fortress ones. Rerun after changing its table, then rebuild
the places whose templates hold them. `floor56-town-concepts.cs` asks the Image Generator for the two towns' concept
pictures (Bellowsend, Mistwillow; it skips pictures that exist and never runs while its jobs run).

`tower-boss-taunts.cs` makes `Assets/Resources/Tower/Boss Taunts.asset` (`TowerBossTaunts`): the clip each boss model
plays in its intro. Resources is not in git, so run it on a new checkout, and again after adding a boss model.

`tower-capture2.cs` renders a scene from cameras listed in `%TEMP%/tower-shots.txt` (scene path in
`%TEMP%/tower-capture.txt`); `tower2-test.cs` and `tower3-test.cs` drive bots through the tower in play mode (steps in their headers; tower3 covers
the town work places, the votes and the way after a clear).

Assets in `Assets/Scenes/Tower/*/` (NavMesh.asset, Terrain.asset, materials, metas) are gitignored by the project's
rules: add them with `git add -f`.
