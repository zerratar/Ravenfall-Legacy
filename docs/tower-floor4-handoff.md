# Floor 4 (the Dread Citadel): what the GAME repo needs from the server-side definitions

Written by the definitions fork, 2026-12-01. Nothing here is done in the game repo yet.

## Scenes (names the server already uses)

| Layout | Area name | Parts (steps) | Rooms for gates (Gates.RoomLayouts) |
|---|---|---|---|
| Tower_Bailey | The Outer Bailey | 4-1 (31), 4-6 (36) | no |
| Tower_Dungeons | The Dungeons | 4-2 (32), 4-7 (37) | yes |
| Tower_GreatHall | The Great Hall | 4-3 (33) | yes |
| Tower_Ramparts | The Ramparts | 4-4 (34), 4-8 (38) | no |
| Tower_Ossuary | The Bone Chapel | 4-5 (35), 4-9 (39) | yes |
| Tower_ThroneRoom | The Throne Room | 4-10 (40) | no |
| Tower_Lingerwick | town, key "lingerwick" | | |

If a layout ends up with or without a TowerRoute other than above, change `Gates.RoomLayouts` in RavenNest.Combat/Gates.cs
(it only steers which goal a gate picks for a layout).

## Monster templates each scene needs (TowerEnemy.Model / TowerBoss.Model)

- Tower_Bailey: df-undead-soldier, df-barbarian (31, boss df-undead-soldier); home-cow, home-bunny (36, boss home-cow)
- Tower_Dungeons: df-corpse, ravebridge-skeleton (32, boss df-behemoth); df-inquisitor, df-corpse (37, boss df-inquisitor)
- Tower_GreatHall: df-undead, df-grave-knight (33, boss df-necromancer)
- Tower_Ramparts: df-wraith, df-undead-soldier (34, boss ravebridge-tormented-soul); home-bunny, df-grave-knight (38, boss home-bunny)
- Tower_Ossuary: ironhill-lord-quackers, df-plague (35, boss ironhill-lord-quackers); df-grave-knight, df-apothecary (39, boss df-apothecary)
- Tower_ThroneRoom: df-grave-knight, df-wraith (40, boss df-grave-knight)
- Gates on the floor mix a layout's reached parts, so each scene needs every model of both its parts (as listed).
- Boss taunts: rerun tools/tower/tower-boss-taunts.cs only if a boss model is new to it (none is: all are used by floors 1 to 3).

## Town people (scene object keys)

morrow (Mayor Morrow, chain "mayor", sigil asker), wick (Wick, chain "lanterns"), dot (Little Dot, chain "whiskers"),
barnaby (Barnaby Stillwater, keeper of the Last Rest inn, no chain).

## Localization.cs (then rerun tools/website/export-quest-texts.py so RavenNest's GameTexts.cs has them)

Chains follow the existing keys: UI_CHAIN_<KEY>, _1 to _5, _END, _THANKS, and UI_TITLE_<KEY>.

mayor (steps: tower kills 120, Citadel Guards 50, deliver 30 Paper, a tower boss clear, talk):
- UI_CHAIN_MAYOR = "The war is over"
- UI_CHAIN_MAYOR_1 = "A very thin man in a chain of office looks up from two hundred years of minutes. 'Mayor Morrow. Dead, yes, but elected. The citadel's dead keep wandering into my quarter. Go up and thin them out.'"
- UI_CHAIN_MAYOR_2 = "'The guards still think there is a siege on. There has not been a siege since my funeral. Persuade fifty of them.'"
- UI_CHAIN_MAYOR_3 = "'Now the paperwork. Thirty sheets of paper. A decree is not a decree until it is in triplicate.'"
- UI_CHAIN_MAYOR_4 = "'Somebody should witness that the citadel can be beaten. Be there when your stream beats one of the tower's bosses.'"
- UI_CHAIN_MAYOR_5 = "'Come back and report to the council. I am the council.' (!tower talk morrow in Lingerwick)"
- UI_CHAIN_MAYOR_END = "Morrow stamps a decree declaring the war over, the siege lifted and you an honorary citizen, living or otherwise. He presses his own signet into your hand. 'I have another. I have had time.'"
- UI_CHAIN_MAYOR_THANKS = "Decree 10,441: the climbers are to be left alone. It is posted on every door."
- UI_TITLE_MAYOR = "the Honorary Citizen"

lanterns (steps: Woodcutting 70 rounds, answer 3, Ghostfire Wraiths 40, deliver 25 Steel Bar, talk):
- UI_CHAIN_LANTERNS = "Lights out"
- UI_CHAIN_LANTERNS_1 = "A ghost with a long pole and a longer face is relighting a lantern. 'Wick. I light them, the wraiths blow them out. Two hundred years of it. I need new posts. Chop me some wood.'"
- UI_CHAIN_LANTERNS_2 = "'While you are here. What goes out every night and never leaves the house? 1) The cat 2) The mayor 3) A lantern'"
- UI_CHAIN_LANTERNS_3 = "'The wraiths on the wall do it for fun. Blow a few of them out for a change.'"
- UI_CHAIN_LANTERNS_4 = "'Steel bars, twenty-five of them. For lantern cages. Let them try blowing through that.'"
- UI_CHAIN_LANTERNS_5 = "'Come and see them lit.' (!tower talk wick in Lingerwick)"
- UI_CHAIN_LANTERNS_END = "Every lantern in Lingerwick burns green, and for once they stay lit. Wick catches a drop of ghostfire in a glass bead and hangs it round your neck. 'It never goes out. I checked. For two hundred years.'"
- UI_CHAIN_LANTERNS_THANKS = "The lanterns are still lit. Wick does not know what to do with his evenings."
- UI_TITLE_LANTERNS = "the Lamplighter"

whiskers (steps: Dust Bunnies 30, answer 2, deliver 30 Milk, a tower boss clear, talk):
- UI_CHAIN_WHISKERS = "Here, Whiskers"
- UI_CHAIN_WHISKERS_1 = "A small ghost girl is calling under a cart. 'Have you seen my cat? Whiskers is not a ghost, so he gets lost. The dust bunnies up in the wall chase him. Shoo them off!'"
- UI_CHAIN_WHISKERS_2 = "A citadel guard blocks the stair. 'Halt. Riddle. What has nine lives, four paws and no respect for a locked door? 1) The king 2) A cat 3) A very small burglar'"
- UI_CHAIN_WHISKERS_3 = "Dot says Whiskers will come for milk. Bring a lot. He is a big cat. She thinks. It has been a while."
- UI_CHAIN_WHISKERS_4 = "People say something warm sleeps on a bed in Lingerwick every night. Surely just a draft. Be there when one of the tower's bosses falls, just to make sure."
- UI_CHAIN_WHISKERS_5 = "Go and tell Dot what you found. (!tower talk dot in Lingerwick)"
- UI_CHAIN_WHISKERS_END = "You tell Dot the truth: Whiskers was never lost. He is on his ninth life and has slept on her bed every night for two hundred years. She cannot feel him there. He can feel her. She gives you one of his whiskers, for luck."
- UI_CHAIN_WHISKERS_THANKS = "Whiskers purrs hello from the end of a bed that looks empty."
- UI_TITLE_WHISKERS = "the Cat Finder"

Also by the towns' pattern in the game (not visible from RavenNest): the four people's talk and rumor lines, the town's and
band's entries wherever Mossgate, Rimeholt and Galewharf are listed by name (Localization.cs, MusicLibrary / MusicManager /
MusicLibraryBuilder, TowerWaterfall), the build's scene list (six floor scenes, the town), `tools/tower/layouts/review.json`.

## New items (server makes them at start; the game needs icons, and a model if one is ever shown)

- Morrows Signet (ring, 56 of every aim and power, armor 34; +3% ice damage, 8% fire resistance, 3% power for every style)
- Wicks Ghostlight (amulet, 56s, armor 38; 12% fire resistance, 3% power)
- Lucky Whisker (quest item, like the Rubber Duck and Woollys Bell)

## Library

RavenNest.Combat changed (Tower.cs, Gates.cs): rebuild Release and copy RavenNest.Combat.dll into the game's
Assets/Libraries when the game should know floor 4. The local server is still on the old build: restart it gracefully
after a Debug build of RavenNest.Blazor for the server to know floor 4, the chains and the items.
Level sync has a new gear row at 450 (the Dreadforged pieces), which changes sync levels 450 to 499 only.
