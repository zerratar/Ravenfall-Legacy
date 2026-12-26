# Clan quests

A proposal, 2026-12-26. Nothing here is built. From a Discord suggestion: daily, weekly and monthly quests for the
whole clan, paying coins, clan skill experience and a buff for the month.

## The idea in short

A clan gets **one goal a week that everyone adds to by playing**, in any stream. No accepting, no signing up. When it is
reached, everyone who helped is paid and the clan itself grows.

It is a stream quest (docs/quests-design.md, phase 2) that follows the clan instead of the stream. The counting exists
already: `QuestTracker` hears about every gather, kill, crafted item, raid, dungeon and tower boss, and knows the
character. The clan is one lookup away.

## Weekly first, not daily

- Clan members play on different days. A daily goal is missed by whoever was away, and that feels like letting people
  down.
- Players have three personal dailies, weeklies, chains and stream quests already. One more daily list is a chore.
- A **monthly** goal comes free with weeklies: finish three of the month's weeks and the clan earns the monthly buff.

## How a week works

1. Monday 00:00 UTC every clan with an active member gets three goals to pick from. A rank with the permission picks one
   with `!clan quest 2` or on the clan page. If nobody has by Tuesday, the first is taken.
2. Everyone adds to it by playing. `!clan quest` shows the goal, how far it is, and your own part.
3. At 100% it pays at once. The goal then runs on to 150% for a small extra, so an early finish does not end the fun.
4. Goals: resources gathered, enemies defeated, items crafted, raids, dungeons, tower bosses. Never coins or items
   handed over: that would let one rich member finish it alone.

## Size: the part that decides whether it is fun

Clans run from two friends to very large ones, so the target follows **who was active**, not who is on the list:

- Target = active members in the last 14 days x a fair week for one player, with at least 3 counted.
- One character counts for at most 3 fair shares, so one bot-like player cannot do it for everybody.
- Alts: a player's characters in the clan count as one member.
- The target is fixed when the week starts, so kicking people mid-week does not lower it.

## Rewards

| Who | What |
|---|---|
| Every helper (at least 10% of a fair share) | coins, and a book for the skill category the goal was about |
| The clan | clan experience and clan skill experience |
| Three weeks in a month | a clan buff for the next month: +5% experience for members, everywhere |
| Fourth week | a banner or a flag color for the clan page and the boats, cosmetic only |

The buff is the risky one. +5% matches a village perk, and it must not stack with a second clan (one clan per
character, so it cannot).

## Clan skills need a second one

Clan skills level by being used, and Enchanting is the only one that does today (docs/clan-features-design.md). Quest
experience going into Enchanting would break that. Proposal: a new clan skill, **Fellowship**, that only levels
from clan quests ("used" by doing things together). Each 100 levels gives one more goal to pick from or a slightly
higher monthly buff (5% up to 8%).

## Old or new

- **Server:** `ClanQuest` (clan, week, goal, target, progress, state) and `ClanQuestContribution` (character, amount),
  a `ClanQuestManager` beside `StreamQuestManager`, one more listener in `QuestTracker`.
- **Website:** the goal, the bar and the top helpers on the clan page. Works as soon as the server is deployed.
- **Game and bots:** `!clan quest`, and a chat line when the goal is reached.

Counting and the website need only a server deploy. The chat command comes with a game version.

## Decisions for the owner

1. **Weekly goal plus a monthly buff, no dailies?** (Recommended.)
2. **Who picks the goal:** a rank permission (recommended), a vote, or the server.
3. **The buff:** +5% experience for a month, or something else (drop rate, coins)?
4. **Fellowship as a new clan skill,** or no clan skill experience at all from quests?
5. **Small clans:** is a clan of one or two allowed quests? Proposed yes, with the target of three players.

Before the targets are set, the size and activity of the real clans should be counted from a backup.

## Order

1. Server and clan page: goals, counting, coins and books.
2. `!clan quest` in the game and both bots.
3. The monthly buff and Fellowship.
