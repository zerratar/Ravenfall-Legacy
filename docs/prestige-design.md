# Prestige: what comes after 999

A proposal, 2026-12-26, second version the same day after the owner's answers. Nothing here is built. It answers the
open "Endgame" question in docs/quests-design.md.

## Decided by the owner

- **A star never makes a character weaker, and never takes gear away.** One star stands for full 999 stats. Everything
  that could be worn before can still be worn, also after taking it off.
- **Prestige gear is stronger than today's best**, starting with bronze and iron for one star.
- **Prestige is a choice.** `!prestige attack` for one skill, `!prestige all` for every skill that stands at 999. Nobody is
  moved to a star by itself, not even those at 999 on the day it goes live.
- **Only the star and the new level are shown**, never the 999 behind them.
- **Everything gets a version for every star:** all the gear there is today, the recipes to craft it, the materials, and
  the food and potions.
- **Enchantments and gems stay on the old gear.** Giving them up is the price of changing, and keeping the old gear is fine.
- **The first piece of a star is measured against the best gear of the star before it** (or today's best), never against
  the last bronze.
- **Every star is a longer road than the last:** the experience bonus shrinks from +50% to +10%.

## How: two numbers per skill

The question was what happens to experience and islands when nothing is reset. The answer is to leave the 999 alone and
count a second level beside it.

- **The level stays 999.** Damage, health, gear, islands, the tower, raids and ferries keep reading it, as today.
- **The prestige level** starts at 1 when the skill gets its star, and climbs to 999. There the next star can be taken,
  and it starts at 1 again.

Shown as the star and the level: "Attack (star) 1, 37", with a star picture. A star says "999 and beyond" by itself. Where
a requirement asks for a level (an old weapon, an island), a star always passes.

`!prestige` alone lists the skills that are ready. Nothing is lost, so there is no confirm step. A skill left at 999 gains
no experience, as today, so chat says it once when a skill gets there.

### Experience works by itself

Experience does not come from how strong the enemy is. Each hit pays a share of the next level, worked out from the
skill's own level and time spent (`GameMath.Exp.CalculateExperience`). Counted with the prestige level, the first levels
fly by again and the last ones are slow, against the same enemies on the same island. The island is judged by the 999,
so Eldara stays the place to train.

| Climb with | Bonus | Time, against the first 999 |
|---|---|---|
| 1 star | +50% | 67% |
| 2 stars | +40% | 71% |
| 3 stars | +30% | 77% |
| 4 stars | +20% | 83% |
| 5 stars | +10% | 91% |

The bonus is the current one only, they do not add up. It multiplies the experience after every other boost.

### Why not a weaker character that keeps its gear

A hit is the skill level times the weapon, not the two added together. With the best weapon in hand, a fighter at level 1
hits for about half a percent of what it did at 999, at level 100 about 10%, at 500 about 50%. Health follows the
Vitality level the same way. The gear would not save anybody: they would be useless in raids, the tower and dungeons for
a long time, which is the opposite of a reward.

## What a star gives

- **A little strength for every prestige level.** A whole climb of 999 counts as about 100 normal levels: +10% damage,
  or health for Vitality. So every level up is worth something, and nobody jumps ahead at once.
- **A full set of gear for each star**, bronze to Elder Atlarus, class gear, bows, staffs and jewelry (next section).
- **Looks:** the star by the name tag and on the website, a title, an aura.
- **Later:** new rows in the skill trees, and a small tree shared by the whole account (comfort, not damage).

## New gear or the old enchanted piece

Old gear with good enchantments and gems can be better than a plain new bronze piece, and that is intended (the owner,
2026-12-26). Changing is a choice with a price: bronze has to be a nice upgrade by itself, and the player decides whether
it is worth giving up the enchantments and sockets of the old piece. Nothing is moved over.

For the choice to pay off in time, the new piece must be able to grow as far as the old one. Today's rules go by the level
an item requires: one enchantment per 50 levels (at least one), so bronze that requires level 1 would only ever get one.
Sockets need level 25 for the first and 400 for all three, so it would have none.
**Prestige gear counts as level 999 gear for enchantments and sockets.**

## Every item, once per star

Counted from the live item list, 2026-12-26: 1,640 items and 1,167 recipes. Of those, 1,139 are gear with stats (1,053 of
them craftable), 101 food and potions, and 186 materials. Written out, that is about
1,400 more items and 1,150 more recipes a star. **None of them are stored.** One item stays one item, and the star is a
number on it:

- **The star is part of the item's id.** "Bronze Katana with one star" has an id worked out from the Bronze Katana's id and
  the star, and the same way back. Whoever asks for it gets the bronze katana with its values raised by the rule below,
  worked out once and kept in memory. Nothing is added to the item table, nor to what the game downloads.
- **Why in the id, and not a star column on the player's item:** 23 kinds of records point at an item (inventory, stash,
  clan bank, marketplace, vendor, trades, drops, recipes, streamer shop and more). They carry the id along already. With a
  column, each of them and every place that moves an item has to carry the star too, and the first one forgotten turns
  somebody's star gear into plain bronze.
- **Few places to change:** the server looks an item up in `GameData.GetItem` and the game in `ItemManager.Get`. The same
  shared code (RavenNest.Combat) does the rule in both. The 28 places on the server that go through the whole item list
  need a look one by one (item search, marketplace, website lists).
- **A fix to the bronze katana fixes all its stars**, and changing the rule changes every star item at once.
- **An older game does not know these ids**, so the server leaves star items out for it, like other new things.
- **Requirements stay the same numbers**, read against the prestige level: Mithril needs level 30 today, so the first
  star's Mithril needs one star and level 30.
- **Recipes work the same way:** the recipe there is, with every ingredient as the same star's version, and that star needed
  in Crafting, Cooking or Alchemy.
- **Materials come from gathering with a star**: the same trees, rocks and fish, at the same level numbers. This is the
  reason to prestige the gathering skills, and those without the star can buy from those who have it.
- **Looks:** the same model and icon with the star's color and a star mark. No new models.
- **Names people can type in chat:** a word per star, not a symbol. Free today: Reborn, Radiant, Exalted, Mythic, Eternal.
  So "Reborn Bronze Katana", up to "Eternal Elder Atlarus Katana". The word is read first, then the item is searched as today.
- **Left out:** pets, eggs, cosmetics, boats, tokens, tomes, quest items and burned food. Legendaries and tower jewelry need
  their own answer: a Soulreaver has 918 power, and the first star's bronze katana about 1,000.

### How strong an item is

An item is not measured against itself but against **the best of its own kind before the star**. Bronze starts 20% above
that, and the rest climbs evenly by level to the star's last tier:

| Katana | Level | Power |
|---|---|---|
| Elder Atlarus, today's best | 999 | 834 |
| Reborn Bronze | star 1, level 1 | about 1,000 |
| Reborn Elder Bronze | star 1, level 500 | about 1,125 |
| Reborn Elder Atlarus | star 1, level 999 | about 1,250 |

"Its own kind" means the line: robes are measured against the best robe, plate against the best plate. Then a mage's cloth
stays weaker than plate, as now.

Food and potions follow the same steps. Those that give a percentage need a limit, so that five stars of them do not run
away.

## How strong is too strong

A full ladder has 28 metal tiers, so the room between bronze and Elder Atlarus decides whether an upgrade can be felt:

| The star's last tier, over the best before | One tier to the next | After five stars, with levels |
|---|---|---|
| +25% | 0.15%, nobody notices | 4.6 times |
| +40% | 0.6% | 8 times |
| **+50%** | 0.8% | 11 times |
| +60% | 1.1% | 16 times |

Recommended: **+50%**. Today's own ladder is much steeper, but that is what makes numbers run away. Eleven times sounds like
a lot and is a very long way off; the later stars can be set when the first one has been played.

- The tower's lower floors and the gates sync strong players down already, so those stay fair.
- Raids and dungeons outside the gates need a check: a few star players must not make the boss too hard for the rest.
- **Star players need something to fight.** The tower's curve reaches 999 at floor 10. Floors after that are the natural
  place for prestige gear to matter, and the bosses there the place to get its materials.

## Safer to build than a reset

- An old game version sees a plain 999, as today. It can never save a reset level over the real one.
- No restore points, and no list of everything that reads a level.
- Highscores: sort by level, then stars, then prestige level. Nobody falls off the board.

## Still open

1. **+50% at the star's last tier?**
2. **The words for the stars.**
3. **Legendaries and tower jewelry:** a star version from the same boss at a higher strength, or an upgrade of the one owned?

## Order

1. Stars and prestige levels on the server, in the game and on the website, with the strength per level.
2. The star in the item id and the rule for its values and recipes, open for the first star only. Gathering, crafting, food, potions.
3. Something to fight with it: tower floors past 10, stronger raids for those who want them.
4. The next star opened when the first players get near it. Tree rows and the account tree.
