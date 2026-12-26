# Clan quests

A design, 2026-12-26, agreed with the owner the same day: points for everything with a weekly theme, clans of one or two get
everything too, and rewards that vary. Step 1, the quiet counting, is built (`ClanQuestManager`, `ClanActivity`). From a Discord
suggestion: quests for the whole clan, paying coins, clan skill experience and a buff for the month.

## What the live game says

Counted from the production backup of 2026-12-26 (counts only):

- 298 clans, 173 of them with a player seen in the last 14 days. By active players: **57 have one, 24 have two**, 27 have 3
  to 4, 27 have 5 to 9, 31 have 10 to 49, 7 have 50 or more. The biggest have 174 and 119.
- Of the personal weekly quests offered to players who looked, **48% were never taken**. Of those taken, 59% were done.
- Stream quests, which count by themselves, were helped by 1,030 characters in a week.

What follows from it:

1. Nearly half of the active clans are one or two people. A goal made for ten leaves them out.
2. Whatever has to be accepted is missed by half. **Clan quests count by themselves.**
3. One goal like "catch 5,000 fish" only lets the fishers help. Characters train by themselves for hours, each their own
   skill, so **everything a member does has to count**.

## How it works

**One goal a week, in clan points.** Whatever a member does while playing, in any stream, gives points. Nothing to accept.

| Doing | Points | A fair week for one player is about |
|---|---|---|
| A gathering round (wood, ore, fish, farm, herbs) | 1 | 1,500 |
| A monster defeated | 1.5 | 1,000 |
| An item crafted, cooked or brewed | 40 | 35 |
| A raid won | 300 | 5 |
| A dungeon cleared, a tower boss beaten | 500 | 3 |

The fair weeks are the personal weekly quests' own amounts. One player's fair week is 1,500 points.

**A theme each week** doubles one row: the Week of the Hunt (monsters), the Harvest, the Forge, the Raid, the Climb. The
clan picks one of three on Monday, and it is what the week is called in chat and on the clan page. Nobody is shut out by
the choice, it only says where help counts most.

- **Who picks:** a rank with a new permission, `!clan quest 2` or on the clan page. If nobody has by Tuesday, the first.
- **`!clan quest`** shows the goal, how far it is, and what you added.
- The week runs Monday to Monday, UTC.

## The size of the goal

- **Players, not names on the list.** Goal = players who gave points in the last two weeks x a fair week. Lurkers and
  members who quit do not make it harder. A player's characters count as one player.
- **At least two players' worth.** So a clan of one can do it with a busy week, and it is easy for a clan of three.
- **One player counts for three fair weeks at most**, so a character training around the clock does not finish it for all.
- Fixed when the week starts. Kicking or inviting changes nothing until Monday.

**The numbers must be measured before they are set.** Idle characters gather up to 360 rounds an hour, so a fair week as
above may be a day's work for some. Points are counted quietly for one or two weeks first, for every clan, and shown to
nobody. Then the fair week is set so that about 60 to 70% of clans make it.

## Rewards

| When | Who | What |
|---|---|---|
| The goal is reached | everyone with at least a tenth of a fair week | coins, and the week's prize |
| 150% of the goal | the same | half as many coins again |
| Three goals in a month | the clan | **a blessing for all members, the whole next month** |
| Every goal | the clan | experience for the clan skill Fellowship |

**Rewards change** (the owner, 2026-12-26: "doesnt have to be a fixed reward everytime"). They are drawn from lists, so new ones can
be added at any time.

**The week's prize**, shown with the three themes, so it is part of the choice: an experience book of the theme's kind, a gem,
a raid or dungeon scroll, a stack of food and potions, a small chance of a pet egg for everyone, or materials for the clan
bank.

**The month's blessing**: the clan picks one of three drawn from this list, never the one it has now.

| Blessing | What it does |
|---|---|
| Scholars | +5% experience |
| Fortune | +5% better drop chances (a 2% chance becomes 2.1%) |
| Both worlds | +3% experience and +3% drop chances |
| Hunters | +10% Slayer experience and coins from raids and dungeons |
| Hearth | +10% experience in gathering, crafting, cooking and alchemy |
| Kennel | +10% pet experience, eggs hatch faster |
| Runes | a shorter wait between enchants |
| Thrift | a small chance to keep the materials when crafting |
| Wind | faster sailing |

First numbers, about equal in worth, to be checked with what each really gives.

Rewards are the same for every size of clan, since the goal is already sized to it. A clan of one gets the buff too: it did
the work of two for three weeks.

**Fellowship** would be the third clan skill, beside Enchanting and the Rookery. It only grows by reaching goals, and raises
the blessings slowly, by up to about half (+5% becomes +8%).

## Not in it, and why

- **No dailies:** members play on different days, and players have three personal ones already.
- **No giving coins or items:** one rich member would finish it alone.
- **No clan against clan board** at first. The two biggest would win every week.

## The server, the game, the website

- **Server:** `ClanQuest` (clan, week, theme, goal, points, state) and `ClanQuestPoints` (clan, week, user, points), one more
  listener in `QuestTracker`, which already hears everything in the table. Points are gathered in memory and saved now and
  then, not for every tree.
- **Website:** the week's goal with its bar, the theme picker and the top helpers on the clan page. Needs only a server
  deploy.
- **Game and bots:** `!clan quest`, and a line in chat when the goal is reached.

## Order

1. Count quietly. Built 2026-12-26: a row per player, clan and week with what was gathered, defeated, made, raids, dungeons
   and tower bosses. No points are stored, so their worth can be set from the numbers. Items made need care: some are made a
   hundred at a time.
2. Goals, themes, coins and books, with the clan page.
3. `!clan quest` in the game and both bots.
4. The blessings and Fellowship.
