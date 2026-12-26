# Prestige: what comes after 999

A proposal, 2026-12-26, second version the same day after the owner's answers. Nothing here is built. It answers the
open "Endgame" question in docs/quests-design.md.

## Decided by the owner

- **A star never makes a character weaker, and never takes gear away.** One star stands for full 999 stats. Everything
  that could be worn before can still be worn, also after taking it off.
- **Prestige gear is stronger than today's best**, starting with bronze and iron for one star.
- **Every star is a longer road than the last:** the experience bonus shrinks from +50% to +10%.

## How: two numbers per skill

The question was what happens to experience and islands when nothing is reset. The answer is to leave the 999 alone and
count a second level beside it.

- **The level stays 999.** Damage, health, gear, islands, the tower, raids and ferries keep reading it, as today.
- **The prestige level** starts at 1 when the skill gets its star, and climbs to 999. At 999 comes the next star, and it
  starts at 1 again. Shown as "Attack 999, star 1, level 37".

Nothing is lost, so there is nothing to choose or confirm: the star comes by itself at 999.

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
  The first piece is a small step above today's best.
- **Looks:** the star by the name tag and on the website, a title, an aura.
- **Later:** new rows in the skill trees, and a small tree shared by the whole account (comfort, not damage).

## How strong is too strong

About **+20% a star**, half from levels and half from gear. That is about 2.5 times today's strongest after all five
stars. Big enough to feel, small enough that a stream with one five-star player still has a fight. The gear has to follow
that: if every prestige tier jumps as far as today's tiers do, five stars end up many times stronger.

- The tower's lower floors and the gates sync strong players down already, so those stay fair.
- Raids and dungeons outside the gates need a check: a few star players must not make the boss too hard for the rest.
- **Star players need something to fight.** The tower's curve reaches 999 at floor 10. Floors after that are the natural
  place for prestige gear to matter, and the bosses there the place to get its materials.

## Safer to build than a reset

- An old game version sees a plain 999, as today. It can never save a reset level over the real one.
- No restore points, and no list of everything that reads a level.
- Highscores: sort by level, then stars, then prestige level. Nobody falls off the board.

## Still open

1. **Power:** is about +20% a star right?
2. **Those at 999 today:** all of them get their first star on the day it goes live. Experience earned past 999 is not
   counted, as it was never saved.
3. **Which skills first?** With nothing to lose, all can start at once. Combat has the gear to show for it. Gathering and
   crafting need a reason: the materials and recipes for prestige gear.
4. **How many gear tiers for one star,** and at which prestige levels?

## Order

1. Stars and prestige levels on the server, in the game and on the website, with the strength per level.
2. The first gear: bronze and iron.
3. More tiers, tower floors past 10, tree rows, the account tree.
