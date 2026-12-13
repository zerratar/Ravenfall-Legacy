# Balance review: Luan's feedback and the classes against each other (2026-12-01)

Luan (combat level 849, active, not maxed) wrote on Discord on 2026-11-30 that the new systems gate too much behind
levels most players will not see for years, and later that mages out-damage everyone in the tower. The owner asked
for a look at each point with the real numbers, a sweet spot rather than Luan's exact figures, and class simulations
(none had been run: every table so far compared a class with itself, or a group with the tower).

Section 7 was the proposal. The owner took it whole on 2026-12-01 ("go by your recommendations and build all of
it"); **section 9 is what was built**, where it differs from the proposal, and what it measured.

Who plays (production backup of 2026-11-26, characters used in 14 days, by their highest combat skill): under 100:
42%, 100 to 249: 20%, 250 to 399: 8%, 400 to 599: 7%, 600 to 799: 8%, 800 to 949: 4%, 950 and up: 11%. So 62% are
under 250, 77% under 600 and 89% under 950.

## 1. Skill trees: the points are there, the levels are the gate

Luan asked for enough points to finish one branch with one of its three endings at 250, a second at 500, a third at
750 and a fourth at 999. The numbers (simulator, `points`):

| Tree | tier 0 | tier 1 | tier 2 | tier 3 | all below the ending | with an ending (15) |
|---|---|---|---|---|---|---|
| Might | 8 | 15 | 23 | 20 | 66 | 81 |
| Precision | 10 | 15 | 31 | 44 | 100 | 115 |
| Marksman | 8 | 15 | 23 | 20 | 66 | 81 |
| Elements | 8 | 25 | 31 | 10 | 74 | 89 |
| Bulwark | 13 | 25 | 38 | 20 | 96 | 111 |
| Restoration | 8 | 25 | 31 | 22 | 86 | 101 |
| Vitality | 8 | 20 | 23 | 10 | 61 | 76 |
| Hunter | 8 | 15 | 15 | 10 | 48 | 63 |

Points earned from combat levels (one point per 10 levels up to 1,000 levels in all, then one per 35):

| Level of the trained skills | all 8 at it | 4 at it, 4 at a third | 3 at it, the rest untrained |
|---|---|---|---|
| 100 | 80 | 53 | 30 |
| 250 | 128 | 109 | 75 |
| 500 | 185 | 147 | 114 |
| 750 | 242 | 185 | 135 |
| 999 | 299 | 223 | 157 |

- **Points are not the problem early.** A player with four skills at 250 has 109 points: enough for a whole tree and
  its ending.
- **The gate is the tree's own skill level**: tiers open at 1, 100, 300, 600 and **the endings at 999**. At 250 a
  player can spend 23 to 38 points in a tree and has to scatter the rest over trees they do not play. Tier 3 (600)
  is open to 23% of the characters, an ending to fewer than 11%.
- **Late, points are thin**: from 250 to 999 the typical player earns 114 more, a little over one tree.

So Luan is right about the feeling (nothing to work toward that is in reach), though the cause is the level gates.

## 2. Legendaries: 950 on paper, 999 in fact

A Legendary asks for 950 in its skill to be worn and found, a fight on the tower's top floor, **and a chosen ending**
in its tree. An ending needs 999. So finding one needs 999 today, which 89% or more of the characters do not have,
and Luan (849) cannot either. Luan's figure was 666.

A Legendary's numbers are the best normal item of its type plus 10% (rank 1) to 20% (rank 5). Simply lowering the
level to 666 would hand a level 666 player a weapon better than everything from 700 to 999.

## 3. Rings: Luan is right

The melee and ranged rings in the item list:

| Ring | Melee power / aim | Ranged power / aim | Armor | Also |
|---|---|---|---|---|
| Warriors Might Ring (older) | 35 / 30 | | 12 | crit damage 10% |
| Owls Eye Ring (older) | | 40 / 25 | 15 | crit chance 5% |
| Wardens Thornband (tower floor 1) | 12 / 12 | 6 / 6 | 10 | |
| Embersmith Band (tower floor 2) | 22 / 22 | 10 / 10 | 18 | fire 3%, ice resistance 8% |
| Windlass Band (tower floor 3) | 30 / 30 | 14 / 14 | 26 | poison 3%, lightning resistance 8% |

The tower's best ring has less melee power than the old Warriors Might Ring and no crit damage. For an archer it is
far behind the Owls Eye Ring (14 against 40).

## 4. Amulets: Luan is right

The tower's three amulets are all magic: Bramble Charm (magic 10 / 10), Frostbeard Amulet (18 / 18), Bottled
Lightning (26 / 26). Its three rings are melee with a little ranged. So a mage gets no tower ring and a melee or
ranged player no tower amulet: everyone has one slot the tower gives nothing for. The older amulets cover all three
(Knights Emblem melee 38, Windcallers Amulet ranged 38, Archmages Pendant magic 38), and all three beat the tower's.

All jewelry tops out near 40 power, against weapons of 900 at the top: flat numbers mean nothing at high levels.

## 5. Milestone looks

Nothing exists for reaching 250, 500, 750 or 999 except the Legendary glow. A good idea, cheap next to the rest: the
glow's machinery (a light and halo on the weapon, a setting, off in potato mode) can carry it.

## 6. The classes against each other

Simulator (RavenNest `src/tools/RavenNest.CombatSimulator`): `classes`, `crowd` and `points` are new. A fighter of
each style in the standard kit of its level, alone, 300 seconds, damage per second; the same enemies for everyone
(their level, three quarters of the kit's armor). Every style swings every 1.5 s in the game; a blade reaches 2.4 m,
a bow and a staff 15 m; players walk at 6 m/s.

### Without skill points: melee leads

Damage per second against one enemy, as a share of melee's:

| | 50 | 150 | 300 | 500 | 750 | 999 |
|---|---|---|---|---|---|---|
| Ranged | 0.61 | 0.74 | 0.81 | 0.86 | 0.88 | 0.89 |
| Magic | 0.61 | 0.74 | 0.81 | 0.86 | 0.88 | 0.89 |

The bow's and the staff's kits are the same numbers, and under the melee kit. Fair enough alone: they strike from
safety.

### With the trees: the mage runs away in packs

Every node of the style's tree that the level opens, the loadout used on cooldown, reach counted (the next enemy is
in a bow's or staff's reach in 0.5 s, a blade walks 2 s). Against **Melee with the Might tree** = 1.00:

| Pack of 4 | 50 | 150 | 300 | 500 | 750 | 999 |
|---|---|---|---|---|---|---|
| Melee, Precision only | 0.77 | 0.69 | 0.69 | 0.68 | 0.69 | 0.68 |
| Melee, Might and Precision | 1.06 | 1.09 | 1.23 | 1.20 | 1.24 | 1.09 |
| Ranged, Marksman | 0.55 | 0.68 | 0.91 | 1.01 | 0.95 | 1.01 |
| **Magic, Elements** | 0.79 | 1.02 | **1.61** | **2.02** | **1.95** | **2.15** |

| Pack of 8 | 50 | 150 | 300 | 500 | 750 | 999 |
|---|---|---|---|---|---|---|
| Melee, Precision only | 0.77 | 0.68 | 0.56 | 0.57 | 0.55 | 0.48 |
| Ranged, Marksman | 0.55 | 0.67 | 1.00 | 1.16 | 1.06 | 0.90 |
| **Magic, Elements** | 0.89 | 1.15 | **1.93** | **2.58** | **2.41** | **2.24** |

Against one enemy the same builds are close (magic 0.86 at 150, 0.99 at 300, 1.18 at 500, 1.25 at 999), and against
a boss too until the endings (ranged 1.34 and magic 1.41 at 999).

**So Luan is right, and it is the area skills.** The tower is packs. The numbers behind it:

| | Tier 0 | Tier 2 | Tier 3 |
|---|---|---|---|
| Might | Cleave: 3 enemies, 0.8 of a blow, every 8 s | Whirlwind: 12 around, 1.0, every 14 s | Leap |
| Precision | none | none | none |
| Marksman | Multishot: 3 enemies, 0.7, every 10 s | Arrow Rain: 12, damage over 4 s, every 25 s | |
| Elements | Fireball: 5 enemies, 1.0, every 8 s | Chain Lightning: 5 enemies, 0.8, every 14 s; Toxic Cloud: 10 enemies, twice a blow over 6 s, every 20 s | Meteor (bosses) |

A mage's first skill already hits more enemies harder than a fighter's or an archer's, it gets two more area skills
at tier 2, and its skills are elemental: an element is slowed by only half the enemy's armor, and burns and jumps
on top. The Precision tree (Attack, which most melee players train) has no area skill at all: a Precision-only
fighter does 0.5 to 0.7 of a Might fighter in packs, a third to a fifth of a mage.

Why archers are not up there with the mages, though they have the same reach: their tree has the fighter's area
skills, not the mage's.

### Reach in a crowd: real, but smaller

A group of thirds with no skill points, enemies appearing at a distance one after another (`crowd`). Each style's
share of the damage, 1.00 being an equal share:

| Enemy appears at | it lives | melee | ranged | magic |
|---|---|---|---|---|
| 8 m | 2 s | 0.89 | 1.07 | 1.05 |
| 15 m | 2 s | 0.49 | 1.25 | 1.26 |
| 25 m | 2 s | 0.33 | 1.34 | 1.33 |
| 15 m | 5 s | 0.91 | 1.04 | 1.05 |
| 15 m | 12 s | 1.06 | 0.96 | 0.97 |

Reach decides only when enemies die within a couple of seconds of being seen: a strong crowd on a weak part. Then a
blade gets a third to a half of its share. When enemies live five seconds or more it costs melee about a tenth, and
with tougher enemies melee leads again. A gap closer (the owner's idea) answers exactly the first case.

## 7. Proposal

One package, to be tuned once more with a crowd before it ships. Each line can be taken or left by itself.

**A. Open the trees sooner; keep something for 999.**
- Tier levels **1, 60, 180, 350 and 500** (from 1, 100, 300, 600, 999). An ending at 500 is in reach of about a
  quarter of today's characters and is a goal the rest can see; Luan's 250 would make the last 750 levels of a skill
  add nothing to its tree.
- Points after the first 1,000 levels: **one per 25** (from 35). The typical player (four skills trained) then has
  113 at 250, 166 at 500, 220 at 750 and 273 at 999: the first tree by 250, a second with its ending around 500 to
  600, a third by 999. All eight skills at 999: 379 (from 299).
- **For 999**: a mastery rank on the chosen ending (stronger numbers, only at 999 in the tree's skill), and the
  milestone look of section E. To design.

**B. Legendaries at 666, growing into the best.**
- Worn and found at **666** (the Dark Fortress's number, and Luan's), with the ending chosen (500 under A).
- Rank 1 is **as good as normal gear of about level 700**, and each awakening rank lifts it, so that rank 4 passes
  the best normal item and rank 5 is today's rank 5. A found Legendary is then a weapon to grow, not a jump over 300
  levels of gear; those who already own one lose nothing at rank 5 and little below it (to check case by case).

**C. Tower rings and amulets for everyone.**
- Every tower ring and amulet carries **melee, ranged and magic** power and aim alike, so no class has an empty slot.
- Floor 1 to 3 at **20, 32 and 44** (from 12, 22, 30 for rings and 10, 18, 26 for amulets): floor 2's is level
  with the old rings, floor 3's is the best there is.
- From floor 2 a small **percentage** of power as well (1%, then 2%), so jewelry still counts at high levels.

**D. Milestone looks**: a faint aura at the feet from the highest combat skill: 250, 500, 750, 999 (bronze, silver,
gold, and one of its own at 999), with a setting, off in potato mode.

**E. The classes: lift the fighter and the archer, trim the mage a little.**

| Skill | Today | Proposed |
|---|---|---|
| Cleave | 3 enemies, 0.8 | 5 enemies, 1.0 |
| Whirlwind | 1.0, every 14 s | 1.3, every 10 s |
| Multishot | 3 enemies, 0.7 | 5 enemies, 1.0 |
| Arrow Rain | 2.0 over 4 s, every 25 s | 4.0 over 4 s, every 18 s |
| Fireball | 5 enemies | 4 enemies |
| Chain Lightning | 5 enemies | 4 enemies |
| Toxic Cloud | 2.0 over 6 s | 1.0 over 6 s |

With it, magic against Might (reach counted):

| | 50 | 150 | 300 | 500 | 750 | 999 |
|---|---|---|---|---|---|---|
| Pack of 3 | 0.64 | 0.85 | 1.04 | 1.40 | 1.35 | 1.59 |
| Pack of 6 (today 0.88, 1.13, 1.88, 2.39, 2.31, 2.35) | 0.59 | 0.76 | 0.98 | 1.27 | 1.31 | 1.60 |
| One enemy | 0.64 | 0.82 | 0.95 | 1.14 | 1.11 | 1.24 |

and ranged against Might in a pack of 6: 0.55, 0.64, 1.02, 1.18, 1.14, 1.10. A fighter with both melee trees is
1.06 to 1.21. The mage still leads from 500 up (its endings at 999 most of all), by a third and not by double; that
last part wants a second pass on the Elements endings.

- **Precision gets an area skill** at tier 1 (a sweeping strike on three enemies): today its players have none. To
  design and simulate.
- **A gap closer for melee** (the owner's idea): Leap is tier 3 today. A lighter one at tier 1 in both melee trees
  (a lunge to an enemy up to 12 m off, on a short cooldown, no stun) answers the crowd case of section 6.
- Not proposed: more raw damage for anyone.

## 8. How to rerun

(Since the build the simulator runs the new rules; the tables of section 6 are the old ones.)

```
cd RavenNest/src/tools/RavenNest.CombatSimulator
dotnet run -c Release -- points
dotnet run -c Release -- classes 40
dotnet run -c Release -- classes 20 brief pack=6 cleave.MaxTargets=5 cleave.Amount=1.0
dotnet run -c Release -- crowd 10
dotnet run -c Release -- endings 24
dotnet run -c Release -- endings 24 levels=999 sync=400
dotnet run -c Release -- daggers 200
```

`classes` takes other numbers for a skill (`<skill>.MaxTargets`, `.Amount`, `.Cooldown`, `.Tier`), `pack=<n>` and
`brief` (only the tables with the trees and reach). `endings` is section 10's table: every ending of the four damage
trees, and every pair for a fighter with both melee trees; `levels=`, `pack=`, `only=<class>`, `sync=<level>` (the
fight at that level with the build of the real one: a veteran on a tower part) and other numbers for an ending
(`wildfire=BURN_BONUS:120%;BURN_SPREAD:100%`). The rows with "twin" are dual wielders (section 11);
`twin.share=0.3`, `twin.speed=0.2`, `twin.strike=0.1` and `twin.blow=0.4` try other dual wield numbers (section 12). Limits of the model: one fighter alone, the pack refilled as
enemies fall, health held at 90%; the standard kits, no gems, pets or Legendaries; Leap's jump is not a movement.

## 9. Built (2026-12-01)

**A. The trees.**
- Tiers open at **1, 60, 180, 350 and 500** (the endings), for every tree, the trade trees and Beastmaster too
  (`SkillTrees.TierLevels`). The website's tree map and its texts follow.
- Points after the first 1,000 combat levels: **one per 25**. All eight skills at 999: 379.
- **Mastery**: with the tree's skill at 999 the chosen ending is a quarter stronger, every number of it
  (`SkillBuild.Passives` with the levels, `SkillTrees.MasteryBonus`). It is not a node and costs nothing. In the
  game it counts from the next time the character's gear is worked out (arriving, a change of gear).
- `SkillTrees.Version` is 2: everyone who had spent points gets a free respec.

**B. Legendaries.** Found and worn at **666**. Not by rank, as proposed, but **by the wearer's level** (simpler, and
nobody loses anything): the numbers are 70% of the item's at 666 and whole from 950, evenly in between
(`Legendary.LevelScale`), on top of the awakening ranks as before. At 666 that is about a tenth over the normal gear
of that level, as it is at the top. The game, the website's gear page and the item rows (their requirement) follow.

**C. Tower rings and amulets**: all six carry melee, ranged and magic power and aim alike, 20, 32 and 44 by floor,
and from floor 2 a share of power for every style (1%, then 2%).

**D. Milestone auras** (`MilestoneAura`): a ring of light at the feet from the highest combat skill, bronze from 250,
silver from 500, gold from 750, and at 999 one that slowly runs through the colors. Settings > Graphics >
"Milestone auras" (on by default), off in potato mode. Small and faint on purpose: every veteran in a crowd has one.

**E. The classes.**
- The area skills as proposed: Cleave and Multishot five enemies at a whole blow, Whirlwind 1.3 every 10 s, Arrow
  Rain 4.0 every 18 s, Fireball and Chain Lightning four enemies, Toxic Cloud 1.0.
- **Sweeping Strike** (Precision, tier 1): five enemies in front at a whole blow, every 8 s. First built at three
  enemies and 0.9, which left a Precision-only fighter at half of Might in a pack of six.
- **Charge** (Might) and **Lunge** (Precision), tier 1, 4 points: a fighter whose target is 4 to 12 m off dashes to
  it instead of walking, once every 8 seconds (`PlayerCombat.CloseGap`: on the navmesh, a straight way, never across
  a gap). They are not loadout skills: they take no slot and work by themselves, in the tower, in gates, in raids
  and breaks and on the islands.

**Simulated with the new rules** (reach counted, Charge and Lunge too), against Melee with Might = 1.00:

| Pack of 6 | 50 | 150 | 300 | 500 | 750 | 999 |
|---|---|---|---|---|---|---|
| Melee, Precision only | 0.57 | 0.88 | 0.65 | 0.63 | 0.64 | 0.62 |
| Melee, both trees | 1.06 | 1.10 | 1.11 | 1.01 | 1.01 | 0.98 |
| Ranged | 0.55 | 0.66 | 1.01 | 1.06 | 1.08 | 1.07 |
| Magic (1.88 to 2.39 before) | 0.59 | 0.77 | 0.97 | 1.18 | 1.29 | 1.55 |

Against one enemy: Precision 0.83 to 1.05, ranged 0.62 to 1.15, magic 0.64 to 1.21. Against a boss from 500 (the
endings now open there): ranged 1.27 to 1.43, magic 1.16 to 1.37, a fighter with both trees 1.2.

**Measured with a crowd** (the local server, 35 real characters of level 118 to 1,373 on tower part 11, each given a
class by turns and that class's tree as far as its levels allow: 22 melee, 7 ranged, 6 magic; three minutes): melee
1.08 of an equal share of the damage, ranged 0.92, magic 0.82 (0.98 without one mage who stood idle). 243 dashes,
Sweeping Strike 449 times, Cleave 465, Fireball 139. No class runs away.

**Still open** (the first two are section 10's): the Elements endings at 999 in packs (1.55), the ranged and magic
endings against bosses (1.3 to 1.4), and bows and staffs with no skill points at low levels (0.6 of melee alone). A character's mastery and its
Legendary's level are worked out with its gear, so a level-up shows at the next change of gear or arrival.

## 10. The endings, second pass (2026-12-01)

Section 9 left two things open: a mage's endings at 999 in packs (1.55 of a Might fighter) and "ranged and magic
endings on bosses, 1.3 to 1.4". The simulator has a table for it now (`endings`): each ending of the four damage
trees at 500, 750 and 999, what it adds to its own build and where it stands against Might's best ending in the
same fight.

### What the table showed first

- **The archer's lead on bosses was the simulator, not the game.** The class table's boss was endless: it never
  fell under 80% of its health, so Clean Kill's bonus on the healthy counted for the whole fight (+54%, +68%
  mastered), and nobody's bonus on the low ever counted. With a boss whose pool lasts 90 s (as the `paths` table
  always had), an archer's best ending on a boss was 0.94 to 1.00 of Might's, a mage's 1.10 to 1.24. `classes` is
  fixed too.
- **Wildfire was the one runaway**: +15% in packs at 500, +26% at 999, where Archmage and Eye of the Storm add 12%
  to 16%. A burn is not slowed by armor at all and jumps on every kill, so it grows with the level.
- **The mage's lead at 999 is mostly the model's armor, not its endings.** Without any ending it is already 1.23 of
  Might's best there (1.02 at 500, 1.09 at 750). An element is slowed by half of armor's cut, and the model's
  level 999 enemies have 1,973 armor. No enemy in the game has that: the most armored island enemy has 1,372 (the
  Elven Soldier), the others 810 and less, a tower enemy 70 + 2 a level (870 at 400). The 750 column (1,493 armor)
  is the nearest to the game's top; for the tower it is the synced table below.
- **An archer has one damage tree, a fighter two.** With both melee trees and an ending of each (209 points; a
  bow's tree and ending cost 81, a staff's 89) a fighter is at 1.4 against one enemy and a boss and 1.26 in packs.
  The archer stood at 1.04 to 1.15, 1.06 to 1.08 and 0.94 to 1.00: a tenth under the mage everywhere, and far under
  that fighter.
- **Perfect Form was the best of its three nowhere** (+2% to +6% where Colossus gives +6% to +16%).

### What changed

| Ending | Before | Now |
|---|---|---|
| Wildfire | burns 150% stronger | burns **100%** stronger (the jump as before) |
| Deadeye | +12% ranged power, 15% armor ignored | **+16%**, **20%** |
| Clean Kill | +50% to the healthy, +30% crit damage | **+60%**, **+40%** |
| Volley | every third shot: a second enemy for the shot's damage | for **150%** of it |
| Perfect Form | +4% crit chance, +20% crit damage | **+5%**, **+25%** |

Nothing else: Might's three, First Blood, Flowing Steel, Archmage and Eye of the Storm are as they were, and so is
mastery (a quarter at 999).

### After (reach counted, against Might's best ending in the same fight)

Each class's best ending, at 500 / 750 / 999:

| | one enemy | pack of 6 | boss |
|---|---|---|---|
| Melee, Might (85 points) | 1.00 | 1.00 | 1.00 |
| Melee, Precision (124) | 1.06 / 1.05 / 1.06 | 0.63 / 0.63 / 0.62 | 0.79 / 0.79 / 0.79 |
| Melee, both trees, two endings (209) | 1.39 / 1.38 / 1.41 | 1.26 / 1.26 / 1.28 | 1.43 / 1.44 / 1.46 |
| Ranged (81), before 1.04 1.07 1.15, 1.06 1.08 1.07, 0.94 0.96 1.00 | 1.07 / 1.10 / 1.18 | 1.10 / 1.12 / 1.12 | 1.00 / 1.04 / 1.10 |
| Magic (89), before 1.55 in packs at 999 | 1.12 / 1.14 / 1.21 | 1.18 / 1.27 / **1.44** | 1.10 / 1.13 / 1.25 |

A veteran on a tower part (every skill at 999, the endings mastered, synced to level 400): ranged 1.05, 1.07 and
0.97; magic 1.04, 1.09 and 0.98; the fighter with both trees 1.42, 1.28 and 1.45. In the tower the mage does not
lead any more.

Within the trees (the `paths` table, level 999, a pack of four): Deadeye 1.28, 1.17, **1.44**; Clean Kill **1.29**,
1.21, 1.16; Volley 1.07, **1.25**, 1.11. Archmage **1.12**, 1.14, **1.20**; Wildfire 1.00, 1.12, 1.04; Eye of the
Storm 1.02, **1.20**, 1.06. Perfect Form 1.06, 1.06, 1.08; First Blood **1.16**, **1.17**, 1.08; Flowing Steel
1.06, 1.07, **1.12**.

### Measured with the crowd

The same 35 characters on tower part 11, three minutes, the builds of section 9 and an ending for those whose
skill is at 500 (eight of them: five Aftershock, two Volley, one Wildfire): melee **1.00** of an equal share,
ranged **1.13**, magic **0.84** (1.01 without the one "idle mage" of section 9, who turned out to be a character
with Magic 20 and a Black Staff, not a bug). A second run with Volley put back to 100% in the running game: 1.05,
1.04 and 0.77 (0.92). The two archers with Volley dealt 42,300 and 38,200 with it at 150% and 31,500 and 38,600 at
100%; the five fighters with Aftershock 34,300 to 37,200 and 36,000 to 44,300. One character's damage moves by a
fifth from run to run with nothing changed, so the crowd says "no class runs away", not more.

### Still open

- **The fighter with both trees leads against one enemy and a boss by about 1.4.** It pays for it (209 points
  against 81 or 89, two skills at 500, and it stands in the boss's reach where the model holds everyone's health at
  90%). Not touched; the owner's rule was no nerf without a plain reason.
- **Precision alone** is 0.6 of Might in packs and 0.8 on a boss. That is the tree (one area skill, no heavy
  single blow), not its endings.
- **Wildfire** is a little behind Eye of the Storm in small packs now (6% in a pack of four) and level with it in
  a pack of six.
- **Bows and staffs with no skill points** at low levels, as in section 9.

## 11. The Attack tree by itself (2026-12-01)

The owner: "give the attack tree some love too so its not all too weak just by itself", and: not every class has to
be 1:1 with every other. A class has more than its damage (a tank's armor and health, a bow's and a staff's reach, a
blade's risk up close), so the aim is "no tree is a trap", not equal columns.

### Where it stood

Precision alone with its best ending, against Might with its best (500 / 750 / 999): **1.06** against one enemy,
**0.63** in a pack of six, **0.79** on a boss. Why:

- **Packs**: its one area skill (Sweeping Strike) came at tier 1, where every other damage tree opens with one, and
  it had nothing beside Might's Whirlwind.
- **Single blows**: Flurry (three hits of 0.6 every 12 s) gave half of what Crushing Blow gives over the plain
  swings they replace.
- **Bosses, in the model only**: the model's fighter is alone and spent two swings in fifteen on Expose Weakness
  and Disarm, which pay for a group (everyone's damage on the target +15% for 6 s; the boss 30% softer for 5 s),
  not for the one who casts them. That is the tree's other worth, and the table cannot show it.
- **And the simulator had never counted Twin Blades**, the tree's own node. It does now (rows with "twin": a
  one-handed weapon in each hand, no shield, the off-hand at its share, 15% faster, Twin Strike). With them the
  Attack tree alone was already 1.3 against one enemy and 1.1 on a boss, and 0.77 in packs.

### What changed

- **Sweeping Strike is in the first tier** (level 1, 3 points; it was level 60, 5 points).
- **Thousand Cuts**, new, tier 2 (Attack 180, 8 points, after Deadly or Lunge): a cut for every enemy around you,
  up to eight, each 0.9 of a blow through half its armor, every 12 s. Lighter than Whirlwind (twelve enemies at 1.3
  every 10 s) and on fewer, but through armor, as the tree's Precision Strikes are.
- **Flurry**: three hits of **0.8** (0.6).
- No passive is changed: a fighter with both melee trees has all of them, and it leads already. Skills share the
  loadout's slots, so these lift the tree by itself more than they lift that fighter.

### After

Against Might with its best ending, each with its own best (500 / 750 / 999):

| | one enemy | pack of 6 | boss |
|---|---|---|---|
| Attack tree alone, two-hander or shield (before 1.06, 0.63, 0.79) | 1.08 / 1.12 / 1.08 | 0.87 / 0.88 / 0.86 | 0.88 / 0.87 / 0.85 |
| Attack tree alone with Twin Blades | 1.42 / 1.46 / 1.42 | 1.11 / 1.14 / 1.12 | 1.33 / 1.34 / 1.31 |
| Both melee trees, two endings | 1.42 / 1.46 / 1.40 | 1.27 / 1.29 / 1.30 | 1.49 / 1.52 / 1.51 |
| **Both melee trees, two endings, Twin Blades** | **1.83 / 1.83 / 1.76** | **1.67 / 1.68 / 1.68** | **2.18 / 2.25 / 2.26** |
| Ranged | 1.07 / 1.10 / 1.18 | 1.10 / 1.12 / 1.12 | 1.00 / 1.04 / 1.10 |
| Magic | 1.12 / 1.14 / 1.21 | 1.18 / 1.27 / 1.44 | 1.10 / 1.13 / 1.25 |

Before an ending (no skill at 500): at 50 the tree alone is 0.96, 0.97 (0.57 before) and 0.94; at 300 it is 1.02,
0.90 (0.65) and 0.91 (0.84). Between 60 and 180 it is still 0.82, 0.87 and 0.77: Might has Crushing Blow there and
the Attack tree's Flurry comes at 180. Left: moving Flurry down would move the nodes that ask for it.

In the game: the crowd of 35 on tower part 11 again, melee 1.03 of an equal share, ranged 1.07, magic 0.81.
Thousand Cuts fired (7 times: the crowd's fighters had four skills in their four slots already), so that run says
the skill works and that nothing moved, not what an Attack-only crowd does.

### Dual wielding is the strongest thing a fighter can learn (decided the same day: section 12)

Counting it showed more than the Attack tree's worth. Two one-handed weapons with all of Off-hand Mastery are
1,044 power where the best two-hander has 854, 15% faster, with Twin Strike on top: **1.3 to 1.5 times a
two-hander's damage at the same armor** (neither wears a shield). A fighter with both melee trees, two endings and
Twin Blades deals about **2.2 times** a Might fighter on a boss and nearly twice a mage. It costs 215 points and
Attack 350, and it stands in the boss's reach; it is still far outside what the rest of this review brought within
a third of each other. Nothing is changed. Two ways down, at level 750 (one enemy / pack / boss):

| | Attack tree with Twin Blades | Both trees, two endings, Twin Blades |
|---|---|---|
| As built: off-hand up to 80%, 15% faster, Twin Strike 15% | 1.46 / 1.14 / 1.34 | 1.83 / 1.68 / 2.25 |
| Off-hand up to 65%, 10% faster | 1.35 / 1.05 / 1.16 | 1.62 / 1.58 / 1.94 |
| Off-hand up to 60%, 5% faster, Twin Strike 10% | 1.25 / 0.98 / 1.05 | 1.54 / 1.46 / 1.76 |

The third is the recommendation if the owner wants it nearer: dual wielding stays the better choice for damage over
a two-hander (about a sixth), and the Attack tree alone stays level with Might. Or leave it: it is the newest toy,
and a two-hander could be given an edge of its own instead (it has no node today).

## 12. Dual wielding by the owner's rule (2026-12-01)

The owner on section 11's open call: "dps should be roughly the same as 2h weapon with difference in attack speed so
dual wielding does damage faster but doesnt do same max output per hit as a 2h (if we take into consideration that
both are maxed out)", "a different play style on melee". And: whoever picks the best options with the best gear
should have the upper hand over one who has not; not everything can match on all ends.

So: with everything learned a dual wielder deals about a two-hander's damage over time, in faster and lighter blows,
and the one who paid for all of it (32 points: Twin Blades 8, six ranks of 4) may come out a little ahead.

### What changed

| | Before | Now |
|---|---|---|
| The off-hand weapon's power and aim that count (Twin Blades) | 50% | **10%** |
| Off-hand Mastery, 3 ranks | +10% each, up to 80% | **+5%** each, up to **25%** |
| Swings while dual wielding | 15% faster | **25%** faster |
| Twin Strike, 3 ranks of 5% | an extra blow at the off-hand's share | an extra blow **half as strong as the swing** |
| Level sync (tower parts, gates, breaks) | everyone's melee power capped at the best two-hander of the level | a dual wielder capped at what two one-handed weapons of that level give |

A blow: the best one-handed weapon with a quarter of a second is 725 power, the best two-hander 854 (the test
character's pair of Elder Atlarus Swords: 729 against its two-hander's 821). The speed and Twin Strike (15% of
swings, half a blow: 7.5% more) make it up. Twin Strike had to change with the share: an extra blow at 25% of a blow
would be nothing.

**The level sync was a second runaway, found by playing it.** Synced down, a veteran's two swords and its two-hander
were both capped at the same number (the best two-hander of the part's level), so two swords hit as hard and kept
the speed: on tower part 11 the test character dealt 30,764 and 27,544 in two minutes with two swords and 23,277 and
23,165 with its two-hander, a quarter more. `Tower.CapGear` now caps a dual wielder (`CombatSheet.OffHandShare`) at
the row's weapon share times a one-handed weapon's share of a two-hander (0.71 of its power, 0.77 of its aim: the
upper ends of the item list from level 120, so nobody at a part's own level is trimmed) times one plus the off-hand's
share. After: 21,421 and 26,805 against 22,066 and 24,337, 4% more, in blows 8% lighter (339 against 370 on average).
Two runs each, and a run moves by a fifth with nothing changed: it says "level", not more.

### After

Two swords against a two-hander on the same build, each with its best ending (500 / 750 / 999):

| | one enemy | pack of 6 | boss |
|---|---|---|---|
| Attack tree alone (before: 1.31 / 1.30 / 1.31, 1.28 / 1.30 / 1.30, 1.51 / 1.54 / 1.54) | 1.08 / 1.05 / 1.05 | 0.98 / 0.96 / 0.98 | 1.10 / 1.10 / 1.11 |
| Both melee trees, two endings | 1.06 / 1.05 / 1.04 | 1.06 / 1.06 / 1.05 | 1.08 / 1.08 / 1.07 |

Packs are level or a little under: a skill is a multiple of a blow, the blow is lighter, and speed does not shorten
a cooldown. One enemy and a boss are a twentieth to a tenth over: that is the 32 points.

Against Might's best ending, as in section 11's table:

| | one enemy | pack of 6 | boss |
|---|---|---|---|
| Attack tree alone, two-hander or shield | 1.08 / 1.08 / 1.09 | 0.87 / 0.90 / 0.87 | 0.88 / 0.87 / 0.86 |
| Attack tree alone with Twin Blades (1.42 / 1.46 / 1.42, 1.11 / 1.14 / 1.12, 1.33 / 1.34 / 1.31) | 1.16 / 1.13 / 1.15 | 0.85 / 0.86 / 0.85 | 0.97 / 0.96 / 0.96 |
| Both melee trees, two endings | 1.42 / 1.41 / 1.42 | 1.28 / 1.29 / 1.29 | 1.50 / 1.49 / 1.52 |
| Both melee trees, two endings, Twin Blades (1.83 / 1.83 / 1.76, 1.67 / 1.68 / 1.68, 2.18 / 2.25 / 2.26) | 1.51 / 1.48 / 1.49 | 1.35 / 1.37 / 1.36 | 1.62 / 1.61 / 1.63 |

Twin Blades alone, before the six ranks (level 300, no endings): 1.01 of the same build's two-hander against one
enemy, 0.95 in a pack of four, 1.00 on a boss. So the node is not a loss on the day it is learned, and the ranks
are what put it ahead.

The fighter with both melee trees and two endings still leads the table by about 1.5 on one enemy and a boss. That
is 209 points and two skills at 500 against 81 or 89, and by the owner's second line it is meant to: left.

In the game (the local server, the level 999 test character, everything of dual wielding learned): power 729 with
the pair and +25% attack speed on its sheet; Twin Strike landed 55 of 400 swings for 4,555 on average where a swing
is 9,356 (half); on the island against enemies that die in one blow a swing was 9,356 on average and 22,883 at most
with two swords, 10,326 and 24,174 with the two-hander. Not measured with a crowd: no character of the crowd dual
wields.

## 13. Daggers (2026-12-13)

Daggers (docs/daggers-design.md, every default of the owner's calls): one for every weapon metal, a one-handed sword in
the item list, 0.85 of its sword's power (0.88 for the Elder metals), the sword's aim, +7.5% attack speed and -10% threat
each. An off-hand dagger's speed and threat count in full only beside a dagger in the main hand; a dagger draws no
2.5x sword threat; threat never goes under half; level sync caps the weapon part of melee power at 0.88 while a dagger
counts. The Rogue line takes 1% to 8% threat off (Nightstalker 5%, Nightfall 8%).

Measured with `dotnet run -c Release -- daggers 200`: one fighter on the same build (the Precision nodes its level opens,
no ending, Twin Blades from 180, all of Off-hand Mastery from its level), 200 runs of 300 s, health held at 90%, the
standard kits (the best sword and its dagger, the best two-hander). Damage a second against one enemy / a pack of 6 / a
boss (one boss pool a level: what a sword and a shield deal in 90 s):

| Level | two-hander | sword + shield | dagger + shield | sword pair | dagger pair | sword + off-hand dagger | dagger + off-hand sword |
|---|---|---|---|---|---|---|---|
| 50 | 41 / 71 / 43 | 37 / 64 / 39 | 38 / 67 / 40 | - | - | - | - |
| 100 | 89 / 151 / 87 | 76 / 129 / 74 | 78 / 132 / 76 | - | - | - | - |
| 200 | 214 / 457 / 210 | 172 / 364 / 163 | 171 / 347 / 160 | 215 / 419 / 210 | 221 / 430 / 213 | 215 / 419 / 209 | 213 / 415 / 207 |
| 300 | 356 / 771 / 365 | 284 / 604 / 278 | 279 / 572 / 271 | 353 / 701 / 362 | 361 / 713 / 364 | 352 / 698 / 359 | 346 / 683 / 351 |
| 500 | 772 / 1753 / 799 | 570 / 1270 / 554 | 557 / 1192 / 530 | 820 / 1684 / 857 | 825 / 1704 / 857 | 813 / 1670 / 854 | 807 / 1658 / 837 |
| 750 | 1175 / 2686 / 1222 | 861 / 1938 / 833 | 840 / 1811 / 790 | 1238 / 2563 / 1299 | 1249 / 2604 / 1300 | 1228 / 2540 / 1288 | 1218 / 2532 / 1268 |
| 999 | 1641 / 3826 / 1749 | 1199 / 2738 / 1152 | 1153 / 2544 / 1103 | 1725 / 3637 / 1841 | 1735 / 3672 / 1813 | 1723 / 3613 / 1808 | 1700 / 3572 / 1776 |

Ratios, level 200 / 300 / 500 / 750 / 999:

| | one enemy | pack of 6 | boss |
|---|---|---|---|
| dagger pair / sword pair | 1.03 / 1.02 / 1.01 / 1.01 / 1.01 | 1.03 / 1.02 / 1.01 / 1.02 / 1.01 | 1.01 / 1.00 / 1.00 / 1.00 / 0.98 |
| dagger pair / two-hander | 1.03 / 1.01 / 1.07 / 1.06 / 1.06 | 0.94 / 0.92 / 0.97 / 0.97 / 0.96 | 1.02 / 1.00 / 1.07 / 1.06 / 1.04 |
| sword pair / two-hander | 1.00 / 0.99 / 1.06 / 1.05 / 1.05 | 0.92 / 0.91 / 0.96 / 0.95 / 0.95 | 1.00 / 0.99 / 1.07 / 1.06 / 1.05 |
| dagger + shield / sword + shield (50 / 100 first) | 1.03 / 1.03, then 0.99 / 0.98 / 0.98 / 0.98 / 0.96 | 1.04 / 1.03, then 0.95 / 0.95 / 0.94 / 0.93 / 0.93 | 1.04 / 1.04, then 0.98 / 0.97 / 0.96 / 0.95 / 0.96 |
| sword + off-hand dagger / sword pair | 1.00 / 1.00 / 0.99 / 0.99 / 1.00 | 1.00 / 1.00 / 0.99 / 0.99 / 0.99 | 0.99 / 0.99 / 1.00 / 0.99 / 0.98 |
| dagger + off-hand sword / sword pair | 0.99 / 0.98 / 0.98 / 0.98 / 0.99 | 0.99 / 0.97 / 0.98 / 0.99 / 0.98 | 0.98 / 0.97 / 0.98 / 0.98 / 0.96 |

A dagger pair is level with a sword pair (0.98 to 1.03, inside the 0.95-1.05 asked for), so the power share stays as
designed. Its blows are lighter: a max hit 0.90 to 0.92 of a sword pair's, 0.75 to 0.82 with a shield, a two-hander's
1.11 to 1.21. A dagger and a shield is 3-4% ahead of a sword and a shield below level 100 (damage barely follows power
there) and 2-7% behind from 200 (packs most: area skills are multiples of a lighter blow); it gives up the sword's
threat. Mixing a sword and a dagger is no shortcut: 0.96 to 1.00 of a sword pair.

Threat, the multiplier on the damage an enemy counts (and that times the damage, against a two-hander's, one enemy at
999):

| | multiplier | threat a second |
|---|---|---|
| two-hander | 1.00 | 1.00 |
| sword + shield | 2.50 | 1.83 |
| dagger + shield | 0.90 | 0.63 |
| sword pair | 2.50 | 2.63 |
| dagger pair | 0.80 | 0.85 |
| sword + off-hand dagger | 2.44 | 2.56 |
| dagger + off-hand sword | 0.90 | 0.93 |
| dagger pair + Nightfall | 0.72 | |
| dagger pair + Nightfall + Gentle Presence | 0.50 (the floor) | |

A veteran synced down (its level 999 kit and build, `Tower.CapGear` at the level), dagger pair against sword pair, one /
pack / boss:

| Synced to | with the dagger scale | without it |
|---|---|---|
| 200 | 1.04 / 1.03 / 1.03 | 1.10 / 1.10 / 1.10 |
| 300 | 1.03 / 1.04 / 1.02 | 1.09 / 1.10 / 1.10 |
| 400 | 1.02 / 1.03 / 1.02 | 1.09 / 1.10 / 1.10 |

Without the scale the speed would be a tenth ahead under sync (the cap takes power, not speed); with it, level.

Crowds (a live crowd of 20 and of 35 at three tower guardians near sync levels 400, 750 and 999, 100 fights a cell; the
guardian held by the most threat; no builds, so all of Off-hand Mastery and no Twin Strike for those who switch; a third
of the characters at 180 and up switch): the crowd's heads, minutes and players down move by 0.2 minutes or less and
its wins by 3 points at most, so a crowd's damage does not change. Those who switch deal 37-40% of the crowd's
damage: on dagger pairs they hold 32-35% of the threat and the guardian stays on the strongest two-hander; on sword pairs
59-62% and a level 999 sword pair holds it. Daggers move aggro onto tanks and sword users, as designed.

Limits as in section 8, and: the sword's element on a dagger is counted, gems and Legendaries are not; the crowd's threat
is worked out from each player's damage a second, not fought blow by blow.
