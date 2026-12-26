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
- **Prestige gear**, by star and prestige level: bronze at star 1 level 1, iron a bit later, and so on through the tiers.
  Bronze is about +20% over the best gear of the star before.
- **Looks:** the star by the name tag and on the website, a title, an aura.
- **Later:** new rows in the skill trees, and a small tree shared by the whole account (comfort, not damage).

## The enchantment trap

A new bronze piece has to win over **enchanted** old gear, or nobody wears it. Two things in today's rules would stop it:

- An enchantment gives up to +20% power, and up to +25% of a skill on top. A well enchanted old weapon beats a plain
  bronze one that is 20% better.
- An item takes one enchantment per 50 levels it requires (`GetMaxEnchantingAttributeCount`). Bronze that requires level 1
  would get **one**, where level 999 gear has room for up to 19 (at least 10 are allowed, more with the clan's level).

So prestige gear counts as level 999 gear for enchanting, and **the enchantments of the old piece can be moved to the new
one** in the same slot. Then the new piece is always the better one, and years of enchanting are not thrown away.

## How strong is too strong

The big jump sits at the star: bronze +20%. The tiers after it are small, up to about +25% for the star's last one, and
bring effects and looks. With +10% from levels a star, that is about 4.6 times today's strongest after all five stars.
If the later tiers jump as today's do, it ends up far beyond that.

- The tower's lower floors and the gates sync strong players down already, so those stay fair.
- Raids and dungeons outside the gates need a check: a few star players must not make the boss too hard for the rest.
- **Star players need something to fight.** The tower's curve reaches 999 at floor 10. Floors after that are the natural
  place for prestige gear to matter, and the bosses there the place to get its materials.

## Safer to build than a reset

- An old game version sees a plain 999, as today. It can never save a reset level over the real one.
- No restore points, and no list of everything that reads a level.
- Highscores: sort by level, then stars, then prestige level. Nobody falls off the board.

## Still open

1. **Moving enchantments** from the old piece to the new one: yes, and free or for a price?
2. **Which skills first?** With nothing to lose, all can start at once. Combat has the gear to show for it. Gathering and
   crafting need a reason: the materials and recipes for prestige gear.
3. **How many gear tiers for one star,** and at which prestige levels?

## Order

1. Stars and prestige levels on the server, in the game and on the website, with the strength per level.
2. The first gear: bronze and iron.
3. More tiers, tower floors past 10, tree rows, the account tree.
