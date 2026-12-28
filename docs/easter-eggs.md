# Easter eggs

Every silly thing hidden in Ravenfall, old and new: where it is, what makes it happen, how often, and what turns it
off. It is a developer document and spoils everything; players should find these themselves. When an area is
redesigned, keep its eggs (move them, do not delete them) and add new ones; the owner loves them.

The new batch of 2026-11-23 (v0.9.7) lives in `Assets/Scripts/Game/Fun/` (game) and `OddFinds` /
`AchievementManager` (RavenNest). Most of it follows one setting:

**Settings > Game > World > Silly surprises** (`SettingsApplier.SillySurprises`, saved as `sillySurprises`, on by
default). Off hides the world scenes, stops the moments, Rob Boss's paintings and the special days. It is always off
in potato mode and with graphics off. Odd finds, item descriptions, `!use` lines, achievements, bottle notes and menu
tips are not visual and do not follow it.

Testing helpers:

- Debug menu (right side, editor): **April Fools: by date / ON / OFF** cycles `SillySurprises.ForceAprilFools`.
- `SillySurprises.TestDay = new DateTime(2026, 11, 13)` (from an eval) shows a day's world scenes (Friday the 13th).
- `SillySurprises.Trigger("ow" | "rock" | "slap" | "nap" | "brrr" | "arr")` plays a moment now.
- `RobBossPainter.PaintNow(null | "view" | "player" | "woodcutter" | "clucksworth" | "chickens" | "lady" | "monkeys" | "hair")`.
- **Ravenfall > Mute Chat In Play Mode** (editor menu, per machine) sets `AdminControlData.NoChatBotMessages` when the
  scripts load for play mode, before the scene and the sign in, so a test cannot leak to the real Twitch chat.
- Captures used while placing the scenes: `docs/mockups/easter-eggs-*.png`.

## Placed in the world (since 2026-11-23)

Made by `tools/easter-eggs/world-gags.cs` into the local prefab `Assets/Resources/EasterEggs/World Gags.prefab`
(Resources is not in git, like every prefab: rerun the tool on a new machine). `SillySurprises` puts it in the world
when the game starts, so **MainWorld is never changed**. Each scene is a `WorldGag` (key, optional day, optional
island to hide with); its signs are `TextMeshPro` on a standing sign board and take their words from Localization
(`UI_GAG_SIGN_*`) when shown. Animals are the Low Poly Animated Animals pack (navmesh agents and missing scripts
taken off, `MonkeyVoice` answers their sound events, `SillyAnimalPose` holds a pose, culled when off screen). Static
otherwise; `SillyBob` gently bobs a floating thing while it is on screen.

| Key | Where | What |
|---|---|---|
| `ironhill-sheep-on-the-anvil` | Ironhill, the Dwarf Hold forge (the forge-master's anvil, 25, 5, 457) | A sheep standing on the anvil, and PLEASE DO NOT LEAVE SHEEP ON THE ANVIL. Pays off bottle note 18. |
| `home-seagull-sandwich` | Home, the shore by the fishing spot (121, -3, 79) | DO NOT FEED THE SEAGULLS, with a seagull sitting on top next to its stolen sandwich. Bottle notes 9, 10, 13. |
| `away-wanted-left-boot` | Away, by the pirates' market (229, -2, -288) | WANTED: ONE LEFT BOOT. REWARD 3 COINS. ASK FOR THE CAPTAIN. Bottle note 16 and the Old Boot odd find. |
| `heim-skeleton-fisher` | Heim, the end of the north pier (-299, -2, -382) | A skeleton lying by his rod, BITING ANY MINUTE NOW. |
| `heim-fish-in-a-scarf` | Heim, the half barrel on the shore (-307, -2, -392) | A fish bundled up in three scarves. Bottle note 32 ("the fish there wear three"). |
| `kyo-quackers-in-the-onsen` | Kyo, the water by the hot spring (-551, -3.4, 67) | A little yellow duckling bobbing in the water: Quackers, "last seen floating past Kyo" (bottle note 19). |
| `ravebridge-no-cow-level` | Ravebridge, the cow field gate (-1590, 3, 1699) | THERE IS NO COW LEVEL. Under the Ravebridge island object, so it hides with the island. |
| `home-friday-13th-black-cat` | Home, the town hall square (-15, 8, -120), **Friday the 13th only** | A black cat staring at you, and BAD LUCK TODAY. PET THE CAT ANYWAY. |
| `home-april-king-clucksworth` | Home, in front of the town hall fountain (-20, 8, -118), **April 1st only** | King Clucksworth, a hen in a big crown, and ALL HAIL KING CLUCKSWORTH, KING OF EVERYTHING. |
| `Templates` (hidden) | none | The fish for the fish slap, the party hat and the traffic cone for April 1st. |

### At the tower's foot (since 2026-11-24)

Not in the World Gags prefab: they are part of the world tower's own scene (`Assets/Scenes/Tower/WorldTower.unity`,
made by `tools/tower/world/world-tower-build.cs`; docs/world-tower.md). Each is a `WorldGag` too, shown by `WorldTower`
with the same Silly surprises setting. The places are as the tower stands since it was moved south of Home the same
day (60, -700); they move with it.

| Key | Where | What |
|---|---|---|
| `tower-elevator-out-of-order` | The tower's entrance plaza, in the wall to the right of the great gate (about 30, 3, -598) | A little brass elevator door, 3 m high in the foot of a tower that vanishes into the clouds, its floor dial stuck at the bottom and its call button still glowing from being pressed. The sign beside it: OUT OF ORDER. PLEASE TAKE THE STAIRS. ALL OF THEM (`UI_GAG_SIGN_ELEVATOR`; the words are in the scene, and a translation is picked up when Localization has the field.) |
| `tower-ferry-timetable` | The stone landing at the head of the tower's pier (about 47, -2, -516), turned to whoever comes up from the boat | A sign board: FERRY TIMETABLE: WHEN SOMEONE ASKS FOR IT. ASK NICELY (`UI_GAG_SIGN_FERRY_TIMES`). It is the truth: the ferry only turns in to the tower's pier when a passenger is bound for it or someone waits there (docs/world-tower.md, "Visiting"). |

## Tributes and thank-yous (since 2026-12-03, v0.9.8.2a)

The owner, 2026-12-03: "a few more references to players that has been really helpful throughout the years", pranks
on RavenMMO, and "give back to all my patreons one way or another". Credited by Twitch name only; never an amount, and
never a Patreon name in public (the admin Patreon page is the only place those show).

**The ducks of the Starfall Court (floor 7, since 2026-12-15).** One small duck hides in five of its places and one in its town, part of the
places' own models (`tools/tower/blender/astra`), so not `WorldGag`s and always there. Places are x, z from the middle:

| Place | Where |
|---|---|
| The Bough Bridges | on the west rail by the arrival (-17, -88) |
| The Moonlit Glade | on the southwest pool (-20, -33) |
| The Starfall Throne | crowned, on Queen Ilyvaine's own cushion (0, 30) |
| The Silver Stair | in the middle canal (6, -6) |
| The Star Library | reading at the west desk of the boss room (-19.5, 6) |
| Glimmerroot | wearing a fallen star, in the sailboat by the pier, in the end nearest the shore |

**The ducks of the Sunken Fleet (floor 8, since 2026-12-26).** The same duck, in a brass diving helmet with a hose that goes
nowhere: one in every place and one in the town, put in by `tools/tower/tower-sea-ducks.cs` (model:
`tools/tower/blender/sea/DiverDuck.py`):

| Place | Where |
|---|---|
| The Ship Graveyard | in the rowboat by the arrival (-9, -92) |
| The Kelp Forest | on the pearl of the great clam (20, 24) |
| The Skull Cave | on a bench in the Song Cave (9, 70): the siren has one listener |
| The Sunken Port | in the dry fountain (-2, -11) |
| The Flagship | in a red chair at the captain's table (5, 80): the only guest who came |
| The Maelstrom | on the hat of the great skull over the captain's door |
| Saltlantern | afloat in the last puddle (31, -26) |

**The ducks of the Everlasting Noon (floor 9, since 2026-12-28).** The same duck on holiday: sunglasses, somebody's laurel
wreath and a rubber ring. Put in by `tools/tower/tower-noon-ducks.cs` (model: `tools/tower/blender/noon/Duck.py`):

| Place | Where |
|---|---|
| The Sun Steps | afloat in the fountain by the feast (23, -42) |
| The Vineyards | on the scarecrow's helmet (33, -74): it has stopped trying |
| The Baths | in the Quiet Pool (-3, 39), being quiet |
| The Forum | among the noses on the nose stall (39, -42), not for sale |
| The Senate | in a senator's empty seat in the chamber (15, 23) |
| The Colosseum | in the second row (33, 21): the only one who is not clapping |
| Longnoon | in a hammock (13, -33) |

**More of floor 9.** The scarecrow in the Vineyards wears a legionary's armor and has been promoted twice. Nine cups have been
emptied in a row next to the Vintner's press. Every hour on Longnoon's great sundial is twelve. On the Forum somebody sells
noses, genuine, from statues, all sizes, and one of the emperor's statues there is very small. In the emperor's gallery one
statue is only feet. The benches round Stheno's pool are full of people who were not quiet, and one of her snakes wears a
bath cap. A man in Longnoon sells sunscreen and is doing very well. In the field above the town three
sheep have given up on sleep and count people instead.

**The community's own in the tower towns.** People in the town scenes (the build scripts' `Person` lines, added to the
built scenes by `tools/tower/tower-add-tributes.cs`; `TowerNpc`s in `RavenNest.Combat/Tower.cs`; talk lines
`UI_TOWN_<KEY>_n`). Five have a quest chain (`QuestChains.cs`, `UI_CHAIN_<KEY>_*`) ending in a keepsake item and a
title:

| Person | Town | For | Chain | Keepsake | Title |
|---|---|---|---|---|---|
| Old Madgarou, keeper of the lamps | Mossgate, east lane | Madgarou | `lamplight`: 50 logs, 20 coal, 60 monsters | Madgarous Lantern | the Keeper of the Light |
| Lenszel | Rimeholt, facing the road in | Lenszel | `welcome`: 40 monsters, 40 herbs, a question with no wrong answer | Lenszels Lens | the Kindhearted |
| Trip the First, explorer | Galewharf | TripTheFirst (the early team) | `voyage`: visit Kyo, Heim, Away | Trips Compass | the Well-Traveled |
| Menidalf the Wandering | Galewharf, north gate | Menidalf (patron) | none: talk lines only | | |
| Dusty Dave, a ghostly archivist | Lingerwick, among his books | DustyDave961 (DumbDave961), who kept the wiki going | `archive`: three Ravenfall trivia riddles | Dusty Tome | the Well-Read |
| Cyber Joel, a human tinkerer among dwarves | Bellowsend | cyberjoel (patron) | none: talk lines only | | |
| RavenMMO, the retired judge (powdered wig) | Mistwillow, a bench in the steam | RavenMMO | `notacow`: "do I look like a cow?", 40 grass, 25 wheat | Powdered Wig | Friend of the Court |

**Admiral Ner's ship's log** (a tribute to Admiral_Ner, who reports more bugs than anyone, 2026-12-14): an island chain
begun anywhere with `!quest begin shipslog` (0.9.8.5+ clients only, `Chain.MinClient`), no town and no NPC. Sailing exp, sail to
Ironhill, Away (count the pirates) and Heim, 20 raw salmon for the galley, the floor 2 "is it a bug?" question (it is
always a bug), report at Home's pier. Gives the Admirals Spyglass (a scratch on the lens, he filed a report) and the
title Sky Navy Lookout.

Lenszels Lens is not only a keepsake: while anyone on a tower part carries one, the part's hidden things are found
25% sooner (`TowerManager.LensBoost`; more lenses do not add up). The keepsakes have `!use` lines (`OddThings`).

**The Midnight Clock** (for 7midnights, a patron): a haunted grandfather clock in Lingerwick's square, by the fountain
(`MidnightClock`, the Lingerwick build script and `tower-add-tributes.cs`). Every 4 to 8 minutes, while the camera is
within 70 m: BONG, BONG, BONG, "Midnight. Again." and every seventh time "Midnight! That makes seven tonight." Follows
the Silly surprises setting.

**Placed on Home** (World Gags prefab, `tools/easter-eggs/world-gags.cs`). These are thank-yous, not jokes, so they
have `WorldGag.Always` and show whatever the Silly surprises setting says:

| Key | Where | What |
|---|---|---|
| `home-madgarous-lantern` | Home's north-east shore (110, -3, 105), plaque at (104, -2, 99) | Madgarou's Lantern, a lighthouse (`LighthouseLamp`): its lamp lights at dusk and goes out in the morning, the beam turning over the sea; no light in potato mode or with graphics off. Plaque: MADGAROU'S LANTERN. FOR MADGAROU, WHO HAS KEPT THE LIGHT ON FOR US SINCE 2020. |
| `home-iron-and-wooden-cross` | The crossroads north of the bridge (28.6, 54.8) and (20.2, 46.2) | IRON CROSS: THIS WAY and WOODEN CROSS: THAT WAY. OR WAS IT THIS WAY? (for IronCrossorWoodenCross, a patron) |
| `home-fishing-boat-tj54` | Moored by the ferry dock (143.5, 57.2) | A fishing boat bobbing in the water, TJ54 painted on both sides (for TJ54, a patron) |
| `home-founders-wall` | The town hall plaza (-36, 8, -125) | The Founders' Wall: everyone on the thank-you list carved in rows under their tier (`PatronBoard`, Wall). It follows the town hall when a streamer moves it. |
| `tavern-thank-you-board` | Inside the tavern, the north-west corner; `InTavern`, so it hides and shows with the tavern's interior | The Thank You board (`PatronBoard`, Tavern: tier, names, "since YEAR", a heart for a patron today; pages turn every 15 s), and Thpathpa (a patron and an arena judge) sitting at his own table, with his own lines (`TavernNpc` Regular, `UI_TAVERN_THPATHPA_LINES`) |

**The thank-you list** (`PatronThanks`, RavenNest `GET api/patreon/thanks`): everyone who supports or has supported
Ravenfall on Patreon, by the Twitch name of their Ravenfall account, highest tier first, then the most support within
it. Never RavenfallOfficial, the global chat bot (`PatreonManager.NeverThanked`). Asked for 20 s into the session
and every 3 hours; a character that joins before the list comes is toasted when it does. A patron can take their name
off on the website's Patreon page.
When a patron's character joins from chat (not a restore, not a raid), once a session, the barkeep raises a toast while
the tavern is open ("A toast to {0}, who helps keep Ravenfall going! Cheers!", or "helped" for a former patron) and
"Cheers!" floats over them. The website's `/credits` page has the same list and the people who helped build Ravenfall.

**Pranks on RavenMMO** (he is not a cow):

- A rare moment, `moo` (`SillySurprises.Trigger("moo")`): a cow in a judge's wig turns up beside someone, says
  "Moo.", is asked "RavenMMO?", says "I am NOT a cow." and walks off.
- The arena (Battle Of Streamers): when Yreon fights Jeffrey, Yreon only wins 1 time in 50 (`YreonWins`). When he does,
  confetti, "I WON?!", and the judge (the cow) faints until the next battle. Setting gated.
- Bottle notes 49 and 50: "Dear finder. I am NOT a cow. Please inform the Cook. Signed, R." and its follow-up.
- Odd find: the **Gavel of RavenMMO** (half the farmers' odd finds). `!use gavel` or `!use cowbell` with none:
  "Somewhere, RavenMMO flinches."
- Hidden achievement `notthebell`, title "the Cowbell Thief": claiming the Ravebridge cows quest, which takes both
  cows' bells, RavenMMO's too.

**Smaller pieces:** the **Tripping Pebble** (half the gatherers' odd finds; Trip tripped over it first), **Grandmas
Cookies** (a cooking recipe at level 150 that never burns, for GrandmazC00kies), the Tyger Burning Bright pet's
description ("Named for Tyger, who kept Ravenfall's fire burning"), and a note on the wiki's front page crediting
DustyDave961.

## Rob Boss paints (since 2026-11-23)

`RobBoss` is the painter on the hill on Home (-91, 16, 128), standing at an easel whose canvas
(`RobBossPainting/Frame`) was blank. `RobBossPainter` (added at runtime, found by name) now paints on it:

- **When:** the first painting 2 to 4 minutes after the start, then every 9 to 16 minutes, only while the main camera
  is within 160 m (nobody would see it otherwise). The canvas keeps the last painting.
- **How:** he says one of ten lines in his own spirit (`UI_ROB_QUOTE_n`: "There are no mistakes here. Only happy
  little goblins."), the canvas goes blank and the picture appears dab by dab over 28 seconds, then the gallery card
  floats over it: `"Tree, Moments Before Bot123" by Rob Boss. 420 coins. Not for sale.` (`UI_ROB_GALLERY`, titles
  `UI_ROB_TITLE_<SUBJECT>_n`, a random price).
- **What:** a real snapshot: one render of a camera of its own at 576 x 768, shrunk to 288 x 384 and run through a
  painterly filter on the CPU (a Kuwahara oil paint smoothing, more color, fewer colors, warmth, canvas grain, a ragged
  bare rim), a few rows a frame. Subjects: the view from his hill, the player standing nearest to him (within 45 m),
  a woodcutter and the tree about to have a bad day, Sir Clucksworth (when the top town hall tier shows him), the
  screaming lady, the Mangrove monkey chief, and a self-portrait that is only his hair.
- **April 1st:** only chickens (King Clucksworth), when there is one to paint.
- **Off:** the Silly surprises setting (so potato mode and graphics off).

## Rare silly moments (since 2026-11-23)

`SillySurprises` plays one every 12 to 25 minutes (the first after 6 to 15), on the island the camera watches when
there is someone to pick there. Words over heads only (the effect words view, bold and outlined, stream readable); no
chat, no change to anyone's state. Off with the setting.

| Kind | What |
|---|---|
| `ow` | A woodcutter's tree says "Ow!", and a moment later the woodcutter says "Sorry!". |
| `rock` | A miner shouts "Rock and stone!" and up to three others on the island shout it back. |
| `slap` | A fish leaps out of the water, slaps a fisher ("Slap!") and drops back in. |
| `nap` | A pet out with its owner dozes: "Zzz", three times. |
| `brrr` | Someone on Heim shivers: "Brrr!". |
| `arr` | Talk Like a Pirate Day (September 19) only: someone says "Arr!". |

## Special days (since 2026-11-23)

By the streamer's own clock. All off with the setting.

- **April 1st** (the owner's favorite; force it with the debug menu button):
  - Big head mode: every character's head bone at 1.7 times its size.
  - Party hats and traffic cones on the enemies near the camera and on every pet out (checked every 5 seconds).
    Without help the hat is a guess (head bone, or the top front of the body, sized by height), which is off on
    cows (no head bone, so it floats) and chickens (too big). Fix one by hand: add a **Hat Fit** component to the
    enemy or pet prefab, set its Anchor to the head or neck bone, press "Show hat preview", move/turn/scale the
    preview hat in the scene view, then "Take values from preview" and save the prefab. "No Hat" skips it.
    Test with the debug menu's "April Fools" button.
  - King Clucksworth in front of the town hall (above), and Rob Boss paints only chickens.
  - Bottle notes are pranksters' (`UI_BOTTLE_APRIL_n`, 8 of them) instead of the server's note; the server's roll,
    the map chance and everything else stay as they are.
  - Item tooltips (the player details window) put a silly word in front of an item's name, the same one every time
    for that item: "Slightly Haunted Bronze Sword", "Gently Sneezed On Old Boot" (`UI_APRIL_ITEM_WORDS`).
  - One line of fake patch notes in chat, once a session, 10 minutes after April 1st starts in it
    (`MSG_APRIL_PATCH_NOTES`): "Patch notes 0.9.7.1: chickens now outrank players. Trees fight back on Thursdays...".
  - Older: an empty "1st of April" season object in MainWorld's `SeasonEventManager`, free for more.
- **Friday the 13th:** the black cat on the town hall square (above).
- **September 19 (Talk Like a Pirate Day):** the `arr` moment joins the others.
- **The birthday cake (since 2026-12-26, `BirthdayParty`, `BirthdayCake`):** the walking cake of the YouTube videos, before
  the town hall.
  - On the streamer's own birthday with their name on it. They set the day and month on the website's Town page; never a
    year, and it is only sent to their own game. No date, no cake.
  - On October 8 (the owner's) with ZERRATAR on it, in every game. A streamer born the same day gets their own instead.
  - It is as big as the birthdays the Ravenfall account has seen (`BirthdayCalendar.FirstYear`, shared with the server):
    a round for each year up to seven, then a little bigger each year. "Lv 365" times the year floats over it.
  - The name is in icing on the lowest band, in the fifth year and from the seventh, drawn in the game
    (`BirthdayParty.NameBand`, any script). The label over the cake has it every year.
  - A big toot when it appears and a small one every 10 to 15 minutes, as loud as the raid horn is set. With three players
    or more near it they wish it a happy birthday and blow the candles out. The last one comes back, always.
  - It looks for free ground round the town hall, so it follows a moved hall and keeps off what the streamer has built.
  - No reward and nothing in chat, the patch notes or the wiki: it is a surprise.
  - Test: `SillySurprises.TestDay = new DateTime(2027, 10, 8)`, and `BirthdayParty.Instance.WishNow()` for the candles.
    The prefab is made by Ravenfall's `BirthdayCakePrefab.Make`. Its sounds are not in the repository (ElevenLabs).
- Older, scene objects (`SeasonEventManager`): Halloween (October, Home's graveyard, witches, scarecrows and pumpkins),
  Christmas and New Year groups.

## Odd finds while gathering (since 2026-11-23)

Server rolled (`RavenNest.BusinessLogic.Game.OddFinds`, `ResourceTaskProcessor.GatherRound`): its own roll, apart
from the drop table, so it never replaces a real find, the Gathering tree and pets do not change it, and the website's
drop lists do not give it away. **1 in 3,000 gathering rounds** (a round is 10 seconds: about one in 8 hours), and
never two within **6 hours** for one character (kept in memory; a server restart forgets it). Worth 1 coin at the
vendor, tradable, never sold or crafted (`GameData.EnsureOddFinds`). The server tells the game (game event 61,
`OddFind`); the game shows "Found: Old Boot!" over the character (always, it is a real item) and says one line in chat
at most once every 10 minutes for the whole stream (`OddFindEventHandler.ChatEverySeconds`). Each counts for the hidden
`oddities` achievement.

| Item | Skill | Found line (chat) |
|---|---|---|
| Old Boot | Fishing (anywhere, at sea too) | "{player} reeled in an Old Boot. A left one. The Pirates of Away will want to hear about this." |
| Quackers | Fishing on Kyo (half the odd finds there) | "{player} fished up Quackers the rubber duck! Whoever sent that bottle can stop worrying now." |
| Pet Rock | Mining | "{player} mined out a suspiciously round rock and has decided to keep it as a pet." |
| Birds Nest | Woodcutting | "A Birds Nest fell out of the tree {player} was chopping. It is empty, apart from a note." |
| Lookalike Potato | Farming | "{player} dug up a potato that looks a bit like someone famous. Nobody can say who." |
| Very Good Stick | Gathering | "{player} found a Very Good Stick. Not just a good stick. A very good one." |

`!use <item>` says one of 3 or 4 lines (`UI_ODD_<KEY>_n` in `Localization.cs`, picked in `OddThings`); the item stays,
no server call. `!examine` shows the server's funny description. Icons: Old Boot, Pet Rock, Birds Nest and Very Good
Stick drawn with the Image Generator (IconForge); Quackers reuses the Rubber Duck icon and the Lookalike Potato the
Potato icon (it looks like a potato, which is the joke).

## !use lines for things that did nothing (since 2026-11-23)

`OddThings` in `UseItem`:

- The tower towns' keepsakes: the **Rubber Duck** ("Squeak. Ylva would be proud of you."), the **Holy Hand Grenade**
  ("...one, two, five! Three, sir! Three! ...nothing happens. Pip took the boom out, for safety.") and **Woollys
  Bell** ("Ding. Somewhere above the clouds, a sheep goes baa."), two lines each.
- Words that are no item: `!use xyzzy` ("Nothing happens."), `!use plugh` ("A hollow voice says: Fool."),
  `!use the force` / `force`, `!use head` / `your head` / `brain` ("{player} uses their head. Ow."),
  `!use cheats` / `hacks` ("Cheats on! Just kidding. The ravens saw that.").

## Funny item descriptions (2026-11-23)

Server item rows (`GameData.Entities.cs`, applied at start by `GetOrCreateItem`), seen with `!examine` and on the
website: Water, Mushroom, Salt, Sand, Cabbage (Nibbles), Eggs and Raw Chicken (Sir Clucksworth), Wheat, Tomato, Potato
(the Lookalike Potato), Paper and Vial (bottles), Logs, Raw Sprat (seagulls), Raw Puffer Fish, Ham Sandwich (seagulls),
Copper Ore, Tin Ore, Coal, Wood Plank, Abraxas Token. Older funny ones: Message in a Bottle, Treasure Map, Banana,
Mango, Golden Banana, Raw Anglerfish, Raw Sea Serpent, Holy Hand Grenade, Rubber Duck, Woollys Bell, Frostbeard Amulet.

## The honest woodcutter (since 2026-11-30)

The old fable, as a quest chain (`!quest begin honest`, docs/bonds-design.md): your axe slips into the hot spring on
Kyo, and the spirit of the spring rises holding an axe of solid gold. "Is this the axe you lost?" Then a silver one.
Then your own, "with your thumbprints on the haft". Say no, no, yes and it gives you all three ("You did not lie to
me, not even for gold"): the Golden Axe and the Silver Axe, and the title "the Honest". Claim the gold and "it sinks
with all three, yours too. The spring bubbles in a way that sounds a lot like laughing", and the chain is gone for a
day. The spirit is really there in the spring while it asks (Game/Fun/SpringSpirit.cs).

## Battle pet skills (since 2026-12-02)

| Pet | Skill | What it does |
|---|---|---|
| Lord Quackers (second evolution) | QUAAACK | Every enemy near is stunned for 2 s and takes 10% more damage for 6 s, "from deep, lasting confusion". The grown-up QUACK. |
| The goose (Horrible Goose) | HOOONK | Charges at everything near, wings out: they are hit and deal 20% less damage. The grown-up HONK. |

Defined in RavenNest.Combat `BattlePets.cs` (`SecondEvolutionSkill`). Older pet jokes: QUACK, HONK, Moo, Binky, Banana Toss.

## The winter festival (since 2026-12-05)

- **The snowman's riddle** in "The sleigh that fell": what do snowmen eat for breakfast? Frosted flakes. A wrong answer
  gets you a snowball in the face (one really flies at your character, from somewhere off to the side), and you may
  try again.
- **The thieves in tiny hats** took the presents, and the reindeer calf was asleep in the tavern all along, full of
  somebody's pie. Its nose glows (the Reindeer Calf pet).
- **The giant gingerbread man** decor piece, and snow that never falls on the mangrove island (it is tropical).
- **Snowballs** (`!snowball <name>`): now and then one hits a passing seagull instead, which is not pleased about
  it. Throw one at yourself and it goes straight up and comes down on your own head.

## Hidden achievements and titles

Counted on the server (`AchievementManager`), hidden on the website until earned, announced in chat as a secret
(`AchievementReachedEventHandler`):

| Key | How | Title |
|---|---|---|
| `wrong` | 5 wrong quest answers | the Confidently Wrong |
| `quitter` | 10 quests given up | the Quitter |
| `nibbled` | knocked out by Nibbles the Vicious, the tower's floor 1 bunny | the Bunny Snack |
| `treasure` | the rare find in a Treasure Map's treasure | the Treasure Hunter |
| `oddities` (new) | 5 odd finds while gathering | the Hoarder |
| `penpal` (new) | 25 Messages in a Bottle opened | zerratar's Pen Pal |

## Messages in bottles

`!use message in a bottle` (fished at sea, 2% a round, an hour apart): one of 53 notes (48 plus 5 rare) the server
picks and the game words (`UI_BOTTLE_NOTE_n`), or one bottle in eight a Treasure Map. Hidden from the `!use` help. Many
notes set up jokes placed in the world since: the sandwich-stealing seagull (Home), the left boot (Away), the sheep on
the anvil (Ironhill), the scarves on Heim's fish, Quackers off Kyo. Details: `docs/own-boats.md`, "Messages in bottles".

## Older eggs (keep them)

- **The screaming lady** (`ScreamingLady.cs`): turns to face the camera and screams when it comes close.
- **The QR code tapestry** on a wall.
- **The town hall, top tier** (2026-10-12 rebuild, `TownHall_Tier_5`): Sir Clucksworth (now "Sir Clucksworth the
  Dethroned", in a paper bag beside the fountain), Sir Honksworth the Crowned (a goose who took his crown), a raven in
  a party hat, a knight statue wearing a traffic cone.
- **The Mangrove island** (`docs/banana-island.md`): the "insufficient bananas" sign, NO PIRATES and NO MONKEYS signs
  (the monkeys cannot read), the monkeys' banana pile, the regatta's gags (swim tow, human propeller, hanging on for
  dear life, the Kraken).
- **Ravebridge** (`docs/ravebridge-design.md`): a Lumbridge tribute; Commaster and RavenMMO the cows, the Count by his
  coffin after dark, the duke who never gives quests.
- **The Ironhill runestone:** "Power is emerging from this area... But nothing seem to be happening."
- **The tower:** Nibbles the Vicious and his big sister Snowball; the Holy Hand Grenade, the Rubber Duck and Woolly's
  Bell keepsakes.
- **Menu tips** (`Localization.UI_MENU_TIPS`, the Esc menu): "Sir Clucksworth sees everything." and friends; eight more
  added 2026-11-23 ("Tip: There is no cow level.", "Tip: Nothing happens when you !use xyzzy. Or does it?").
- **Diaper mode** (`!diaper`), `!big` and `!small`.
