# Floor 7 (the Starfall Court): what the GAME repo needs from the server-side definitions

Written by the definitions fork, 2026-12-15 (RavenNest fb1dc69e). Nothing here is done in the game repo yet.

The floor: an elven city of white stone in trees as tall as mountains, under a sky whose stars keep falling (the
Elven Realm pack, Assets/PolygonElvenRealm, unused anywhere so far). The elves went cold and strange when the first star
fell. Steps 61 to 70, levels 784 to 863. Ice, 35% of every blow; monsters resist ice 50% and are weak to lightning by
25% (and fire by 10%). Town: Glimmerroot. Sigil: Star Sigil. Floor boss: Queen Ilyvaine, the Last Star.

Why ice: cold starlight. It was last a floor's element on floor 2 (fifty parts below, the same gap floor 6 left after
floor 1's poison), and weak to lightning makes floor 3's storm gear pay again. Fire, poison and lightning were floors
5/4, 6/1 and 3.

## Scenes (names the server already uses)

| Layout | Area name | Kind | Parts (steps) | Rooms for gates (Gates.RoomLayouts) |
|---|---|---|---|---|
| Tower_SilverStair | The Silver Stair | open: white stairs and gatehouses winding up the first great tree | 7-1 (61), 7-6 (66) | no |
| Tower_Glade | The Moonlit Glade | open: pools, waterfalls, a hollow of silver leaves | 7-2 (62), 7-7 (67) | no |
| Tower_StarLibrary | The Star Library | rooms: reading halls and stacks | 7-3 (63), 7-8 (68) | yes |
| Tower_BoughBridges | The Bough Bridges | open, long and narrow: stone bridges between the trees, high up | 7-4 (64), 7-9 (69) | no |
| Tower_Observatory | The Observatory | rooms: domes and telescope halls | 7-5 (65) | yes |
| Tower_StarThrone | The Starfall Throne | open boss place: a throne at the top of the highest tree, open sky | 7-10 (70) | no |
| Tower_Glimmerroot | town, key "glimmerroot" | a village in the roots of a great silver tree (built 2026-12-15, people in) | | |

If a layout ends up with or without a TowerRoute other than above, change `Gates.RoomLayouts` in RavenNest.Combat/Gates.cs.

| Part | Name | Monsters | Guardian |
|---|---|---|---|
| 7-1 | The Silver Stair | Starwatch Sentinel, Starlight Wisp | Gatewarden Thessaly |
| 7-2 | The Moonlit Glade | Stardust Bunny, Ugly Duckling | The Ugly Duckling, Finally a Swan |
| 7-3 | The Star Library | Starfall Oracle, Moonshade Rogue | Archivist Quillon |
| 7-4 | The Bough Bridges | Starwyrm Hatchling, Starwatch Sentinel | Glimmerwing (a white dragon) |
| 7-5 | The Observatory | Starlight Wisp, Starfall Oracle | Astronomer Vesper, Who Saw It Coming |
| 7-6 | The Moo-n Meadow | Lunar Heifer, Starwatch Sentinel | The Cow That Jumped Over the Moon |
| 7-7 | The Wishing Falls | Starlight Wisp, Ugly Duckling | Comet, the Bunny Who Wished Too Hard |
| 7-8 | The Hall of Whispers | Moonshade Rogue, Silverleaf Knight | Nightblade Sylvara |
| 7-9 | The Highest Bough | Silverleaf Knight, Starwyrm Hatchling | Ser Aldaris, the Last Knight of Autumn |
| 7-10 | The Starfall Throne | Silverleaf Knight, Starfall Oracle | Queen Ilyvaine, the Last Star (floor boss) |

## Monster templates each scene needs (TowerEnemy.Model / TowerBoss.Model)

- Tower_SilverStair: eldara-elven-soldier, ravebridge-tormented-soul (61, boss eldara-elven-soldier at 2.3); home-cow, eldara-elven-soldier (66, boss home-cow at 3.5)
- Tower_Glade: home-bunny, ironhill-lord-quackers (62, boss ironhill-lord-quackers at 1.5); ravebridge-tormented-soul, ironhill-lord-quackers (67, boss home-bunny at 4.9)
- Tower_StarLibrary: **elf-oracle**, **elf-rogue** (63, boss **elf-oracle** at 2.3); **elf-rogue**, **elf-knight** (68, boss **elf-rogue** at 2.3)
- Tower_BoughBridges: ironhill-dragon-white, eldara-elven-soldier (64, boss ironhill-dragon-white at 1.2); **elf-knight**, ironhill-dragon-white (69, boss **elf-knight** at 2.4)
- Tower_Observatory: ravebridge-tormented-soul, **elf-oracle** (65, boss eldara-elven-soldier at 2.3, a caster)
- Tower_StarThrone: **elf-knight**, **elf-oracle** (70, boss **elf-queen** at 2.8)
- Gates on the floor mix a layout's reached parts, so each scene needs every model of both its parts (as listed).
- The Ugly Duckling is ironhill-lord-quackers at scale 0.4 and the Starwyrm Hatchling ironhill-dragon-white at 0.45
  (TowerEnemy.Scale): the templates are the plain models.
- Casters (Style Magic): Starfall Oracle, Starlight Wisp, Archivist Quillon, Astronomer Vesper and the queen.

### NEW models (bold above): four enemy templates the game has to make

Made the way `tools/tower/tower-monsters.cs` made floor 5's and 6's (sam-ashigaru and the rest). None of them exists yet.
All four come from `Assets/PolygonElvenRealm/Prefabs/Characters` (the pack's characters: Commoner Female/Male, King,
Knight, Nobility, Priestess, Queen, Rogue Female, Scholar, Soldier Female/Male; attachments such as elf ears, helmets
and tiaras are in Characters/Attachments).

| Key | Used as | Prefab | Look |
|---|---|---|---|
| elf-knight | Silverleaf Knight (melee, heavy); the guardian Ser Aldaris; the queen's helpers | `SM_Chr_Knight_Male_01` | a knight in silver plate; give it a sword from Prefabs/Weapons |
| elf-rogue | Moonshade Rogue (quick melee, 0.9 s); the guardian Nightblade Sylvara | `SM_Chr_Rogue_Female_01` | a hooded rogue with daggers or a short blade |
| elf-oracle | Starfall Oracle (magic: ice); the guardian Archivist Quillon | `SM_Chr_Priestess_Female_01` | a priestess caster, like df-necromancer / sam-tengu are casters |
| elf-queen | Queen Ilyvaine, the Last Star (floor boss, magic: ice) | `SM_Chr_Queen_Female_01` | the queen; a pale or icy tint on her would sell "the elves went cold" |

The elves should look cold: a frosty blue-white tint or glow on all four (and on the reused eldara-elven-soldier for the
Starwatch Sentinel only if it is cheap) reads better than the pack's warm colors. `SM_Chr_Soldier_Female_01` /
`SM_Chr_Soldier_Male_01` are spare if the game would rather give the Starwatch Sentinel its own look (key "elf-sentinel";
tell the server side, it is a one-word change of the Starwatch Sentinel's and Gatewarden Thessaly's Model).
Boss taunts: rerun `tools/tower/tower-boss-taunts.cs` with elf-knight, elf-rogue, elf-oracle and elf-queen added; the
other boss models of the floor are in its list already.

`TowerBossFx.DustColor` takes the floor's biome, here "elven": it knows "ice" only. The floor is ice-themed: give
"elven" the ice dust (pale, sparkly) if that is one line.

## Town people (scene object keys)

lirael (Warden Lirael, chain "silvergate", sigil asker; she stands by a great closed silver gate at the town's upper end,
the root of the court's tree), tobias (Tobias Sweep, chain "wishes"; a sweeper with a big broom, star jars on shelves
outside his hut), wren (Wren, a small girl, chain "starling"; little glowing stars in a basket or bowl beside her are the
chain's joke), hollyhock (Mother Hollyhock, keeper of the Lantern Root inn, no chain; lanterns in every window).
Models: Assets/PolygonElvenRealm/Prefabs/Characters (`SM_Chr_Soldier_Female_01` or `SM_Chr_Knight_Male_01`-style armor
for Lirael, an elf: the one warden who stayed warm, so the WARM colors, not the cold tint; `SM_Chr_Commoner_Male_01` for
Tobias; `SM_Chr_Commoner_Female_01` scaled down for Wren; `SM_Chr_Commoner_Female_01` or `SM_Chr_Nobility_Male_01`'s
female counterpart for Hollyhock). Tobias, Wren and Hollyhock are village folk (they can be human or elf; elf ears from
Characters/Attachments make them elves).

The town: a village among giant tree roots at the foot of the first great tree, where fallen stars come down: little
glowing stars in the moss, swept into piles by the paths, star jars and lanterns everywhere, houses of the pack's white
stone and wood tucked between roots, the silver gate up the trunk. Night sky with shooting stars overhead if the game
can do that cheaply (TowerPlace already has ambience hooks).

Objectives on the parts name these askers: hollyhock (star lanterns 62, runaway spoons 66, fish 67), tobias (starmoss 63,
silverwood 65), wren (lost starlings 64), lirael (overdue books 68, silver ore 69, the sigils 65 and 70).

## Localization.cs (then rerun tools/website/export-quest-texts.py so RavenNest's GameTexts.cs has them)

Chains follow the existing keys: UI_CHAIN_<KEY>, _1 to _5, _END, _THANKS, UI_CHAIN_<KEY>_WRONG for a riddle step, and
UI_TITLE_<KEY>. None of these keys exists in Localization.cs today (checked).

silvergate (steps: tower kills 180, Silverleaf Knights 60, deliver 25 Bread, a tower boss clear, talk):
- UI_CHAIN_SILVERGATE = "The wrong side of the gate"
- UI_CHAIN_SILVERGATE_1 = "An elf in silver armor stands at attention before a closed silver gate. 'Warden Lirael. When the first star fell, the court went cold and locked this gate. I was outside it, on duty. I am still on duty. Go up and fight a while, and tell me what they have become.'"
- UI_CHAIN_SILVERGATE_2 = "'Knights. My knights. They were not always like this. Sixty of them, please, and gently if you can. You cannot. I know.'"
- UI_CHAIN_SILVERGATE_3 = "'Four hundred years of guarding a gate makes a warden hungry. Elves bake waybread that keeps a century. I ate it all. Twenty-five loaves of any bread will do.'"
- UI_CHAIN_SILVERGATE_4 = "'Be there when your stream beats one of the tower's bosses. If the court can be beaten, perhaps it can be warmed.'"
- UI_CHAIN_SILVERGATE_5 = "'Come to the gate. I have decided something.' (!tower talk lirael in Glimmerroot)"
- UI_CHAIN_SILVERGATE_END = "Lirael takes off her ring of office and turns it over in her fingers. 'Four hundred years I wore this for a court that locked me out. I would rather it went up the tree with someone who is coming back down.' She puts it in your hand. It is cold for a moment, then warm."
- UI_CHAIN_SILVERGATE_THANKS = "Lirael still stands at the gate. She has started knocking."
- UI_TITLE_SILVERGATE = "the Gate Warden"

wishes (steps: Woodcutting 90 rounds, answer 2, Starlight Wisps 45, deliver 40 Resin, talk):
- UI_CHAIN_WISHES = "Swept up wishes"
- UI_CHAIN_WISHES_1 = "A man with an enormous broom is sweeping glowing pebbles into a pile. 'Tobias Sweep. Stars fall, I sweep. Every one has a wish stuck to it, and the brooms wear out something awful. Cut me some wood for handles, would you?'"
- UI_CHAIN_WISHES_2 = "'A riddle, while I sweep. I fall but never land hurt, I am made but never built, and the more of me there are, the fewer come true. What am I? 1) A star 2) A wish 3) A roof tile'"
- UI_CHAIN_WISHES_WRONG = "Tobias leans on his broom. 'Close. Not that close. Have another go.'"
- UI_CHAIN_WISHES_3 = "'The wishes nobody came back for go strange. They drift about as wisps, wishing at people. Forty-five of them should be put to rest. Kindly. Ish.'"
- UI_CHAIN_WISHES_4 = "'I keep the good wishes in jars, sealed with resin so they do not get out. The jars have started to argue. Forty resin, please, before they wish something.'"
- UI_CHAIN_WISHES_5 = "'Come round. I found one with your name on it.' (!tower talk tobias in Glimmerroot)"
- UI_CHAIN_WISHES_END = "Tobias hands you a locket. Inside is a splinter of star with a wish stuck to it, folded small. 'Yours. Fell this morning. Do not read it, it will not come true if you read it.' He goes back to sweeping, humming."
- UI_CHAIN_WISHES_THANKS = "Tobias sweeps. The jars on his shelf have stopped arguing. Mostly."
- UI_TITLE_WISHES = "the Wishkeeper"

starling (steps: Stardust Bunnies 40, answer 1, deliver 20 Lavender, a tower boss clear, talk):
- UI_CHAIN_STARLING = "The smallest star"
- UI_CHAIN_STARLING_1 = "A girl is holding a basket of tiny glowing stars and counting them, again. 'I'm Wren. I adopt the little ones that fall. Pip is missing. Pip is the smallest. A bunny ate him, I know it. Bunnies eat sparks. Go and ask the bunnies. Hard.'"
- UI_CHAIN_STARLING_2 = "A stardust bunny hiccups a spark at you. You ask it a question. It asks you one back. 'What twinkles, hums, and is far too small to be up this late? 1) Pip 2) A firefly 3) A lantern'"
- UI_CHAIN_STARLING_WRONG = "The bunny hiccups another spark, disappointed. That was not it."
- UI_CHAIN_STARLING_3 = "The bunnies did not eat Pip. They are hiding him, because he is warm and they are cold. Wren says lost stars come home to the smell of lavender: twenty sprigs on the windowsill."
- UI_CHAIN_STARLING_4 = "Something small is humming under the windowsill. Be there when your stream beats one of the tower's bosses: if the court is quiet, Pip might come out."
- UI_CHAIN_STARLING_5 = "There is a glow in Wren's basket again. Go and see her. (!tower talk wren in Glimmerroot)"
- UI_CHAIN_STARLING_END = "Pip is back in the basket, humming, and three bunnies are asleep around it. Wren lets them stay. She picks a star out of the basket and closes your hand around it. 'For you. It isn't Pip. It's Pip's friend. It'll come when you're sad.'"
- UI_CHAIN_STARLING_THANKS = "Wren's basket hums. There is a bunny in it now. Nobody has told her."
- UI_TITLE_STARLING = "the Starlit"

Town talk (three lines each, the innkeeper five, the last three of hers about the others):
- UI_TOWN_LIRAEL_1 = "The gate is locked from the inside. I have checked. I check every hour."
- UI_TOWN_LIRAEL_2 = "The queen used to wish on a star every night. Then they started falling. She took it personally."
- UI_TOWN_LIRAEL_3 = "I am the only warm elf left. Hollyhock says it is all the soup."
- UI_TOWN_TOBIAS_1 = "Mind your feet. That one's still hot. That one's a wish. That one's a snail."
- UI_TOWN_TOBIAS_2 = "Seventeen brooms this year. The stars do not care where they land."
- UI_TOWN_TOBIAS_3 = "I don't read the wishes. Except the funny ones. Most of them are about cake."
- UI_TOWN_WREN_1 = "This one's Twinkle and this one's Sir Hums-a-Lot and this one bites."
- UI_TOWN_WREN_2 = "If you find a little star, don't step on it. Bring it to me. I have a basket."
- UI_TOWN_WREN_3 = "Grown-ups say stars are far away. Grown-ups haven't been to Glimmerroot."
- UI_TOWN_HOLLYHOCK_1 = "Welcome to the Lantern Root. Soup's on. Soup is always on."
- UI_TOWN_HOLLYHOCK_2 = "A star came down the chimney once. Best soup I ever made. Do not ask what was in it."
- UI_TOWN_HOLLYHOCK_3 = "Lirael has not sat down in four hundred years. I keep a chair warm by the gate for her anyway."
- UI_TOWN_HOLLYHOCK_4 = "Tobias says he does not read the wishes. He reads every single one. He cries at the sad ones."
- UI_TOWN_HOLLYHOCK_5 = "Wren has forty stars in that basket and a bunny. She thinks I do not know about the bunny."

Easter eggs on the floor, for docs/easter-eggs.md if kept: the cow that jumped over the moon ("It was a SMALL moon")
and the runaway spoons (the dish ran away with the spoon), the Ugly Duckling who is finally a swan, Comet the bunny who
wished too hard, Archivist Quillon's four hundred year overdue fine (and Lirael's overdue books on 7-8), Ser Aldaris
holding a bridge "until the last leaf fell" from an evergreen, Astronomer Vesper who saw it coming but not the part where
it hurts, the wishes about cake.

Also by the towns' pattern in the game (not visible from RavenNest): the town's and band's entries wherever the other
towns are listed by name (Localization.cs, MusicLibrary / MusicManager / MusicLibraryBuilder, TowerWaterfall),
`tools/tower/layouts/review.json`, the cutscene poses (`Cutscene/Arrival`) and TitleColor for the new town, the climber
titles for floor 7 (the game named floors 4-6 climber_8 to climber_13: climber_14 "the Stargazer"? and climber_15
"the Bane of Ilyvaine" would follow; then the website's GameTexts), and the floor advice lines (!tower info, the panel's
floor map) which read TowerBand.WeakTo: lightning here.

## New items (server makes them at start; the game needs icons, and a model if one is ever shown)

- Liraels Silver Band (ring, 92 of every aim and power, armor 58; +3% lightning damage, 8% ice resistance, 6% power for every style)
- Tobias Star Locket (amulet, 92s, armor 62; 12% ice resistance, 6% power)
- Pocket Star (quest item, like the Rubber Duck, Woollys Bell, the Lucky Whisker, Pebbles Pebble and the Beckoning Cat)
- The Star Sigil wants an icon beside the other floors' sigils (it is an objective's count, not an item).

## Music wishes

- The floor's parts: harp and strings with a choir far off, slow and cold and beautiful, a little sad (a court watching
  its stars go out); something with more pulse for the library and the observatory if there is room for two.
- Glimmerroot: a warm music box or harp lullaby, the coziest of the towns.
- Queen Ilyvaine: the floor bosses' song as it is; a choir on top would suit her.
- Until then: Eldara's music fits the floor (the island's own elves), and the night's song or a calm one the town.

## Numbers (the simulator, five fresh synced players; "tower 400" and "tower tune 300")

- Parts: 23, 22, 21, 23, 23, 23, 23, 26, 23 and 27 minutes (234 for the floor, 23 on average, as floor 6).
- Mini bosses: five win 82, 76, 80, 71, 79, 65, 66, 76 and 69%; the floor boss 94% (floor 5's 93%, floor 6's 91%).
  Ten or thirty win every fight in the simulator. Two players win 36 and 46% on 7-3 and 7-4 and 79 to 98% on the rest;
  nothing was tuned for two.
- **The floor has a step in the middle, like floor 6.** From its fifth part the sync level reaches the sets of levels
  875 to 925 and the simulator's five make 33 to 38 kills a minute where the first four parts make 25. So 7-5 to 7-9 ask
  for more kills (550 since 2026-12-15, was 840; then 760, 815, 875 and 775) and their guardians' edges are 0.9 to 1.25. The last part's knights and
  oracles bring it back to about 25 a minute (670 kills). As on floor 6, **7-5 to 7-9 are the first to measure with bots**
  and their amounts the first to change if they run long.
- The queen is a caster (Style Magic) with power 0.8 and edge 0.7 (the lowest edge the tests allow): with the shogun's
  numbers five fresh players beat her only half the time, because her ice blows hit everyone's weak spot. Her fight is
  3.6 minutes for five in the simulator (the shogun's 2.7).
- The gathers on 7-5, 7-7 and 7-9 (980, 920 and 880) are larger than floor 6's because a gather has to be more than the
  part's kills bring in (the tests' rule), and those parts ask for more kills.

## Owner's calls

- **Jewelry**: Liraels Silver Band and Tobias Star Locket follow the towns' step (now 92, with 6% power) and are the best
  ring and amulet in the game.
- **Ice at 35%** is my pick (floor 2's is 30%). Easy to change (TowerBand.ElementShare).
- **Every gate of the floor is rank S**, as on floors 5 and 6.
- **The floor boss is a caster**: the first floor boss on magic. If her spells look wrong in play, make her melee and the
  server side sets PowerScale back near the shogun's (1.15) with edge 0.8; the simulator gave five 51% then, so that
  wants a lower power too.
- **The elves' cold look**: tint the four new models frosty, or not.
- **To measure with a crowd in play**: every guardian with 30 or more (the queen first: magic floor boss); a part's
  length with five and with a crowd, 7-5 to 7-9 first; the star library and the observatory as gates; the Bough Bridges
  layout, which the definitions call long and narrow (how a crowd spreads along it).

## Library

RavenNest.Combat changed (Tower.cs, Gates.cs): rebuild Release and copy RavenNest.Combat.dll into the game's
Assets/Libraries when the game should know floor 7. The local server is on an older build: a Debug build of
RavenNest.Blazor and a graceful restart for the server to know the floor, the chains and the items (I built and tested
RavenNest.Combat and its tests only, and compiled RavenNest.BusinessLogic into a scratch folder to check it).
The development step hook (`TowerApi.DevStepAsync`) reaches the new parts as it is: it clamps to `Tower.TopFloor`, now 70.
