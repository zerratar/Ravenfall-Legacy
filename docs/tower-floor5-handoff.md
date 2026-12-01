# Floor 5 (the Emberforge Deeps): what the GAME repo needs from the server-side definitions

Written by the definitions fork, 2026-12-01 (RavenNest 7d18270e). Nothing here is done in the game repo yet.

The floor: a dwarven forge in a fire mountain. Steps 41 to 50, levels 555 to 667 (sync 611 to 734). Fire, 40% of every
blow (the first floor over 30%), monsters resist fire 60% and are weak to ice by 30%. Town: Bellowsend. Sigil: Ember Sigil.
Floor boss: Cinderax, the Forge Wyrm.

## Scenes (names the server already uses)

| Layout | Area name | Kind | Parts (steps) | Rooms for gates (Gates.RoomLayouts) |
|---|---|---|---|---|
| Tower_AshRoad | The Ash Road | open: a road up a lava field | 5-1 (41), 5-6 (46) | no |
| Tower_Mines | The Deep Mines | rooms: tunnels and galleries | 5-2 (42), 5-7 (47) | yes |
| Tower_Foundry | The Foundry | rooms: smelters, a casting hall | 5-3 (43), 5-8 (48) | yes |
| Tower_SlagPits | The Slag Pits | open: pits and bridges over slag | 5-4 (44), 5-9 (49) | no |
| Tower_RuneVault | The Rune Vault | rooms | 5-5 (45) | yes |
| Tower_Crucible | The Crucible | open boss place | 5-10 (50) | no |
| Tower_Bellowsend | town, key "bellowsend" | | | |

If a layout ends up with or without a TowerRoute other than above, change `Gates.RoomLayouts` in RavenNest.Combat/Gates.cs
(it only steers which goal a gate picks for a layout).

Part names and what they are (the part's own name shows in the panel, the area name on the map):

| Part | Name | Monsters | Guardian |
|---|---|---|---|
| 5-1 | The Ash Road | Magma Beetle, Cinder Imp | Big Bertha, the Road Roller (a giant beetle) |
| 5-2 | The Deep Mines | Striking Miner (goblins on strike), Living Ore | Foreman Grubb, Union Rep |
| 5-3 | The Foundry | Clockwork Sentry, Slag Golem | The Quality Inspector |
| 5-4 | The Slag Pits | Cinder Wraith, Magma Beetle | Slagmaw |
| 5-5 | The Rune Vault | Gilded Duckling, Runebound Armor | Goldbill, Who Swims in It (a duck on a hoard) |
| 5-6 | The Smokehouse Road | Smoked Cow, Hot Cross Bunny | Sir Loin, Well Done |
| 5-7 | The Glittering Galleries | Living Ore, Ember Whelp | The Motherlode |
| 5-8 | The Casting Hall | Clockwork Sentry, Cinder Wraith | The Unfinished Colossus |
| 5-9 | The Wyrm's Larder | Ember Whelp, Slag Golem | Emberclaw, the Firstborn |
| 5-10 | The Crucible | Ember Whelp, Cinder Wraith | Cinderax, the Forge Wyrm (floor boss) |

## Monster templates each scene needs (TowerEnemy.Model / TowerBoss.Model)

- Tower_AshRoad: home-metalon-red, **forge-imp** (41, boss home-metalon-red at 3.2); home-cow, home-bunny (46, boss home-cow)
- Tower_Mines: ravebridge-goblin, **forge-rock** (42, boss ravebridge-goblin); **forge-rock**, ironhill-dragon-red (47, boss **forge-rock** at 3.0)
- Tower_Foundry: **forge-automaton**, **forge-golem** (43, boss **forge-automaton** at 2.2); **forge-automaton**, df-wraith (48, boss df-colossus)
- Tower_SlagPits: df-wraith, home-metalon-red (44, boss df-behemoth); ironhill-dragon-red, **forge-golem** (49, boss ironhill-dragon-red at 1.1)
- Tower_RuneVault: ironhill-lord-quackers, df-grave-knight (45, boss ironhill-lord-quackers)
- Tower_Crucible: ironhill-dragon-red, df-wraith (50, boss ironhill-dragon-red at 1.8)
- Gates on the floor mix a layout's reached parts, so each scene needs every model of both its parts (as listed).
- The Ember Whelp is ironhill-dragon-red at scale 0.45, the Gilded Duckling ironhill-lord-quackers at 0.4, the Cinder Imp
  forge-imp at 0.7 (TowerEnemy.Scale): the template is the plain model.

### NEW models (bold above): four enemy templates the game has to make

Made the way `tools/dark-fortress/dark-fortress-enemies.cs` made the df- ones (an EnemyDefinitionAsset and a template
from a character model). None of them exists yet.

| Key | Used as | Model to make it from | Look |
|---|---|---|---|
| forge-imp | Cinder Imp (magic: it throws fire) | Assets/PolygonDungeonRealms, `Chr_BR_Demon_01` | a small red demon; a caster like df-wraith |
| forge-golem | Slag Golem (melee, slow) | Assets/PolygonFantasyRivals, `Character_BR_ElementalGolem_01` | a golem of cooling slag: dark stone with glowing orange cracks if the material allows |
| forge-automaton | Clockwork Sentry; the guardian The Quality Inspector | Assets/PolygonFantasyRivals, `Character_BR_MechanicalGolem_01` | a dwarven machine in brass |
| forge-rock | Living Ore; the guardian The Motherlode | Assets/PolygonDungeon, `Character_Rock_Golem` | a walking lump of ore; a few gem colors on it would sell the name |

The "BR" characters of Fantasy Rivals are on the big rig: check they animate with the enemy controller before building
on them (df-behemoth and df-colossus are the ones to compare with).
Boss taunts: rerun `tools/tower/tower-boss-taunts.cs` with forge-automaton, forge-rock and ironhill-dragon-red added (boss
models its list does not have; the green, white, purple and blue dragons are in it, the red one is not). The other boss
models of the floor are in its list already.

`TowerBossFx.DustColor` takes the floor's biome, here "forge": it knows "ice" only and gives every other floor its brown
dust, which is fine for a slam on ash; a darker one would be a small extra.

## Town people (scene object keys)

borin (Forgemaster Borin, chain "masterwork", sigil asker), dagny (Dagny Cogsworth, chain "recall"), nugget (Nugget,
a young dwarf, chain "pebble"; his pet rock Pebble wants to be a prop on his shoulder or at his feet), magda (Magda
Kettleblack, keeper of the Molten Mug inn, no chain). Dwarf models: Assets/PolygonDungeonRealms (`Chr_BR_Dwarf_King_01`,
`Chr_BR_Dwarf_Worker_01`, `Chr_BR_Dwarf_Casual_Male_01`, `Chr_BR_Dwarf_Casual_Female_01`, `Chr_BR_Dwarf_Miner_01`).

The town: a warm cavern inside the mountain, lit by forge fires and channels of lava: a great forge with its bellows,
Dagny's workshop full of half-built sentries, the Molten Mug (its bread oven is a lava vent), a place for every skill.

Objectives on the parts name these askers: magda (canary cages 42, flour and eggs 45, branding irons 46), borin (coal
43, dropped hammers 44, timber 49, the sigils 45 and 50), dagny (gems 47, blueprints 48).

## Localization.cs (then rerun tools/website/export-quest-texts.py so RavenNest's GameTexts.cs has them)

Chains follow the existing keys: UI_CHAIN_<KEY>, _1 to _5, _END, _THANKS, and UI_TITLE_<KEY>. A riddle step also has
UI_CHAIN_<KEY>_WRONG (as LANTERNS and MITTENS have). None of these keys exists in Localization.cs today (checked).

masterwork (steps: Mining 80 rounds, deliver 100 Coal, Slag Golems 50, a tower boss clear, talk):
- UI_CHAIN_MASTERWORK = "One ring"
- UI_CHAIN_MASTERWORK_1 = "A dwarf with a singed beard glares at a ring on his anvil. 'Forgemaster Borin. Sixty years I have been making this ring. In a volcano. No, it is not that kind of ring. It wants better ore. Go and mine some.'"
- UI_CHAIN_MASTERWORK_2 = "'Now coal. A hundred. A masterwork does not get made on a cold forge, whatever my mother says.'"
- UI_CHAIN_MASTERWORK_3 = "'The slag golems are made of everything I ever got wrong. Break fifty of them before anyone reads the hallmarks.'"
- UI_CHAIN_MASTERWORK_4 = "'A ring like this should see something worth seeing first. Be there when your stream beats one of the tower's bosses.'"
- UI_CHAIN_MASTERWORK_5 = "'It is done. Come and look. Do not touch it.' (!tower talk borin in Bellowsend)"
- UI_CHAIN_MASTERWORK_END = "Borin holds the ring up to the forge light for a long time, then drops it in your hand. 'Sixty years. It is finished. I have nothing to do tomorrow.' It is warm, plain and perfectly round. It does nothing sinister. He checked."
- UI_CHAIN_MASTERWORK_THANKS = "Borin has started a second ring. He says this one will be quick. Forty years, at most."
- UI_TITLE_MASTERWORK = "the Ringbearer"

recall (steps: tower kills 140, Clockwork Sentries 60, answer 3, deliver 30 Steel Bar, talk):
- UI_CHAIN_RECALL = "Product recall"
- UI_CHAIN_RECALL_1 = "A dwarf in brass goggles is writing very fast. 'Dagny Cogsworth. My sentries have one small fault. They attack everyone. I am calling it a recall. First I need to know how bad it is up there. Go and fight a while.'"
- UI_CHAIN_RECALL_2 = "'Bad. Right. Recall sixty sentries. By force. Keep the receipts.'"
- UI_CHAIN_RECALL_3 = "'Help me find the fault. What runs all day, never tires, and has hands but cannot clap? 1) A miner 2) My apprentice 3) A clock'"
- UI_CHAIN_RECALL_WRONG = "Dagny crosses something out. 'No. Though I see why you would say so. Think again.'"
- UI_CHAIN_RECALL_4 = "'A clock! They are CLOCKwork. I wound them the wrong way. Thirty steel bars, for new springs.'"
- UI_CHAIN_RECALL_5 = "'The new one is ready. Come and see. Stand behind the line.' (!tower talk dagny in Bellowsend)"
- UI_CHAIN_RECALL_END = "The new sentry opens its eyes, looks at you, and salutes. Dagny breathes out. 'It works. I mean: of course it works.' She unhooks a little brass governor from her bench. 'It keeps things from overheating. It was meant for them. You take it.'"
- UI_CHAIN_RECALL_THANKS = "The new sentry salutes you. Then the wall. Then a chair. Dagny says it is being polite."
- UI_TITLE_RECALL = "the Troubleshooter"

pebble (steps: Striking Miners 40, answer 2, deliver 30 Coal, a tower boss clear, talk):
- UI_CHAIN_PEBBLE = "Come back, Pebble"
- UI_CHAIN_PEBBLE_1 = "A small dwarf holds up a drawing of a grey circle. 'Have you seen my rock? His name is Pebble. He ran away. The goblin miners take rocks. Make them give him back!'"
- UI_CHAIN_PEBBLE_2 = "A goblin tips out a sack of rocks. 'Which one is yours, then? 1) The grey one 2) The grey one with a face drawn on 3) The other grey one'"
- UI_CHAIN_PEBBLE_WRONG = "The goblin shrugs. 'That is just a rock, mate. Have another look.'"
- UI_CHAIN_PEBBLE_3 = "Pebble will not come out from under the cart. Nugget says he comes for coal. Bring thirty lumps. He is a growing rock."
- UI_CHAIN_PEBBLE_4 = "Nugget says Pebble is scared of the noise upstairs. Be there when your stream beats one of the tower's bosses, so he knows it is safe."
- UI_CHAIN_PEBBLE_5 = "Pebble is home. Go and see Nugget. (!tower talk nugget in Bellowsend)"
- UI_CHAIN_PEBBLE_END = "Pebble sits on Nugget's shoulder, exactly as lively as before. Nugget is beaming. 'He missed me. You can tell.' He presses something tiny into your hand. 'Pebble wants you to have his pebble. He has had it since he was little.'"
- UI_CHAIN_PEBBLE_THANKS = "Pebble says hello. Nugget translates."
- UI_TITLE_PEBBLE = "the Rock Whisperer"

Town talk (UI_TOWN_<KEY>_n as the other towns: three lines each, the innkeeper five, the last three of hers about the others):
- UI_TOWN_BORIN_1 = "Sixty years on one ring. It is not slow. It is thorough."
- UI_TOWN_BORIN_2 = "My girl Hilda keeps a forge down in the snow. Good smith. Never writes."
- UI_TOWN_BORIN_3 = "One does not simply walk into the Crucible. One is carried out of it."
- UI_TOWN_DAGNY_1 = "All sales final. It says so on every sentry. Under the foot."
- UI_TOWN_DAGNY_2 = "Have you tried turning it off and on again? I have. It bit me."
- UI_TOWN_DAGNY_3 = "Forty-one jeweled bearings each. I counted them going out. I do not want to count them coming back."
- UI_TOWN_NUGGET_1 = "Pebble can do tricks. Watch. Stay. ... Good boy."
- UI_TOWN_NUGGET_2 = "Mum says I cannot have a second rock until I look after this one."
- UI_TOWN_NUGGET_3 = "Do you want to pet him? He likes it. You can tell."
- UI_TOWN_MAGDA_1 = "Welcome to the Molten Mug! Mind the floor, it is lava. Only by the door."
- UI_TOWN_MAGDA_2 = "The stew has been on since my grandmother lit it. We just add things."
- UI_TOWN_MAGDA_3 = "Borin says the ring will be done any day now. He said that at my wedding."
- UI_TOWN_MAGDA_4 = "Dagny's sentries were meant to carry the trays. One of them still does. It will not give them back."
- UI_TOWN_MAGDA_5 = "Nugget walks that rock twice a day. It has never once run off by itself. Do not tell him how it got out."

Borin's second line makes him Hilda Embersmith's father (Rimeholt's smith, floor 2): an easter egg for
docs/easter-eggs.md if kept. Others on the floor: the one ring forged in a volcano (the chain, the item text, "the
Ringbearer"), "one does not simply walk into", "have you tried turning it off and on again", Goldbill swimming in his gold,
Sir Loin (sirloin, well done), Hot Cross Bunnies, the miners' strike that never stopped striking, the canaries in the mine.

Also by the towns' pattern in the game (not visible from RavenNest): the town's and band's entries wherever Mossgate,
Rimeholt, Galewharf and Lingerwick are listed by name (Localization.cs, MusicLibrary / MusicManager / MusicLibraryBuilder,
TowerWaterfall), the build's scene list (it takes every scene in Assets/Scenes/Tower by itself now),
`tools/tower/layouts/review.json`.

## New items (server makes them at start; the game needs icons, and a model if one is ever shown)

- Borins Only Ring (ring, 68 of every aim and power, armor 42; +3% ice damage, 8% fire resistance, 4% power for every style)
- Dagnys Regulator (amulet, 68s, armor 46; 12% fire resistance, 4% power)
- Pebbles Pebble (quest item, like the Rubber Duck, Woollys Bell and the Lucky Whisker)
- The Ember Sigil is an objective's count, not an item, but the panel and the map show the floors' sigils: it wants an
  icon beside the Verdant, Rime, Storm and Hollow ones.

## Music wishes

- The floor's parts: a heavy, warm work song: hammers and anvils as the beat, low brass and men's voices humming, the
  bellows breathing under it. One for the open places (the Ash Road, the Slag Pits) and one tighter, with more echo, for
  the rooms (the mines, the foundry, the vault) if there is room for two.
- Bellowsend: a cozy dwarven tavern tune (accordion or hurdy-gurdy, mugs on tables), slower than Galewharf's.
- Cinderax: the floor bosses' own song as it is; a low choir on top would suit a wyrm that was asleep a thousand years.
- Until then: the forge can play Ironhill's music (the island's own lava and dwarves), the town a tavern track.

## Numbers (the simulator, five fresh synced players; "tower 400" and "tower tune 300")

- Parts: 22, 21, 21, 24, 20, 25, 22, 29, 24 and 30 minutes (239 for the floor, 24 on average; floor 4 is 241). About 24
  kills a minute, a little under floor 4's 25.
- Mini bosses: five win 77, 72, 75, 69, 70, 76, 73, 64 and 75% (aimed at 75 down to 65 over the floor, as floors 3 and 4);
  the floor boss 90% (floor 4's 87%). Ten or thirty win every fight in the simulator. Two players: 50% on Foreman Grubb,
  63% on Sir Loin and 58% on Emberclaw, 82% or more elsewhere; nothing was tuned for two.
- The guardians' edges are 0.75 to 1.0 (floor 4's are 1.05 to 1.4), and Cinderax has three helpers a call and a softer
  blow than Osric: the best gear hardly rises between levels 550 and 700 (the sets at 600 and 650 add about 13 power each,
  the Elder sets added 25 every 25 levels), while the monsters gain 12 to 13 levels a part. The floor's fury
  (TowerPressure.Fury: 2.0, a tenth over floor 4's by the rule) is as the rule had it.

## Owner's calls

- **Jewelry**: Borins Only Ring and Dagnys Regulator follow the towns' step (20, 32, 44, 56, now 68, with 4% power) and are
  the best ring and amulet in the game until floor 6's.
- **Guardians have no trophies**, as on floor 4. `Legendary.TowerFloor` is still 3 (every guardian from floor 3 up can
  drop a Legendary on the stream's clear): untouched.
- **Fire at 40%** is my pick for "hotter than ghostfire" (every floor so far has 30%): two fifths of every blow is fire,
  which fire resistance lowers. The floor's two chain rewards give 8% and 12% of it, as floor 4's do.
  What it costs a player without any resistance was not measured by itself. Easy to change (TowerBand.ElementShare).
- **Every gate from floor 5 on is rank S** (a gate's rank is its level's, and S starts at 600): the heroic loot table on
  every gate of the floor. That is the existing rule meeting a higher floor, not a change, but it has not been played.
- **To measure with a crowd in play** (the owner: never balance for two; gates get crowds): each guardian with 30 or more
  (the test crowd had 11 to 19 of 35 recovering at a time on floor 4's first guardian, and the simulator says a crowd
  never loses); a part's length with five and with a crowd (24 kills a minute is the simulator's guess); how the 40% fire
  feels on players without resistance; the three rooms layouts as gates.
- The "taster" chain still ends at Galewharf's inn (noted on floor 4 too).

## Library

RavenNest.Combat changed (Tower.cs, Gates.cs): rebuild Release and copy RavenNest.Combat.dll into the game's
Assets/Libraries when the game should know floor 5. The local server is on an older build: a Debug build of
RavenNest.Blazor and a graceful restart for the server to know the floor, the chains and the items (I built and tested
RavenNest.Combat and its tests only, and compiled RavenNest.BusinessLogic into a scratch folder to check it).
