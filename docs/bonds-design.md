# Bonds: gear that is stronger together

The owner, 2026-11-30: "various new equipment that has certain bonus when used together like set bonuses ... two
swords with similar names that are 'siblings', legendary ones perhaps, that once both are wielded have bonuses. And
we could also have like a golden and silver axe like some of the legendary stories that once used together gives
special bonuses." The owner then left the picks to this draft's recommendations ("go with your instinct"); they are
in section 5, and what is built is in section 6.

## 1. What a bond is

- **Two named pieces that belong together.** Each is a full item on its own (its stats, its own power if it is a
  Legendary). Worn together, at the same time, they wake a **bond power** on top.
- **Any two slots**: two weapons held one in each hand (needs Twin Blades, docs/dual-wield-design.md), a weapon and a
  shield, a ring and an amulet. Not a whole set: two pieces, so the pair is the story.
- **It grows with the weaker piece.** For Legendary pairs the bond's strength follows the lower awakening rank of the
  two (docs/legendary-design.md section 6), so both get used.
- **Seen**: the moment a bond wakes, a word over the character ("Bond: Eclipse") and a thin thread of light between
  the two pieces for a breath (the portal's beam shader already draws such a line). On the website's gear page both
  pieces show the bond and what it does, and whether it is awake.
- **The server decides**, as everywhere: bonds are shared rules in RavenNest.Combat (like `Legendary`), the game
  carries out the powers where the fight runs (like `CombatLegendary`), the server's gear sheet counts them.

## 2. The first bonds (proposals)

### Hellfire Bastion: the Hellhorn Mace and the Spiked Bulwark (both exist)

Two of the five Legendaries already come from the same fortress and fit one hand each: a mace and a shield. The
cheapest first bond, with no new items.

- **Bond**: Iron Aegis's thorns burn (fire damage over a few seconds), and an enemy that strikes you has a chance to
  be gripped by Dread (the mace's fear) itself. Bosses shrug off the fear, as with Dread now.
- Who: a tank who climbed for both. A reason to own a second Legendary that is not just a bigger number.

### Eclipse: Dawnbrand and Duskbrand (new, sibling swords)

Two one-handed Legendary swords forged as a pair, one pale gold, one deep violet; the owner's "siblings".

- **Alone**: Dawnbrand heals you a little with each hit; Duskbrand's hits drain the target's armor for a moment.
- **Bond, held one in each hand**: blows alternate between light and dark, and every eighth hit both blades strike at
  once, an **eclipse**: a burst on the enemies round the target, and a short moment where light and dark both apply.
- **Found**: like the other Legendaries (bosses, Attack 950, the tower's top floor, an ending chosen). **The sibling
  calls**: owning one doubles the chance of finding the other.

### The Honest Edge: the Golden Axe and the Silver Axe (new, a quest and an easter egg)

From the old fable of the honest woodcutter whose axe fell into the water.

- **The quest**: woodcutting by a certain lake, now and then a player's axe slips into the water. A spirit of the lake
  rises with a golden axe: "Is this your axe?" The player answers in chat (`!answer no`). Then a silver one. Then their
  own plain one: `!answer yes`. **Honest**: the spirit gives them all three. **Lie** ("yes" to the gold): the spirit
  sinks with every axe, theirs too, and the lake laughs at them for a day (a word over them when they pass it).
- **The axes**: one-handed axes, not Legendaries but a new, lower tier ("Fabled"), so far more players get the fun:
  Attack 300, the level Twin Blades opens at.
- **Bond, held one in each hand**: an honest edge. Coins from every kill, a little more Woodcutting experience (the
  axes remember the woods), and now and then a **golden log** when chopping with them worn (sells well, or a
  village decor piece).
- Goes in docs/easter-eggs.md.

### Twin Stars: a ring and an amulet (new)

Castor's Ring and Pollux's Amulet: two pieces of jewelry that belong to each other.

- **Bond**: you and your battle pet share: a share of what heals either of you heals the other, and when one falls
  the other gets a moment of fury. Ties dual pieces to pets (docs/battle-pets-design.md) and works for every combat
  skill, since it uses no weapon slot.
- Found: rare from gates of the higher ranks (B and up), the ring and the amulet separately.

### Later candidates

- The Batwing Staff and a new off-hand for magic, a Fortress Hand Cannon and a powder horn for ranged: they wait for
  off-hands for magic and ranged (an open call of dual wielding).
- A pair per tower floor, found on that floor: the bond follows the floor's element (Rime, Storm...).

## 3. Class gear sets (the broader version)

Bonds are rare stories. A broader, quieter idea for everyone: the 12 class gear lines (docs/class-gear-design.md)
get a small bonus for wearing **2 pieces** and a bigger one for **4 pieces** of one line, in that line's spirit (the
Rogue line more crits, the Warden line more block). Small on purpose: tuned with a crowd of 30+ mixed characters, as
always (never for two players). This touches far more players than bonds, so it is worth deciding separately.

## 4. How it would be built

1. **Shared rules** (RavenNest.Combat): `Bond` definitions (the two item keys, the power, its numbers by rank) and a
   check `Bond.Awake(worn items)`, tests.
2. **Server**: the new items (and their drop or quest sources), the gear sheet counting bonds, the website showing them.
3. **Game**: `CombatBond` carrying out the powers, the bond's word and thread of light, the lake spirit quest for the
   axes.
4. Hellfire Bastion first (no new items), then Eclipse, then the axes with their quest, then Twin Stars.

## 5. Decided (2026-11-30, by this draft's recommendations)

- **Order**: Hellfire Bastion first (both pieces exist), then the Honest Edge (the axes and their quest), then
  Eclipse, then Twin Stars.
- **The Golden and Silver Axes are "Fabled"**, a tier under Legendary, at Attack 300: the level Twin Blades opens at,
  so the pair is something most players can reach. A Legendary-only feature would be seen by almost nobody: Hellfire
  Bastion asks for Strength, Defense and Attack 950 and both finds (see the progression feedback of the same day,
  which asks for exactly this kind of reach).
- **Class gear sets wait** for the progression and balance pass (rings, amulets, skill points, the Legendaries'
  level): they change the numbers of every geared player, so they are tuned together with it, with a crowd.
- **Models**: from the packs we have, recolored, unless a pair needs its own look (then concepts first).

## 6. Built

### The bond rules and Hellfire Bastion (2026-11-30)

- **Shared rules** (RavenNest.Combat `Bonds`): the pairs, which are awake among what is worn, a bond's rank (the
  less awakened piece's), its numbers and its text; tests (`BondsTests`).
- **Hellfire Bastion** (the Hellhorn Mace and the Spiked Bulwark): the wielder's thorns set the attacker on fire for
  50% (rank 1) to 100% (rank 5) of the thorns' damage over 4 s, and an enemy whose blow lands has a 6% to 10% chance
  to freeze in fear for 2 s (bosses shrug it off).
- **Game**: `EquipmentStats.Bonds` (worked out with the gear), `CombatBonds` (a new hook for a blow that lands on a
  player, `CombatRules.PlayerStruck`; `CombatEffects.Burn`), the bond's line in the item tooltips ("Bond with the
  Spiked Bulwark: Hellfire Bastion", what it does, awake or "Wear both pieces at once to wake it"), and its waking
  moment: "Bond: Hellfire Bastion" over the character, a ring and a thread of light between the two pieces (not in
  potato mode, not while a character arrives).
- **Website**: the bond on each piece on the gear page (dimmed asleep, in its color awake) and on the Legends page.
- **Played on the local server**: the mace alone showed the bond asleep; putting the bulwark on woke it (rank 1, both
  pieces rank 1); of 300 swings by a level 654 Elven Soldier, 111 landed, all 111 set it burning through the thorns
  and 5 froze it in fear. The server's website pages compile; they were not opened.

### The Honest Edge: the Golden and Silver Axes, and the spirit of the spring (2026-11-30)

What was built differs from section 2's first idea in three ways: the water is the **hot spring on Kyo** (the pond
garden there has no water one can see), the quest is a **quest chain** like the others (`!quest begin honest`) and
not a chance while chopping, and the bond gives **loot and Woodcutting experience** (no coins on kills, no golden
log: both would have needed new paths on the server for little).

- **The Fabled tier** (RavenNest.Combat `Fabled`; the server's GameData.Fabled): the Golden Axe (aim 148, power 176,
  crit damage 10%) and the Silver Axe (aim 172, power 156, crit chance 3%), one-handed axes for Attack 300, bound to
  the character, a little over the ladder's own at that level. Their models are the Iron Axe with its palette run
  through a gold and a silver ramp (`tools/items/fabled-axes.cs`; the models are not in git).
- **The quest chain "honest"** (the server's QuestChains): chop 80 wood (about eleven minutes), sail to Kyo and say
  `!quest`, then the spirit's three questions: the golden axe (no), the silver axe (no), your own (yes). Answers are
  `!quest answer 2`, or `!quest answer no` and `yes`. **A lie ends the chain** (a new kind of answer step,
  `Step.Fails`): it is gone and can be begun again after 20 hours. An honest player gets both axes, the title "the
  Honest" and the chain's coins and Woodcutting experience.
- **The spirit of the spring** (Game/Fun/SpringSpirit.cs): it rises from the spring's water beside the islet with
  the lantern when a player reaches a question, holding the axe it asks about (the real models), turns to the player,
  changes the axe at each answer, holds up all three for an honest player and sinks at once, red, after a lie. It is
  a character of the game (the player's model in a mage's robe, made as the gates' lost villager is) wearing the
  spirit's material (Ravenfall/Spirit, Assets/World/Spirits: a rim of light, a shimmer, nothing under the water's
  surface), the owner's idea: "so it looks like a character from the game". Ripples, motes, a light and a faint
  shaft of light over it; potato mode keeps the figure and the axe.
- **The Honest Edge** (the bond, awake with one axe in each hand, so with Twin Blades): 10% more loot from raids,
  gates and dungeons (added to the skill tree's loot luck on the server) and 10% more Woodcutting experience.
- **Played on the local server**: the chain begun, 80 wood chopped, the visit on Kyo, the spirit rising by itself
  with the golden axe, "no, no, yes", both axes arriving bound to the character, the bond awake with one in each
  hand (its Woodcutting bonus read as 10% for the wearer, nothing for another player).
