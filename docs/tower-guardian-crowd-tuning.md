# Tower guardians against a crowd: floors 4, 5 and 6 (v0.9.8)

2026-12-01. The rule is in RavenNest.Combat (its tests, the simulator) and in the game since the same day (the
library copied, the four lines added), and it was played with the test crowd: see "Played after the change".
Nothing here is deployed.

## What was measured in play

The test crowd of 33 to 35 real, level-synced characters, with the rules as they were:

| Part | Guardian | Health | Minutes | Knocked out or recovering |
|---|---|---|---|---|
| 4-1 (31) | Sergeant Ironjaw | | about 3.5 | 11 to 19 of 35 |
| 5-1 (41) | Big Bertha | 1.01M | about 8.3 | 8 to 12 |
| 5-2 (42) | Foreman Grubb | 1.03M | about 5.5 | up to 18 of 33 |
| 6-1 (51) | Tax Collector Goro | 1.43M | about 7.5 | up to 7 knocked out, 16 recovering |
| 6-3 (53) | Sensei Iwao | 1.45M | about 5.5 | up to 21 |

The aim: with 30 synced players a mini boss falls in about 3 to 5 minutes and a floor boss in about 5 to 8, with no
more than about a third of the crowd recovering; five fresh players keep their win rates (mini bosses 65 to 84%,
floor bosses about 87 to 90%); a part still takes five players 20 to 30 minutes.

## The cause

A stream's crowd is not thirty players of the part's level. It is a few players at the level and many far below it:
of the 33 test characters, 21 stand more than 200 levels under floor 5. A guardian's health follows the crowd's
heads (TowerPressure.Of), and every player counted as a quarter of a head at least (MinHead 0.25), however little
they deal. Those 21 deal about a twentieth of a fresh player's damage each, so the guardian got a fifth to a half
more health than the crowd could deal with: on 5-1 the test crowd counted as 14.9 heads and dealt as 12.3, on 6-3
as 13.2 against 9.5. From floor 4 on the floor's bite is 100%, so the whole overcount lands on the health; floors 1
to 3 damp it (40, 60, 80%), which is why it showed from floor 4.

The same players are what "recovering" is made of. A slam takes a twentieth of a fresh synced player's health on
average and 20 to 25% at its worst (31% on 6-6 and 6-7), but half the health or more of a player 300 levels under the part, who falls
to the second slam and spends half the fight by the entrance. With the weak half of the crowd down, the fight ran
on fewer blows than even the "dealt" number says, and in play it ran past the guardian's enrage at six minutes.

Thirty players who are all at the part's level were never the problem: they take 1.3 to 2.5 simulator minutes on a
mini boss and 2.0 to 2.9 on a floor boss, with a few recovering.

## The rule changed

One number and one small rule, both in TowerPressure. No guardian's own numbers were touched.

1. **A crowd counts as what it deals.** `TowerPressure.MinHead` is 0.05, not 0.25, and `TowerPressure.Head(strength)`
   is the one place that says what a player counts as (their strength, a whole head at most, a twentieth at least).
   `TowerPressure.Of(strengths, group)` and `TowerPace.Heads` both use it. A player at the part's level is a whole
   head as before, so nothing changes for five, ten or thirty fresh players, on any floor. For the test crowd the
   heads now match what it deals within a tenth on every part measured (see the heads table).
2. **A slam or a spit takes a share of a player's health at most.** `TowerPressure.AreaBlow(damage, maxHealth, share)`
   with `AreaBlowHealth = 0.4`: two fifths of the player's (synced) health for a whole blow's worth, so a slam
   (0.6 of a blow) takes 24% at most and a spit (1.2) 48%. A player the part is made for hardly ever meets it; a
   player far below the part no longer falls to two slams. The guardian's own blows on whoever holds it, and its
   helpers' blows, are as they were. Floors 1 to 3: five players' numbers are exactly as they were (the cap never
   bites there).

The first is live as soon as the game has the new library (it computes each player's strength and the fight's
pressure with these methods). The second needs four lines in the game, because the game deals the slams and spits.

## What the game needs (done 2026-12-01)

- Copy the combat library into the game as usual.
- Four places deal a slam or a spit: `BossKit.cs` (slam near line 122, spit near 185) and `TowerManager.cs` (slam
  near 2160, spit near 2381). After the damage is worked out, before `TakeDamage`:
  `damage = (int)TowerPressure.AreaBlow(damage, p.Stats.Health.MaxValue / p.SyncHealthScale, share);`
  where `share` is the `SlamShare` or `SpitShare` used on the line above. `TakeDamage` multiplies by
  `SyncHealthScale`, so the cap is taken against the synced pool (the real health over that scale).
- The server uses `TowerPace.Heads` for what a kill is worth, so the local server should be rebuilt with the same
  library when it is free, and production gets it with the v0.9.8 deploy. Until then the game scales the monsters by
  the new heads and the server weighs kills by the old ones: a mixed crowd's kills count a few percent more than
  they should. Not worth a special step.

## How far the simulator can be trusted for crowds

New scenario: `tower crowd [fights] [steps]` (TowerCrowd.cs). It fights a guardian with a sheet for each player
(the test crowd of 33 by its levels; a "live" crowd of 30 or 10 by the live level distribution; players at the
part's level; level 999 players synced down), and prints the heads, what the crowd deals in fresh players, the
health, wins, minutes and the players down at a time (average and the fight's most).

Against the five fights played, with the old rule:

- **Health: good.** Simulator 1.24M, 1.26M, 1.37M and 1.39M on 5-1, 5-2, 6-1 and 6-3; play 1.01M, 1.03M, 1.43M and
  1.45M (the simulator's gear differs a little from the characters').
- **Players down: good.** Simulator 10 to 18 on average and 20 to 31 at the worst moment; play 8 to 21.
- **Minutes: too short by about 1.6 times** (between 1.25 and 2.4): simulator 2.8, 3.4, 3.5, 4.7 and 5.2 minutes
  on 4-1, 5-1, 5-2, 6-1 and 6-3; play 3.5, 8.3, 5.5, 7.5 and 5.5. The simulator has no walk to the guardian, no
  walking back in after recovering beyond five seconds, everyone in melee reach from the first second, and no
  healers or other styles. Read its minutes as relative, and multiply by about 1.6 for play (less for short
  fights, since the walk in is the same few seconds).
- **Wins: on the hard side.** The simulator's crowd lost 59% of its fights on 6-3 with the old rule and the test
  crowd won it in play.

One thing the crowd scenario showed that "tower" hides: from 6-6 on, the best kit for the part's level (what
"tower" and "tower tune" fight with) carries 48% poison resistance, and floor 6's guardians deal about a third of
every blow as poison, which armor stops half as well. A level 999 character synced down in a top kit has the same
armor, power and levels and none of that resistance, and takes about 40% more from those guardians. Five such
players win 14% and 0% on 6-8 and 6-9 in the simulator where five in the level's own kit win 63% and 71%. So the
five-player numbers for 6-6 to 6-10 hold for players who wear the floor's resistance, and the crowd rows are the
honest ones for a crowd of veterans in their usual gear. See the owner's calls.

## Before and after

Simulator numbers: wins and simulator minutes (multiply by about 1.6 for play). "Five at level": fresh players in
the level's best kit, 300 fights for mini bosses ("tower tune") and 400 for floor bosses ("tower"). "Ten" and
"Thirty": the same players, after (they are the same before; 100% everywhere before too). Crowd columns: 100
fights; "recovering" is the average at a time and the worst moment of a fight. "Before" is MinHead 0.25 and no
cap; "after" is both parts of the rule.


### Floor 4

| Part | Guardian | Five at level: before | after | Ten | Thirty | Test crowd (33): before | after | recovering before | after | Live crowd (30): before | after | recovering before | after |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 4-1 | Sergeant Ironjaw | 76% | 76% | 100% 2.2 | 100% 2.0 | 100% 2.8 | 100% 2.3 | 10 / 20 | 6 / 17 | 100% 3.5 | 100% 2.4 | 14 / 23 | 7 / 21 |
| 4-2 | The Turnkey | 76% | 76% | 100% 2.4 | 100% 2.3 | 100% 3.5 | 100% 2.8 | 14 / 24 | 11 / 23 | 100% 4.1 | 100% 2.8 | 17 / 25 | 11 / 23 |
| 4-3 | The Toastmaster | 80% | 80% | 100% 2.1 | 100% 2.0 | 100% 2.5 | 100% 2.2 | 2 / 4 | 1 / 3 | 100% 3.1 | 100% 2.3 | 3 / 6 | 1 / 3 |
| 4-4 | Lady Mournwell | 76% | 76% | 100% 1.9 | 100% 1.8 | 100% 2.5 | 100% 2.0 | 12 / 22 | 7 / 19 | 100% 3.2 | 100% 2.1 | 15 / 24 | 8 / 20 |
| 4-5 | Count Quackula | 73% | 73% | 100% 2.0 | 100% 1.9 | 100% 2.7 | 100% 2.1 | 13 / 23 | 7 / 20 | 100% 3.4 | 100% 2.2 | 16 / 24 | 8 / 20 |
| 4-6 | The Boo-tant | 65% | 65% | 100% 2.0 | 100% 1.8 | 100% 2.6 | 100% 2.0 | 12 / 22 | 7 / 20 | 100% 3.2 | 100% 2.1 | 15 / 24 | 8 / 20 |
| 4-7 | Grand Inquisitor Vane | 76% | 76% | 100% 2.0 | 100% 1.8 | 100% 2.7 | 100% 2.0 | 12 / 22 | 7 / 20 | 99% 3.3 | 100% 2.1 | 16 / 24 | 8 / 20 |
| 4-8 | Dusty | 71% | 69% | 100% 2.1 | 100% 1.9 | 100% 3.2 | 100% 2.2 | 15 / 25 | 8 / 22 | 100% 3.8 | 100% 2.3 | 17 / 26 | 8 / 22 |
| 4-9 | Doctor Mortis | 67% | 67% | 100% 2.0 | 100% 1.8 | 100% 2.7 | 100% 2.0 | 13 / 23 | 8 / 20 | 100% 3.3 | 100% 2.0 | 16 / 24 | 8 / 20 |
| 4-10 | Osric | 82% 3.7 | 87% 3.7 | 100% 3.0 | 100% 2.8 | 99% 4.4 | 100% 3.1 | 14 / 24 | 8 / 19 | 98% 5.1 | 100% 3.2 | 17 / 25 | 9 / 19 |

Mini bosses, simulator minutes: test crowd 2.5 to 3.5 before, 2.0 to 2.8 after; live crowd 3.1 to 4.1 before, 2.0 to 2.8 after. Recovering on average: test crowd 11 of 33 before, 7 after; live crowd 14 of 30 before, 7 after.

### Floor 5

| Part | Guardian | Five at level: before | after | Ten | Thirty | Test crowd (33): before | after | recovering before | after | Live crowd (30): before | after | recovering before | after |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 5-1 | Big Bertha | 80% | 80% | 100% 2.1 | 100% 1.9 | 100% 3.4 | 100% 2.3 | 16 / 23 | 10 / 23 | 98% 4.0 | 100% 2.4 | 17 / 25 | 10 / 23 |
| 5-2 | Foreman Grubb | 70% | 70% | 100% 2.2 | 100% 2.0 | 100% 3.5 | 100% 2.4 | 14 / 25 | 8 / 23 | 84% 4.1 | 100% 2.5 | 17 / 26 | 8 / 22 |
| 5-3 | The Quality Inspector | 71% | 71% | 100% 2.3 | 100% 2.2 | 99% 4.2 | 100% 2.7 | 19 / 28 | 13 / 27 | 95% 4.6 | 100% 2.7 | 20 / 27 | 12 / 25 |
| 5-4 | Slagmaw | 74% | 74% | 100% 2.2 | 100% 2.1 | 96% 4.2 | 100% 2.6 | 19 / 28 | 12 / 27 | 92% 4.6 | 99% 2.7 | 20 / 28 | 12 / 26 |
| 5-5 | Goldbill | 68% | 68% | 100% 2.1 | 100% 2.0 | 100% 3.6 | 100% 2.2 | 16 / 26 | 8 / 22 | 100% 4.1 | 100% 2.4 | 17 / 26 | 8 / 22 |
| 5-6 | Sir Loin | 80% | 80% | 100% 2.1 | 100% 2.0 | 100% 3.5 | 100% 2.2 | 14 / 25 | 8 / 21 | 99% 3.9 | 100% 2.3 | 16 / 25 | 8 / 21 |
| 5-7 | The Motherlode | 76% | 76% | 99% 2.6 | 100% 2.5 | 88% 5.1 | 100% 3.1 | 19 / 30 | 13 / 28 | 75% 5.3 | 100% 3.1 | 20 / 28 | 12 / 26 |
| 5-8 | The Unfinished Colossus | 68% | 69% | 100% 2.3 | 100% 2.2 | 62% 4.7 | 100% 2.7 | 18 / 31 | 12 / 28 | 64% 4.9 | 100% 2.8 | 19 / 28 | 12 / 26 |
| 5-9 | Emberclaw | 78% | 78% | 100% 2.1 | 100% 2.0 | 100% 3.8 | 100% 2.2 | 16 / 26 | 8 / 22 | 99% 4.1 | 100% 2.3 | 17 / 26 | 8 / 21 |
| 5-10 | Cinderax | 90% 3.8 | 93% 3.8 | 100% 3.0 | 100% 2.9 | 98% 5.1 | 100% 3.1 | 15 / 24 | 9 / 20 | 92% 5.6 | 100% 3.3 | 17 / 25 | 9 / 20 |

Mini bosses, simulator minutes: test crowd 3.4 to 5.1 before, 2.2 to 3.1 after; live crowd 3.9 to 5.3 before, 2.3 to 3.1 after. Recovering on average: test crowd 17 of 33 before, 10 after; live crowd 18 of 30 before, 10 after.

### Floor 6

| Part | Guardian | Five at level: before | after | Ten | Thirty | Test crowd (33): before | after | recovering before | after | Live crowd (30): before | after | recovering before | after |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 6-1 | Tax Collector Goro | 78% | 78% | 100% 2.3 | 100% 2.1 | 95% 4.7 | 100% 2.7 | 17 / 28 | 10 / 26 | 96% 4.9 | 100% 2.7 | 18 / 27 | 9 / 24 |
| 6-2 | Tsuki | 67% | 67% | 100% 2.3 | 100% 2.1 | 65% 5.1 | 100% 2.9 | 18 / 29 | 12 / 27 | 79% 5.0 | 99% 2.8 | 18 / 27 | 11 / 25 |
| 6-3 | Sensei Iwao | 72% | 72% | 100% 2.3 | 100% 2.1 | 41% 5.2 | 99% 3.0 | 18 / 31 | 14 / 28 | 46% 5.0 | 100% 2.8 | 19 / 28 | 12 / 25 |
| 6-4 | Karasu | 65% | 65% | 100% 2.2 | 100% 2.0 | 64% 4.5 | 100% 2.5 | 16 / 29 | 9 / 23 | 64% 4.5 | 100% 2.5 | 17 / 27 | 9 / 22 |
| 6-5 | The Lady of the Fifth Floor | 69% | 69% | 100% 2.2 | 100% 2.1 | 74% 4.6 | 100% 2.5 | 17 / 29 | 9 / 23 | 68% 4.7 | 100% 2.6 | 17 / 27 | 9 / 22 |
| 6-6 | Grand Champion Marble | 66% | 67% | 100% 1.4 | 100% 1.3 | 26% 6.1 | 99% 3.2 | 19 / 31 | 12 / 27 | 22% 5.7 | 100% 3.2 | 18 / 29 | 11 / 24 |
| 6-7 | Lord Quackamoto of the Koi Pond | 70% | 73% | 100% 1.4 | 100% 1.3 | 4% 5.7 | 99% 3.3 | 19 / 32 | 12 / 27 | 9% 5.8 | 99% 3.3 | 18 / 29 | 12 / 25 |
| 6-8 | Akaoni | 68% | 75% | 99% 2.2 | 100% 2.1 | 0% | 59% 4.1 | 23 / 32 | 14 / 31 | 0% | 77% 4.0 | 21 / 29 | 14 / 28 |
| 6-9 | The Seventh Samurai | 68% | 68% | 100% 2.2 | 100% 2.0 | 0% | 56% 4.4 | 22 / 32 | 14 / 31 | 0% | 63% 4.3 | 21 / 29 | 14 / 28 |
| 6-10 | Shogun Kagemori | 91% 2.7 | 91% 2.7 | 100% 2.1 | 100% 2.0 | 7% 8.2 | 95% 4.2 | 19 / 32 | 12 / 26 | 8% 7.9 | 94% 4.3 | 19 / 29 | 11 / 24 |

Mini bosses, simulator minutes: test crowd 4.5 to 6.1 before, 2.5 to 4.4 after; live crowd 4.5 to 5.8 before, 2.5 to 4.3 after. Recovering on average: test crowd 19 of 33 before, 12 after; live crowd 19 of 30 before, 11 after.

### Why: heads against what the crowd deals (test crowd)

| Part | Heads before | Heads after | What the crowd deals | Health before | Health after | In play | Head rule alone (no cap): won, minutes, recovering |
|---|---|---|---|---|---|---|---|
| 4-1 | 17.9 | 16.0 | 15.8 | 1,111,360 | 993,000 |  | 100% 2.3, 9 / 19 |
| 4-10 | 15.1 | 12.2 | 12.7 | 1,729,910 | 1,391,260 |  | 100% 3.2, 12 / 21 |
| 5-1 | 14.9 | 11.8 | 12.3 | 1,242,340 | 985,070 | 1.01M | 100% 2.4, 14 / 22 |
| 5-2 | 14.8 | 11.7 | 12.1 | 1,262,300 | 993,060 | 1.03M | 100% 2.5, 13 / 23 |
| 5-10 | 13.7 | 9.9 | 10.5 | 1,924,270 | 1,387,800 |  | 100% 3.2, 12 / 22 |
| 6-1 | 13.5 | 9.7 | 9.9 | 1,369,240 | 981,600 | 1.43M | 100% 2.9, 15 / 26 |
| 6-3 | 13.2 | 9.2 | 9.5 | 1,386,190 | 968,620 | 1.45M | 100% 3.1, 18 / 27 |
| 6-10 | 12.5 | 8.2 | 8.4 | 2,037,240 | 1,331,100 |  | 87% 4.5, 18 / 29 |

The last column is what play shows after the library copy alone, before the four game lines are in: the minutes
are already there, the recovering count is about halfway.

### Five fresh players, every floor (400 fights a guardian, averages over a floor's ten)

| Floor | Two: before | after | Five: before | after | Ten: before | after | Thirty: before | after |
|---|---|---|---|---|---|---|---|---|
| 1 | 95.6% 3.63 | 95.6% 3.63 | 90.5% 3.34 | 90.5% 3.34 | 100.0% 2.04 | 100.0% 2.04 | 100.0% 1.33 | 100.0% 1.33 |
| 2 | 96.7% 4.26 | 96.7% 4.26 | 79.6% 3.75 | 79.6% 3.75 | 100.0% 2.52 | 100.0% 2.52 | 100.0% 1.90 | 100.0% 1.90 |
| 3 | 77.9% 4.43 | 77.9% 4.43 | 72.0% 3.60 | 72.0% 3.60 | 100.0% 2.66 | 100.0% 2.66 | 100.0% 2.23 | 100.0% 2.23 |
| 4 | 85.1% 3.83 | 84.4% 3.83 | 74.7% 2.63 | 74.8% 2.64 | 100.0% 2.17 | 100.0% 2.17 | 100.0% 2.01 | 100.0% 2.01 |
| 5 | 79.6% 4.12 | 77.8% 4.11 | 74.1% 2.81 | 75.9% 2.80 | 99.8% 2.30 | 99.9% 2.30 | 100.0% 2.18 | 100.0% 2.18 |
| 6 | 66.5% 3.66 | 66.5% 3.66 | 73.0% 2.52 | 72.1% 2.53 | 99.9% 2.06 | 99.9% 2.06 | 100.0% 1.92 | 100.0% 1.91 |

Wins and minutes. Floors 1 to 3 are identical to the fight. On floors 4 to 6 the cap clips a fresh player's very
worst slam or spit now and then: Dusty (4-8) 71 to 69%, the Unfinished Colossus (5-8) 68 to 69%, Marble (6-6) 66
to 67%, Lord Quackamoto (6-7) 70 to 73%, Akaoni (6-8) 68 to 75%, the other 22 mini bosses unchanged at 300 fights;
Osric 82 to 87%, Cinderax 90 to 93%, Kagemori 91 to 91% at 400. "tower tune" suggests the same edges as before.
A part's minutes for five do not change (the monsters and the pace rule are untouched for fresh players).

### Floors 1 to 3 (a few guardians)

| Part | Guardian | Five at level: before | after | Thirty at level: before | after | Test crowd (33): before | after | recovering before | after | Live crowd (30): before | after |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1-3 | The Brood Mother | 93% 3.0 | 93% 3.0 | 100% 1.2 | 100% 1.2 | 100% 1.3 | 100% 1.3 | 0 / 0 | 0 / 0 | 100% 1.3 | 100% 1.3 |
| 1-5 | Old Thornback | 88% 3.7 | 88% 3.7 | 100% 1.4 | 100% 1.4 | 100% 1.4 | 100% 1.4 | 0 / 0 | 0 / 0 | 100% 1.4 | 100% 1.4 |
| 1-10 | Viridia | 93% 5.1 | 93% 5.1 | 100% 2.4 | 100% 2.4 | 100% 2.2 | 100% 2.2 | 0 / 0 | 0 / 0 | 100% 2.5 | 100% 2.4 |
| 2-3 | The Frozen Warden | 79% 3.5 | 79% 3.5 | 100% 1.8 | 100% 1.8 | 100% 1.7 | 100% 1.7 | 1 / 4 | 1 / 4 | 100% 2.0 | 100% 1.9 |
| 2-5 | Emperor Quackers | 76% 4.3 | 76% 4.3 | 100% 2.2 | 100% 2.2 | 100% 2.1 | 100% 2.1 | 1 / 4 | 1 / 4 | 100% 2.4 | 100% 2.3 |
| 2-10 | Glacius | 78% 5.1 | 78% 5.1 | 100% 3.0 | 100% 3.0 | 100% 3.2 | 100% 3.1 | 3 / 6 | 2 / 6 | 100% 4.1 | 100% 3.6 |
| 3-3 | Master Kaze | 77% 4.2 | 77% 4.2 | 100% 2.4 | 100% 2.4 | 100% 2.6 | 100% 2.5 | 5 / 12 | 4 / 11 | 100% 3.3 | 100% 2.7 |
| 3-5 | Captain Quackbeard | 73% 3.3 | 73% 3.3 | 100% 2.0 | 100% 2.0 | 100% 2.4 | 100% 2.2 | 6 / 12 | 4 / 11 | 100% 3.0 | 100% 2.4 |
| 3-10 | Fulmina | 90% 4.0 | 90% 4.0 | 100% 2.9 | 100% 2.9 | 100% 3.7 | 100% 3.3 | 7 / 14 | 5 / 13 | 100% 4.6 | 100% 3.6 |

Five and thirty players of the level: the same before and after. The mixed crowds were fine there and get a
little quicker on floor 3 (the floor's bite damped the overcount), with one or two fewer recovering.

### Ten mixed players (one at 999, two in the hundreds, seven under 250)

| Part | Heads after | Before | After |
|---|---|---|---|
| 4-1 | 3.9 | 2% 4.6 | 52% 3.0 |
| 4-10 | 3.4 | 17% 6.0 | 100% 4.1 |
| 5-1 | 3.3 | 0% | 38% 2.8 |
| 5-10 | 3.0 | 13% 6.8 | 100% 4.7 |
| 6-1 | 3.0 | 0% | 31% 3.6 |
| 6-10 | 2.8 | 0% | 100% 5.8 |

Before the change such a stream could not beat a mini boss on floors 4 to 6 at all in the simulator; now it wins
a third to a half of them and every floor boss. A stream like that rarely stands on floor 4, so this is a side
effect, not an aim.

## What the numbers say against the aim

- **Mini bosses, crowd of 30 to 33 mixed players:** 2.0 to 2.8 simulator minutes on floor 4, 2.2 to 3.1 on floor
  5, 2.5 to 3.3 on floor 6 except Akaoni and the Seventh Samurai (4.0 to 4.4). In play that should be about 3 to
  4.5 minutes on floors 4 and 5 and 4 to 5 on floor 6, where it was 3.5 to 8.3. Floor 6 is a little heavier than
  floor 4, not twice as long.
- **Floor bosses, the same crowds:** 3.1 to 3.3 simulator minutes on floors 4 and 5 and 4.2 to 4.3 on floor 6:
  about 5 to 7 in play.
- **Recovering:** on average 7 of 33 on floor 4, 10 on floor 5 and 12 on floor 6, where it was 11, 17 and 19. That
  is a third or less on average. The worst moment of a fight is still 17 to 31: when a guardian's helpers and a
  slam land together, most of the under-leveled two thirds are down at once. See the owner's calls.
- **Five fresh players:** inside their bands (mini bosses 65 to 80%, floor bosses 87 to 93%), part time unchanged.
- **Thirty players of the part's level:** unchanged, 1.3 to 2.5 simulator minutes on mini bosses (about 2 to 4 in
  play) and 2.0 to 2.9 on floor bosses (about 3.5 to 4.5 in play).

## What to play to confirm (with the test crowd)

1. **5-1 Big Bertha (part 41)**: the worst of the measured ones (8.3 minutes). Expect a fifth less health (the
   simulator: 1.24M to 985,000; in play it was 1.01M, so about 800,000), 4 to 5.5 minutes, no enrage, about 10
   recovering on average once the four lines are in. Bertha's fight ran 2.4 times the simulator's minutes where
   the others ran 1.1 to 1.6 times; if she still takes over six minutes it is her own moves and not this rule.
2. **6-3 Sensei Iwao (part 53)**: expect three tenths less health (about 1.0M instead of 1.45M) and about 3.5 to
   4.5 minutes. **6-1 Tax Collector Goro (part 51)** the same: about 1.03M instead of 1.43M, about 4.5 minutes.
3. **4-1 Sergeant Ironjaw (part 31)**: the check that floor 4 did not get too quick: a tenth less health, about 3
   minutes.
4. **6-8 Akaoni (part 58) or 6-9 the Seventh Samurai (part 59)**: the two the simulator still does not like (the
   crowd wins 56 to 77% in 4.0 to 4.4 simulator minutes, 14 recovering on average; it won none before). If the
   crowd fails or the fight passes six minutes, see the owner's calls.
5. **A floor boss, 6-10 Shogun Kagemori (part 60)**: the simulator's crowd won 7% before and wins 94 to 95% now, in
   4.2 simulator minutes (about 6 to 7 in play), with a third less health (1.33M instead of 2.04M in the
   simulator).
6. One whole part with the crowd, for the pace: the monsters' health follows the same heads, so a mixed crowd's
   monsters have about a fifth less health on floor 5 and the part goes a little quicker than before. It was
   slower than the pace rule aims for (the rule assumed the heads were real); it should now be nearer the aim.

Watch the health number at the start of each fight first: it is the quickest check that the game has the rule.

## Played after the change (2026-12-01)

The game with the new library and the cap on slams and spits, the test crowd, each guardian called with the usual
gathering. "Down" is knocked out or recovering.

| Part | Guardian | Crowd | Health | Minutes before | Minutes now | Down on average | At worst |
|---|---|---|---|---|---|---|---|
| 4-1 (31) | Sergeant Ironjaw | 35 | | 3.5 | 3.4 | 8 | 20 |
| 5-1 (41) | Big Bertha | 35 | | 8.3 | 4.5 | | |
| 6-3 (53) | Sensei Iwao | 35 | 1.02M | 5.5 | 4.2 | | |
| 6-3 (53) | Sensei Iwao | 33 | 1.02M | | 6.2 | 14.0 | 21 |
| 6-9 (59) | The Seventh Samurai | 35 | 1.04M | | 9.2 (edge 1.0) | | |
| 6-9 (59) | The Seventh Samurai | 33 | 1.04M | | 8.4 and 7.8 (edge 0.75) | 12.9 | 25 |
| 6-10 (60) | Shogun Kagemori | 35 | | | 7.4 | | |

What that says:

- **Floors 4 and 5 and the floor boss are inside the aim.** Bertha went from 8.3 minutes to 4.5, Kagemori falls in
  7.4 (the aim for a floor boss is 5 to 8).
- **Who is in the crowd matters more than the part.** The crowd of 33 is the crowd of 35 without its two strongest
  characters (they did not join in the last sessions). Those two alone are the difference between 4.2 and 6.2
  minutes on Sensei Iwao. The other 33 deal about 2,850 damage a second between them on part 53 and on part 59
  alike (per player the two fights match: the median of each player's part 59 rate over their part 53 rate is 1.00),
  and nine of them deal nine tenths of it.
- **Part 59 is slower than part 53 by a quarter with the same players** (7.8 against 6.2 minutes). Players in a
  guardian's fight only ever go for the guardian or its helpers, and neither guardian calls helpers; on part 59
  about a fifth of what the crowd deals is area damage landing on the place's other monsters beside the guardian
  (1.33M dealt against 1.04M of health; on part 53 it is 4%), so what reaches the guardian is about 2,230 a second
  against 2,750. Why the guardian itself takes less there is not pinned down: it is six parts higher for the same
  players, and its edge is 0.75 against 0.7.
- **Recovering near the fight was tried and taken out again.** The Inner Gate's arrival is 315 m from its guardian
  (170 m in the Dojo), so the knocked out were made to get up 40 m short of the guardian instead: 9.4 minutes with
  it against 9.2 without. The time down is the recovery, not the walk.
- **The two late guardians' edges came down** to the floor's others (Akaoni 1.25 to 0.9, the Seventh Samurai 1.0
  to 0.75; RavenNest c02c3914). Worth about a minute on part 59.

So floor 6's ordinary guardians take this crowd six to eight minutes when its two strongest are away and four to
five when they are there. Two thirds of the test crowd are 200 to 700 levels under floor 6; a stream that stands on
part 59 has climbed 58 parts to get there and will be stronger than that. Left as it is; see the owner's call 3.

## The owner's calls

1. **The cap's size.** Two fifths of health for a whole blow (a slam 24%, a spit 48%). At 0.3 one or two fewer
   recover on average, and more of a fresh player's worst slams are clipped (not measured for five). At 0.5 five
   fresh players never meet it on floors 1 to 4 and two more of the crowd recover on average. Or no cap at all:
   then only the first part of the rule is in, the minutes are the same and 9 to 18 recover on average.
2. **The worst moment.** "No more than a third recovering at any time" is met on average, not at the worst
   moment (17 to 28 of 30 to 33), for a crowd of which two thirds are 200 to 700 levels under the part. Getting
   the peak under a third would take sparing such players much more (a far lower cap, or a shorter recovery for
   them). My advice: judge by the average; they are there for the ride and the exp, and they are back in 40
   seconds.
3. **Akaoni and the Seventh Samurai (6-8, 6-9).** Both slam more often than the others (every third and fourth
   blow, with a blow every 3 and 2.2 seconds) and hit hard (power 1.2 and 1.15). Their edges are down to the
   floor's others since 2026-12-01 (see "Played after the change"); the Seventh Samurai still takes the test crowd
   without its two strongest about eight minutes, Sensei Iwao six. If floor 6's guardians should fall faster to a
   weak crowd, the number is their health (a HealthPool of 0.85 on the floor's mini bosses is about a minute),
   then "tower tune" so five players stay at about 66%. My advice: leave it until a real stream has stood there.
4. **Poison on floor 6.** Decided 2026-12-01: the poison stays as it is, and the game says what a floor deals.
   `!tower info` adds the floor's element, the asking player's own resistance to it and what its monsters are
   weak to, chat is told once when a stream reaches a new floor, and the tower panel's floor map says it under
   the floor's name (the website's tower page did already).
5. **Crowds of the part's level are quick.** Thirty at-level players take a floor boss in about 3.5 to 4.5 minutes
   of play, under the 5 to 8 aimed for, and Kagemori falls to them faster (2.0 simulator minutes) than Osric and
   Cinderax (2.8 and 2.9). This rule does not touch that; the floor boss's pool (FloorBossPool 1.8) would.
6. **Counting as what you deal can be played.** A player counts by their strength when the fight is set up, so
   a strong player who takes their gear off for that moment counts as a twentieth of a head. That was true before
   too (a quarter then). If it is ever seen, the game should take each player's highest strength seen on the part.

## How to rerun

In `RavenNest/src/tools/RavenNest.CombatSimulator` (Release build):

- `dotnet run -c Release --no-build -- tower 400` and `tower tune 300`: five, ten and thirty fresh players.
- `dotnet run -c Release --no-build -- tower crowd 100 31,41,42,51,53,60`: the crowds on those parts.
- The old rule for a before column: add `HEAD=1:0.25 CAP=10` to `tower crowd` and `CAP=10` to `tower`.
- `CAP=0.3` tries another cap, `HEAD=power:least` another way to count heads, `REACH=0.6` a slam that reaches
  only that share of the crowd.

Tests: `ACrowdCountsAsWhatItDeals` and `AGuardiansSlamTakesAShareOfAPlayersHealthAtMost` in TowerWorldsTests
(318 tests pass).
