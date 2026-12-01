# Floor 6 (the Moonblossom Keep): what the GAME repo needs from the server-side definitions

Written by the definitions fork, 2026-12-01 (RavenNest 77a9b09b). Nothing here is done in the game repo yet.

The floor: a Japanese castle under a moon that never sets (the Samurai Empire pack). Steps 51 to 60, levels 678 to 774
(sync 746 to 852). Poison, 35% of every blow; monsters resist poison 50% and are weak to fire by 25% (and lightning by 10%).
Town: Mistwillow. Sigil: Moon Sigil. Floor boss: Shogun Kagemori, the Sleeping Blade.

Why poison: it is the shinobi's element, it was last a floor's element on floor 1 (fifty parts below, so poison
resistance means something again at a high level), and a castle of wood and paper is weak to fire, so the fire gear a
stream collects on floor 5 goes on working one floor up. Fire, ice and lightning were floors 5/4, 2 and 3.

## Scenes (names the server already uses)

| Layout | Area name | Kind | Parts (steps) | Rooms for gates (Gates.RoomLayouts) |
|---|---|---|---|---|
| Tower_CastleTown | The Castle Town | open: streets under the keep | 6-1 (51), 6-6 (56) | no |
| Tower_Gardens | The Moon Gardens | open: ponds, bridges, islands | 6-2 (52), 6-7 (57) | no |
| Tower_Dojo | The Dojo | rooms | 6-3 (53), 6-8 (58) | yes |
| Tower_CastleWalls | The Castle Walls | open, long and narrow: walls and gate yards | 6-4 (54), 6-9 (59) | no |
| Tower_Pagoda | The Pagoda | rooms (five floors in the story; rooms in a row will do) | 6-5 (55) | yes |
| Tower_Tenshu | The Keep's Hall | open boss place | 6-10 (60) | no |
| Tower_Mistwillow | town, key "mistwillow" | | | |

If a layout ends up with or without a TowerRoute other than above, change `Gates.RoomLayouts` in RavenNest.Combat/Gates.cs.

| Part | Name | Monsters | Guardian |
|---|---|---|---|
| 6-1 | The Castle Town | Ashigaru Spearman, Lantern Ghost | Tax Collector Goro |
| 6-2 | The Moon Gardens | Moon Rabbit, Mandarin Duckling | Tsuki, the Rabbit in the Moon (a giant rabbit with a mochi mallet) |
| 6-3 | The Dojo | Night Kunoichi, Moonblade Samurai | Sensei Iwao |
| 6-4 | The Castle Walls | Crow Tengu, Ashigaru Spearman | Karasu, King of the Roof Tiles (a tengu) |
| 6-5 | The Pagoda | Weeping Yurei, Night Kunoichi | The Lady of the Fifth Floor |
| 6-6 | The Pampered Paddock | Pampered Wagyu, Ashigaru Spearman | Grand Champion Marble (a cow) |
| 6-7 | The Lantern Bridge | Lantern Ghost, Mandarin Duckling | Lord Quackamoto of the Koi Pond |
| 6-8 | The Hall of a Thousand Mats | Oni Brute, Night Kunoichi | Akaoni, the Doorman |
| 6-9 | The Inner Gate | Moonblade Samurai, Crow Tengu | The Seventh Samurai |
| 6-10 | The Sleeping Shogun | Moonblade Samurai, Night Kunoichi | Shogun Kagemori, the Sleeping Blade (floor boss) |

## Monster templates each scene needs (TowerEnemy.Model / TowerBoss.Model)

- Tower_CastleTown: **sam-ashigaru**, df-wraith (51, boss **sam-ashigaru** at 2.3); home-cow, **sam-ashigaru** (56, boss home-cow at 3.5)
- Tower_Gardens: home-bunny, ironhill-lord-quackers (52, boss home-bunny at 4.9); df-wraith, ironhill-lord-quackers (57, boss ironhill-lord-quackers at 1.5)
- Tower_Dojo: **sam-kunoichi**, kyojin-samurai (53, boss kyojin-samurai at 2.3); **sam-oni**, **sam-kunoichi** (58, boss **sam-oni** at 2.4)
- Tower_CastleWalls: **sam-tengu**, **sam-ashigaru** (54, boss **sam-tengu** at 2.4); kyojin-samurai, **sam-tengu** (59, boss kyojin-samurai at 2.4)
- Tower_Pagoda: ravebridge-tormented-soul, **sam-kunoichi** (55, boss ravebridge-tormented-soul at 2.6)
- Tower_Tenshu: kyojin-samurai, **sam-kunoichi** (60, boss kyojin-samurai at 2.8)
- Gates on the floor mix a layout's reached parts, so each scene needs every model of both its parts (as listed).
- The Mandarin Duckling is ironhill-lord-quackers at scale 0.4 (TowerEnemy.Scale): the template is the plain model.

### NEW models (bold above): four enemy templates the game has to make

Made the way `tools/dark-fortress/dark-fortress-enemies.cs` made the df- ones. None of them exists yet.

| Key | Used as | Model to make it from | Look |
|---|---|---|---|
| sam-ashigaru | Ashigaru Spearman; the guardian Tax Collector Goro | Assets/Synty/PolygonSamuraiEmpire, `SM_Chr_Soldier_Male_01` | a foot soldier with a spear and a flat helmet |
| sam-kunoichi | Night Kunoichi (quick melee) | Assets/Synty/PolygonSamuraiEmpire, `SM_Chr_Kunoichi_01` | a ninja in dark cloth; `SM_Chr_Shinobi_01` could be mixed in for variety |
| sam-tengu | Crow Tengu (magic: wind); the guardian Karasu | Assets/Synty/PolygonSamuraiEmpire, `SM_Chr_Tengu_Male_01` | the long-nosed crow spirit; a caster like df-wraith |
| sam-oni | Oni Brute (melee, slow, heavy); the guardian Akaoni | Assets/PolygonFantasyRivals, `Character_BR_RedDemon_01` | a red oni with a club if the pack has one that fits its hand |

Optional fifth: the shogun is kyojin-samurai at 2.8 in the definitions. A look of his own (`SM_Chr_Samurai_Male_03` or
`SM_Chr_Nobility_Male_01` in armor) under a key "sam-shogun" would suit the floor boss better; tell the server side and
it is a one-word change (TowerBoss.Model of part 60). The Fantasy Rivals demon is on the big rig: check it animates with
the enemy controller, as for floor 5's golems.
Boss taunts: rerun `tools/tower/tower-boss-taunts.cs` with sam-ashigaru, sam-tengu and sam-oni added; the other boss
models of the floor are in its list already.

`TowerBossFx.DustColor` takes the floor's biome, here "castle": it knows "ice" only and gives every other floor its brown
dust, which is fine here.

## Town people (scene object keys)

daigo (Gatekeeper Daigo, chain "gatepass", sigil asker; he stands by a great closed gate at the town's upper end),
oolong (Tea Master Oolong, chain "teatime"; a tea house that leans), mochi (Mochi, a rice cake seller's granddaughter,
chain "luckycat"; the shop window where a cat sits very still is the chain's whole joke, so the cat wants to be a prop:
out of the window until the chain ends would be best, in it always is fine), sumire (Madam Sumire, keeper of the
Sleeping Carp bathhouse, no chain). Models: Assets/Synty/PolygonSamuraiEmpire (`SM_Chr_Soldier_Male_01` or a samurai for
Daigo, `SM_Chr_Nobility_Male_01` for Oolong, `SM_Chr_Generic_Female_01` scaled down for Mochi, `SM_Chr_Geisha_01` or
`SM_Chr_Noble_Female_01` for Sumire).

The town: a hot spring village on the slope under the castle: steaming pools between rocks, a bathhouse, a tea house,
a row of shops with paper lanterns, cherry trees, the castle's gate above. Kyo island has the game's onsen: this one
should not look like it (a village street with baths behind it, not one big bath).

Objectives on the parts name these askers: mochi (mochi mallets 52, rice 53), daigo (roof tiles 54, lost sandals 58, the
sigils 55 and 60), oolong (tea 55, cedar 59), sumire (grooming brushes 56, fish 57).

## Localization.cs (then rerun tools/website/export-quest-texts.py so RavenNest's GameTexts.cs has them)

Chains follow the existing keys: UI_CHAIN_<KEY>, _1 to _5, _END, _THANKS, UI_CHAIN_<KEY>_WRONG for a riddle step, and
UI_TITLE_<KEY>. None of these keys exists in Localization.cs today (checked).

gatepass (steps: tower kills 160, Ashigaru Spearmen 60, deliver 20 Salmon, a tower boss clear, talk):
- UI_CHAIN_GATEPASS = "Forty years at the gate"
- UI_CHAIN_GATEPASS_1 = "An old soldier stands very straight beside a very large gate. 'Gatekeeper Daigo. Forty years I have guarded this gate. From out here. I have never once been through it. Go up and fight a while, and tell me what is in there.'"
- UI_CHAIN_GATEPASS_2 = "'Spearmen. Of course. They were boys when I was posted. Sixty of them, please. Tell them Daigo says to stand up straight.'"
- UI_CHAIN_GATEPASS_3 = "'Forty years of rice balls. The same rice ball, I sometimes think. Bring me twenty cooked salmon and I will tell you a secret about the gate.'"
- UI_CHAIN_GATEPASS_4 = "'The secret is that it is not locked. It never was. Nobody ordered me to open it. Be there when your stream beats one of the tower's bosses, and tell me it can be done.'"
- UI_CHAIN_GATEPASS_5 = "'Come back to the gate. I have decided something.' (!tower talk daigo in Mistwillow)"
- UI_CHAIN_GATEPASS_END = "Daigo puts one hand on the gate and pushes. It swings open without a sound. He looks through for a long moment, nods, and closes it again. 'Good. Now I know.' He slides the ring off his thumb. 'An archer's ring. I never loosed an arrow. You will.'"
- UI_CHAIN_GATEPASS_THANKS = "Daigo still guards the gate. He leaves it open on Tuesdays now."
- UI_TITLE_GATEPASS = "the Gate Crasher"

teatime (steps: Gathering 90 rounds, answer 1, Moon Rabbits 45, deliver 20 Chamomile, talk):
- UI_CHAIN_TEATIME = "The perfect cup"
- UI_CHAIN_TEATIME_1 = "A very calm man is whisking a very small bowl. 'Tea Master Oolong. I am making the perfect cup. I have been making it for some years. Gather me leaves, anywhere they grow. Take your time. I have.'"
- UI_CHAIN_TEATIME_2 = "'While it steeps. I am poured but I am not rain, I am hot but I am not fire, I am taken and nobody misses me. What am I? 1) Tea 2) A roof tile 3) Advice'"
- UI_CHAIN_TEATIME_WRONG = "Oolong smiles at you for a very long time. 'No. Sit. Think. There is no hurry.'"
- UI_CHAIN_TEATIME_3 = "'The moon rabbits pound my tea leaves into rice cakes. I am at peace with this. I would be more at peace with forty-five fewer rabbits.'"
- UI_CHAIN_TEATIME_4 = "'Chamomile. Twenty flowers. For me, not for the tea. The rabbits came back.'"
- UI_CHAIN_TEATIME_5 = "'It is ready. Come and sit.' (!tower talk oolong in Mistwillow)"
- UI_CHAIN_TEATIME_END = "Oolong pours one cup, looks at it, and pours it out on the moss. 'Almost.' He seems delighted. He hangs a jade tea leaf round your neck. 'For patience. I have plenty left over.'"
- UI_CHAIN_TEATIME_THANKS = "Oolong is on cup nine thousand and four. He says this one has promise."
- UI_TITLE_TEATIME = "the Tea Taster"

luckycat (steps: Crow Tengu 40, answer 2, deliver 25 Raw Salmon, a tower boss clear, talk):
- UI_CHAIN_LUCKYCAT = "The cat in the window"
- UI_CHAIN_LUCKYCAT_1 = "A girl with flour on her nose points at an empty shop window. 'Our lucky cat is gone! It sat right there and waved. Without it nobody comes in. The tengu take things that wave at them. Go and ask them. Hard.'"
- UI_CHAIN_LUCKYCAT_2 = "A tengu looks down its nose at you. It is a long way. 'We did not take your cat. Riddle. What waves all day and never says hello? 1) A flag 2) A lucky cat 3) A tax collector'"
- UI_CHAIN_LUCKYCAT_WRONG = "The tengu sighs down the whole length of its nose. 'Wrong. And you were doing so well.'"
- UI_CHAIN_LUCKYCAT_3 = "The tengu say the cat walked out by itself. Porcelain cats do not walk. Mochi says to leave fish out anyway: twenty-five raw salmon. It was a very lucky cat."
- UI_CHAIN_LUCKYCAT_4 = "The fish are gone and there are paw prints in the flour. Be there when your stream beats one of the tower's bosses: if the castle is quiet, perhaps it will come home."
- UI_CHAIN_LUCKYCAT_5 = "Something is sitting in the shop window again. Go and see Mochi. (!tower talk mochi in Mistwillow)"
- UI_CHAIN_LUCKYCAT_END = "The cat is back in the window, one paw raised, perfectly still. It blinks. Mochi's grandmother has dusted it every morning for thirty years and never once checked that it was porcelain. Mochi takes a small one off the shelf for you. 'This one is porcelain. I think.'"
- UI_CHAIN_LUCKYCAT_THANKS = "The cat in the window waves at you. Slowly. Mochi says it only does that for people it likes."
- UI_TITLE_LUCKYCAT = "the Lucky"

Town talk (three lines each, the innkeeper five, the last three of hers about the others):
- UI_TOWN_DAIGO_1 = "Forty years, and nobody has attacked this gate. I like to think that is my doing."
- UI_TOWN_DAIGO_2 = "The tengu drop roof tiles on me. I keep count. Two thousand and six."
- UI_TOWN_DAIGO_3 = "I was told to guard it until relieved. I have not been relieved."
- UI_TOWN_OOLONG_1 = "Sit. The water is not ready. The water is never ready. That is the lesson."
- UI_TOWN_OOLONG_2 = "A rabbit drank from my good bowl this morning. I breathed in. I breathed out. I moved to a taller table."
- UI_TOWN_OOLONG_3 = "The lady in the pagoda takes her tea at dusk. One sugar. Do not stay to chat."
- UI_TOWN_MOCHI_1 = "Rice cakes! Fresh! Grandmother pounded them this morning. The rabbits pounded the other half."
- UI_TOWN_MOCHI_2 = "Do not pet the cat in the window. It is porcelain. It also bites."
- UI_TOWN_MOCHI_3 = "Grandmother says the mochi is not a lie. I do not know why she says that."
- UI_TOWN_SUMIRE_1 = "Welcome to the Sleeping Carp. Wash before the bath, not in it. There is a sign. There are three signs."
- UI_TOWN_SUMIRE_2 = "The water comes up hot from the forge below. I send the dwarves a thank you note every year. They send back a bill."
- UI_TOWN_SUMIRE_3 = "Daigo has not sat down in forty years. I keep a stool by the gate anyway. One day."
- UI_TOWN_SUMIRE_4 = "Master Oolong has been making one cup of tea since I was a girl. I have never seen him drink any."
- UI_TOWN_SUMIRE_5 = "Mochi thinks the shop cat is made of porcelain. So does her grandmother. I have seen it yawn."

Easter eggs on the floor, for docs/easter-eggs.md if kept: The Seventh Samurai ("the other six retired"), Sensei Iwao's
"Wax on. Wax off. Lights out.", the rabbit in the moon pounding rice cakes, "the mochi is not a lie", Lord Quackamoto,
Tax Collector Goro's hundred years of interest, the oni doorman ("NO SHOES ON THE MATS"), and the bathhouse heated by
floor 5's forge.

Also by the towns' pattern in the game (not visible from RavenNest): the town's and band's entries wherever the other
towns are listed by name (Localization.cs, MusicLibrary / MusicManager / MusicLibraryBuilder, TowerWaterfall),
`tools/tower/layouts/review.json`.

## New items (server makes them at start; the game needs icons, and a model if one is ever shown)

- Daigos Thumb Ring (ring, 80 of every aim and power, armor 50; +3% fire damage, 8% poison resistance, 5% power for every style)
- Oolongs Jade Charm (amulet, 80s, armor 54; 12% poison resistance, 5% power)
- Beckoning Cat (quest item, like the Rubber Duck, Woollys Bell, the Lucky Whisker and Pebbles Pebble)
- The Moon Sigil wants an icon beside the other floors' sigils (it is an objective's count, not an item).

## Music wishes

- The floor's parts: koto and shakuhachi over slow taiko, quiet and a little eerie (a castle where everyone is waiting);
  a faster one with more drums for the dojo and the pagoda if there is room for two.
- Mistwillow: a gentle shamisen or koto tune with water in it, the calmest of the towns.
- Shogun Kagemori: the floor bosses' song as it is; big taiko on top would suit him.
- Until then: Kyo's music fits the floor (the island's own samurai and onsen), and the night's song the town.

## Numbers (the simulator, five fresh synced players; "tower 400" and "tower tune 300")

- Parts: 23, 22, 21, 24, 22, 24, 20, 28, 23 and 28 minutes (233 for the floor, 23 on average).
- Mini bosses: five win 78, 69, 78, 68, 71, 69, 70, 66 and 70%; the floor boss 91%. Ten or thirty win every fight in
  the simulator. Two players win only 33 to 54% on the first five guardians (78% and more on the last four, 100% on the
  shogun); nothing was tuned for two.
- **The floor has a step in the middle.** Up to its fifth part the sync level (746 to 796) wears the sets of levels 700
  and 750, which hardly rise, and the guardians' edges are 0.7 to 0.85. From the sixth part it reaches the sets of levels
  800, 825 and 850, and the simulator's five make about a third more kills a minute on the parts whose monsters are at
  the part's level or under it (the cows and soldiers of 6-6, the ghosts and ducklings of 6-7, the shogun's hall): 31 to
  34 a minute where the first five parts make 25. So 6-6, 6-7 and 6-10 ask for more kills (805, 660 and 870) and their
  guardians have edges of 1.0 to 1.25. Much of that jump is a blow fewer for each monster, which a real group with
  crits and mixed gear will not hit as sharply: **these three parts are the first to measure with bots**, and their
  amounts the first to change if they run long.

## Owner's calls

- **Jewelry**: Daigos Thumb Ring and Oolongs Jade Charm follow the towns' step (now 80, with 5% power) and are the best
  ring and amulet in the game.
- **Guardians have no trophies**, and `Legendary.TowerFloor` is still 3: untouched, as on floors 4 and 5.
- **Poison at 35%** is my pick (floor 1's is 30%, floor 5's fire 40%). Easy to change (TowerBand.ElementShare).
- **Every gate of the floor is rank S**, as on floor 5 (S starts at level 600).
- **The shogun's look** (see the optional fifth model above), and whether "Sensei Iwao" with the wax line and "Lord
  Quackamoto" are the jokes you want up there.
- **To measure with a crowd in play**: every guardian with 30 or more; a part's length with five and with a crowd,
  6-6, 6-7 and 6-10 first; the dojo and the pagoda as gates; the Castle Walls layout, which the definitions call long
  and narrow (how a crowd spreads along it).
- The "taster" chain still ends at Galewharf's inn.

## Library

RavenNest.Combat changed (Tower.cs, Gates.cs): rebuild Release and copy RavenNest.Combat.dll into the game's
Assets/Libraries when the game should know floors 5 and 6. The local server is on an older build: a Debug build of
RavenNest.Blazor and a graceful restart for the server to know the floors, the chains and the items (I built and tested
RavenNest.Combat and its tests only, and compiled RavenNest.BusinessLogic into a scratch folder to check it).
The development step hook (`TowerApi.DevStepAsync`) reaches the new parts as it is: it clamps to `Tower.TopFloor`, now 60.
