# Winter festival, festival snow and Eclipse (v0.9.8.3a)

Picked by the owner on 2026-12-05 so v0.9.8.3a (the tower skill, the query engine, the keepsake sockets) also brings
content: a **winter festival** for December, **snow weather with snow cover** on islands that are normally green,
**only during the festival**, and the **Eclipse bond as two Legendaries**, as docs/bonds-design.md has it.

Everything below marked "my pick" is a default I build with unless the owner says otherwise.

## 1. The festival window

- **Dates**: December 1 to January 6, in UTC: the server's Christmas window (VillageDecorManager.Events,
  `("christmas", 12, 1, 1, 6)`). It is used for the decor that unlocks by streaming, the seasonal daily quests and now
  the quest chain.
- **One shared check**: a small `Seasons` class in RavenNest.Combat (shared by the server, the game and the website)
  says if an event is running at a UTC time. VillageDecorManager reads its windows from there, and the game uses it
  for snow and the festival look instead of the PC's local month. So a streamer in Australia and one in Canada see
  the festival start at the same moment the server starts it.
- **Christmas Tokens drop for the whole festival.** Item drops only know months, so tokens and Santa Hats stop on
  January 1 while the festival runs to January 6. My pick: the drop check asks `Seasons` for the two seasonal drops
  (Halloween keeps October as it is).

## 2. The quest chain: "The Sleigh That Fell"

A chain with `Event = "christmas"`, begun from the quest board like the pumpkin chain. Silly on purpose.

The story: a storm knocked a sleigh out of the sky. Its presents are scattered over the islands and its reindeer
calf is hiding somewhere cold.

| Step | Kind | What |
|---|---|---|
| 1 | Gather Woodcutting 80 | New runners for the broken sleigh. |
| 2 | Visit Heim | The calf was seen in the snow. It is not there, but its hoofprints lead off. |
| 3 | Cook 25 | Gingerbread: the only thing that tempts a reindeer calf out. |
| 4 | Answer (3 choices) | A snowman on the beach asks a riddle. "What do snowmen eat for breakfast?" 1. Ice cubes 2. Frosted flakes 3. Snowballs. Frosted flakes. A wrong answer just gets a snowball in the face, try again. |
| 5 | Kill 50 | Present thieves (any enemies: "they were all wearing tiny hats"). |
| 6 | Visit Home | Deliver the presents back to the village. The calf was in the tavern all along. |

- **Reward**: the chain's experience and coins (Woodcutting), the title **Sleigh Mender** (the title is the chain's
  key, `sleigh`), and the **Reindeer Calf**: a pet with a red nose that glows (soulbound, the polyperfect deer
  recolored and scaled down, the nose a small emissive sphere). Every year after, finishing it again gives nothing
  new but the fun.
- **Decor reward**: **the sleigh, repaired**: Poly Christmas `Sleigh_Christmas` with a pile of presents, unlocked for
  the village where the chain ended (`quest: "sleigh"`), as the Jack-o'-lantern is for the pumpkin chain.
- Easter eggs (go in docs/easter-eggs.md): the riddle's wrong answers, and the calf sometimes sits in the tavern in
  December.

## 3. Christmas Tokens: more to spend them on

Today they buy five things (two cats, two raccoons, the Black Santa Hat, 20 to 50 tokens). Added, my picks:

- **Snowballs** (1 token for 10). `!snowball <name>` throws one at another player on the same island: a little arc,
  a puff of snow on the hit and a line in chat ("Tove got a snowball in the face from Borin"). No damage, no
  experience, just fun. A one-second wait between throws so chat is not flooded. During snow, gathering on an island
  sometimes gives a snowball too.
- **Festive decor for the village**: the Poly Christmas pack has light strings, wreaths, a toy train, the snow globe,
  gingerbread pieces and stockings. Six new Christmas pieces: light strings (white and colored), a wreath, a toy
  train, a giant snow globe and a stocking line. They unlock with the others by streaming during the festival and
  cost the village's usual wood, wheat and coins. Tokens are per character and decor is per village, so tokens do not
  buy decor.
- **The Reindeer Calf for tokens** (60) for players who skip the chain? My pick: no. It is the chain's reward and
  stays special.

## 4. The festival look

- **SeasonEventManager's Christmas object** (in MainWorld, empty today): light strings on the tavern and the town hall,
  a big tree on the Home plaza, wreaths on doors, presents under the tree. All from Poly Christmas, shown only in the
  festival window. Placed in the scene by an editor script so it can be rerun (the village rebuild scripts' way).
- The tavern gets a festive touch too (stockings by the fire, a wreath), as the tavern redesign left room for.

## 5. Snow

### What players see

- **Snowfall** as a weather kind beside rain, only in the festival window. Two strengths: **Snow** (soft flakes) and
  **Blizzard** (thick, windy, drifting sideways, darker sky). Snow follows fronts from upwind like rain does.
- **Snow cover**: while it snows, the ground, the rocks, roofs and the tops of trees slowly turn white (a few minutes
  to full cover). When the snow stops it melts away again over a few minutes. Up-facing surfaces whiten first, so
  walls and trunks stay dark: it reads as snow, not as everything painted white.
- **Where**: every island but **Heim** (always snowy anyway, where it simply snows more often in December) and the
  **Mangrove** (tropical: it never snows there; one gag: the monkeys wear Santa hats in December). Tower floors have
  their own looks and are left alone.
- **During the festival** snow replaces most rain in the weather picks: storms stay rare, light rain becomes snow.

### How it is built

- `Weather.cs`: new kinds `Snow` and `Blizzard` (Kind, Looks, the 7x7 Follows table, `!weather` names and
  MSG_WEATHER_NAMES), only picked when `Seasons` says the festival runs. A `Snow` value 0 to 1 built up while it
  snows and melted after, sent to the shaders as a global `_RavenfallSnow` (as `_RavenfallWetness` is for rain).
- **Shaders** read `_RavenfallSnow` and blend toward white by how much a surface faces up:
  RavenfallTerrain.shader (the island ground), Assets/Shaders/Lit.shadergraph (the buildings and props, 1,364
  materials: one Custom Function node), Foliage.shader and Grass.shader (snow on top of leaves, grass tips whiter).
- **Falling snow**: the Ambience snow particles (already there for Heim) follow the camera on every island while it
  snows; the blizzard drives them harder and sideways.
- **Settings**: a "Snow cover" toggle in graphics settings; potato mode turns off the cover and keeps a light
  particle count (the snow still falls, so the weather is still seen).

## 6. Eclipse: Dawnbrand and Duskbrand

Two one-handed Legendary swords forged as a pair: Dawnbrand pale gold, Duskbrand deep violet.

### Alone

- **Dawnbrand, power "Dawnlight"**: each hit heals the wielder for 12% (rank 1) to 24% (rank 5) of the damage dealt.
- **Duskbrand, power "Duskfall"**: each hit lowers the target's armor by 4% (rank 1) to 8% (rank 5) for 4 seconds,
  up to 3 times at once. Bosses take the drain at half strength.

### The bond, one in each hand

- Blows **alternate between light and dark**: Dawnlight on one, Duskfall on the next.
- **Every eighth hit is an eclipse**: both blades strike at once, a burst of 60% (rank 1) to 100% (rank 5) of the
  blow's damage on every enemy within 4 meters of the target, and for 3 seconds both powers work on every blow.
- Seen: "Bond: Eclipse" over the character when it wakes, a gold and violet ring on each eclipse.
- The bond's rank is the less awakened sword's, as for every bond.

### Finding them

- Like the other Legendaries: tower floor 3+ bosses, top-tier gates and breaks, with the same bad-luck count.
- **Who can find which** (my pick): every Legendary has its own finder skill and tree, so the two new ones open the
  hunt for players the five did not reach: **Dawnbrand** needs **Healing 666** and a **Restoration** ending (the
  light that heals), **Duskbrand** needs **Slayer 666** and a **Hunter** ending (the dark that hunts). Both are worn
  with Attack 666, as every one-handed weapon is.
- **The sibling calls**: someone who owns one of the pair and can find the other gets a second roll of its own for
  it on each kill that rolls for a Legendary, which doubles its chance.

### Work list

- RavenNest.Combat: two `Legendary.All` entries (ItemType 2), `LegendarySkill.Healing` and `.Slayer` (finder only),
  the powers' numbers, `Bonds` gets Eclipse, `ModifierKind.Armor` for Duskfall. Tests: LegendaryTests (counts and
  the finder rule), LegendaryServerTests (count), BondsTests, the simulator's LegendaryScenarios.
- Server: the item rows in GameData.DarkFortress.cs, the sibling roll in LegendaryManager, achievement targets.
- Game: the powers in CombatLegendary.OnBlow, the 8-hit counter per player in CombatBonds, the burst and the ring,
  the models (DF Sword 03 recolored by a copy of tools/items/fabled-axes.cs), the icons (rendered like the Fabled axes,
  no Image Generator), Localization and the languages template, the RavenNest.Combat DLL copied into Assets/Libraries.
- Website: the Legends page ("Five weapons" becomes seven), the gear export rerun for the two swords, the wiki's
  Legendary and Bonds pages.

## 7. Order

1. The shared festival window and the token drop window (small, server and game).
2. Snow: weather kinds, the snow value, shaders, particles, settings.
3. The chain, the Reindeer Calf, the sleigh decor, the new festive decor and the festival look.
4. Snowballs.
5. Eclipse.
6. Release notes, wiki pages, the news post, the gear export.

Owner calls still open: the chain's story and name, snowballs, the finder skills for the swords and their numbers.
