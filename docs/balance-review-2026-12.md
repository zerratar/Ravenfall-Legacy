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
```

`classes` takes other numbers for a skill (`<skill>.MaxTargets`, `.Amount`, `.Cooldown`, `.Tier`), `pack=<n>` and
`brief` (only the tables with the trees and reach). Limits of the model: one fighter alone, the pack refilled as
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

**Still open**: the Elements endings at 999 in packs (1.55), the ranged and magic endings against bosses (1.3 to
1.4), and bows and staffs with no skill points at low levels (0.6 of melee alone). A character's mastery and its
Legendary's level are worked out with its gear, so a level-up shows at the next change of gear or arrival.
