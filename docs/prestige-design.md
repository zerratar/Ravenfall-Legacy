# Prestige: what comes after 999

A proposal, 2026-12-26. Nothing here is built. It answers the open "Endgame" question in docs/quests-design.md, and
starts from the owner's own idea: reset a skill at 999, keep what is worn, with gear and trees that only open after a
prestige, and perhaps a tree shared by the whole account.

## The numbers that shape it

- Of the experience it takes to reach 999, level 500 is **3.5%** of the way, 666 is **14%**, 750 is **25%** and 900 is
  **60%**. The last hundred levels are 40% of it all.
- About 11% of the active characters have a combat skill at 950 or more (counted 2026-11-26).

So a prestige is not a small step back. The early levels fly by again, which is the fun part, and the end is a very long
road. Doing the full road over and over is not something to ask of anyone.

## Proposal

**One skill at a time, by choice.** `!prestige attack` on a skill at 999, with a confirm. The skill goes back to level 1
and gets a star. Nothing else on the character changes.

**Every star is a longer road than the last** (the owner, 2026-12-26). The climb after a prestige gets an experience
bonus in that skill, and the bonus shrinks with every star. All five climbs stay a little faster than the first 999.

| Climb back to 999 with | Bonus | Time, against the first 999 |
|---|---|---|
| 1 star | +50% | 67% |
| 2 stars | +40% | 71% |
| 3 stars | +30% | 77% |
| 4 stars | +20% | 83% |
| 5 stars | +10% | 91% |

All five together are about 3.9 times the first road. The bonus is the current one only, they do not add up. It
multiplies the experience after every other boost, so it is worth the same during a big multiplier event.

A star is given at the reset, not at 999 again, because prestige gear needs level 1 and one star.

**What stays:** worn gear stays on and keeps working (but once taken off, it needs its level again), the inventory,
enchantments, pets, quests, titles, recipes known, and the skill tree's points.

**What goes back:** the skill's level, so its hits, its health share and what can be gathered or crafted with it.

### The catch: being weaker for a while

Combat strength comes from the level, so a fresh star makes a fighter weak, in a stream where others count on them.
Three ways to deal with it:

- **A. Real reset** (simple, harsh). A maxed fighter drops to level 1 damage, and is no help in raids for days.
- **B. Remembered strength** (recommended). The skill fights as at least level 500 while it climbs again. Level sync in
  the tower does something close to this already.
- **C. No reset, levels past 999.** Easiest to like, but the numbers grow without an end, which was the worry in the Discord thread.

### What a star gives

| Star | Opens |
|---|---|
| 1 | a star by the name tag and on the website, the "Reborn" title, prestige gear tier 1 in that skill |
| 2 | one new row in that skill's tree |
| 3 | prestige gear tier 2, a new aura |
| 4 | a second new row |
| 5 | the last tier, and a look nobody else has |

- **Prestige gear** follows the owner's idea: bronze looks again, needing level 1 and one star. To keep it from
  breaking the game it is a **side step, not a step up**: about as strong as today's best at the same level, with an
  effect of its own.
- **Account points:** every star on any character gives one point in a small tree for the whole account. Comfort only:
  more rested time, a place more in the stable or the pet home, cheaper auto join, a little more experience for new
  characters. **No damage and no health**, so that a new player is never told they need it.

### The ceiling

With this the ceiling is known: 5 stars a skill,
gear that is a side step, tree rows that give new ways to play and not more percent. Everything combat related should be
kept within **+15%** of a 999 character without stars, measured with the simulator and a crowd of 30 or more.

## What must be checked before building

- Everything that reads a level as "how far has this player come": item requirements, island and tower levels, raid and
  dungeon scaling, ferries, the village, highscores, quest targets, milestone auras and mastery at 999, Legendary
  scaling. Each needs an answer: the level now, or the best ever (`bestLevel`, a new value beside the level).
- Highscores must sort by stars first, or a prestige throws people off the board they fought for.
- An older game version must not see a skill drop from 999 to 1 and save the old one back: closed by client version,
  as the pet home is.
- There is no way back, so a restore point is saved for each prestige.

## Decisions for the owner

1. **Weak for a while or not:** A or B? (Recommended: B, at least level 500.)
2. **One skill at a time** (recommended) or a whole character at once?
3. **Five stars** as the end, or open-ended for bragging only (stars past 5 give nothing but the number)?
4. **Gear as a side step** (recommended), or really stronger?
5. **Account tree with comfort only** (recommended)?
6. **Which skills first?** Suggested: one gathering skill as a trial, since nothing in combat can break. Combat after.

## Order

1. `bestLevel` and stars on the server, checks listed above, highscores and the website.
2. One gathering skill, live, for a few weeks.
3. The other gathering and crafting skills, the account tree.
4. Combat skills with remembered strength, prestige gear and the new tree rows.
