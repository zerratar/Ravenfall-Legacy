# Daggers (design draft, 2026-12-13)

Discord suggestion 2026-12-08 (a dagger type for dual wielding: attack speed over damage, maybe lower threat, to pair with the
Rogue Nightstalker armor); owner 2026-12-13: "we should add in some". Not built yet; the owner's calls are at the end.

## What shapes it

- A one-handed sword draws 2.5x threat (`EnemyController.cs` about line 1239, `sword.Type == ItemType.OneHandedSword`). A dagger
  that is a plain one-handed sword would draw far MORE threat; daggers must be left out of that rule (most of the threat cut).
- An off-hand weapon's own stats count at the off-hand share (10-25%; `PlayerController.cs` about 3400-3420, website
  `GearService.cs` about 880-905); gems and enchantments in full. An off-hand dagger's speed would count at a tenth to a quarter.
- Every melee weapon swings every 1.5 s; speed only comes from `GearStat.AttackSpeed`, capped at 2.0.
- Damage barely follows power below level 100 (`MaxHit = 10 * ((L+3) * (0.00175P + 0.1) + 1.05) * 0.95`).
- Level sync (`Tower.CapGear`) caps power but keeps attack speed: a synced veteran with low-power fast weapons would be about 12%
  ahead (the balance review's section 12 kind of runaway). Must be handled.
- The katana is a `TwoHandedSword` told apart by name: kinds inside a type are a pattern. Twin Blades unlocks at Attack 180.
- Nightstalker is tier 5 (level 200) of the Rogue line (Cutpurse ... Nightfall): crit chance, attack speed 1-8%, melee power,
  evasion, no threat stat. Negative threat has a precedent (Healing tree Gentle Presence THREAT -8% x5).
- Models: Polygonal Fantasy Pack Dagger 01-03 (prefabs in `Assets/Prefabs/Character/Weapons/Daggers/`), Ventuar Emerald Dagger
  and Shiv (same atlas as the Iron-Phantom swords), ElvenRealm `SM_Wep_Dagger_01-09` (six already in
  `Resources/Character/Weapons/Swords/Other/`, unused), FantasyKingdom, Pirates, Samurai tanto/kunai, and in `Assets/Synty`
  PirateRealm, SamuraiEmpire, VikingRealm and HorrorMansion knives.
- Animations: the RPG pack has `Dagger-Attack-R1..R3` and `L1..L3`; `PlayerAnimationController.controller` uses Weapon 0-9 (9 is
  Dual Wield), so 10 and 11 are free.
- Bug found: `TowerHandler.WorkWeaponAnimation` never maps to 9, so dual wielders in a tower town swing like one sword.

## Design

- Identity: a dagger stays `ItemType.OneHandedSword`, told apart by a shared fixed-id list (`RavenNest.Combat.Daggers.ItemId`
  = MD5 of "ravenfall-dagger-" + metal, `IsDagger`), so slots, off-hand, sockets, outfits, marketplace and protocol just work.
  (Alternative: a new `ItemType.Dagger`, about 15 switches in both repos, older games could not equip it.)
- 28 items, one per weapon metal, "<Metal> Dagger", required Attack = the sword's, power = sword x 0.85 (x 0.88 for Elder metals),
  aim = the sword's, ExtraStats `ATTACK_SPEED:7.5%;THREAT:-10%` (themed metals add their element: Dragon fire, Abraxas poison,
  Phantom ice, Ether lightning, 25% / 35% Elder). Numbers follow the sword at every start.
- Rules: main-hand dagger +7.5% speed, -10% threat; an off-hand dagger counts its speed and threat in full only beside a
  main-hand dagger (else at the off-hand share; without this a sword + off-hand dagger is about 4% ahead of everything); no 2.5x
  sword aggro; threat floor `CombatMath.MinThreatMultiplier = 0.5`; level sync scales the weapon part of the melee cap by the
  dagger share (`Daggers.SyncScale`, sheet `CombatSheet.Daggers`); melee only.
- Numbers (all learned, 25% off-hand share, Twin Strike): dagger pair / sword pair 1.01-1.03 from 200 to 999 (0.99-1.01 with
  +23% other speed), dagger pair / best two-hander 1.12-1.24 (sword pair is 1.11-1.21 today), blows about 12% lighter; at 999
  dual-wield speed 1.40 vs 1.25. Below level 100 a dagger + shield is 3-7% ahead but loses the sword's threat. Packs expected
  0.95-0.97 of a sword pair (measure). Threat: two-hander 1.0, one-handed sword main 2.5, dagger + shield 0.9, dagger pair 0.8,
  + full Nightfall 0.72. Synced veteran: without the fix 1.12x a sword pair, with it 1.00-1.03.
- Crowds: crowd damage unchanged; aggro moves onto tanks and sword users; area attacks hit everyone; the 0.5 floor keeps anyone
  targetable. Measure: no crowd character dual wields yet.
- Sources: crafting 2 bars + 1 Leather at the sword's Crafting level minus 1 (`EnsureExactCraftingRecipe`); no recipe for Black
  and Elder Black (drops 0.05 in dungeons/raids, Elder Black in tier 4 with Slayer 100); vendor price from the recipe; no tower
  chest daggers yet; a Legendary dagger pair later on the Eclipse pattern.
- Rogue synergy: the line's speed and crit already scale; recommended a fifth stat `Threat -1% .. -8%` (Nightstalker -5%,
  Nightfall -8%); equip best picks a dagger pair for Rogue wearers or `!equip rogue`. No new set-bonus system.
- Models: 14 prefabs in `Assets/Resources/Character/Weapons/Daggers/` built by `tools/items/dagger-prefabs.cs` (Bronze/Steel
  Polygonal Fantasy daggers, Iron-Phantom Ventuar Emerald Dagger with the sword's material, Rune/Dragon Ventuar Shiv,
  Lionsbane FantasyKingdom, Ether/Ancient/Atlarus ElvenRealm), fitted in Ravenfall > Equipment Fit, icons via
  `tools/items/dagger-icons.txt` and a copy of `fabled-icons.cs`.
- Animations: phase 1 reuses Weapon 1 (sword) and 9 (dual); phase 2 adds Weapon 10 "Dagger" and 11 "Twin Daggers" with the RPG
  pack clips, one helper `PlayerAnimationController.MeleeWeaponAnimation(player)` (also fixing the tower town's missing 9), and
  must pass `PlayerAnimatorDeadEndTests`.
- Website: GearService pair rule and a Daggers row, "Off-hand dagger" label, wiki filters and a Daggers section, gear export with
  the 14 prefabs, news post.
- Texts: "Only a one-handed sword, axe or dagger can be held in the off-hand, and {itemName} is not one." / "You hold {main} and
  {offHand}. Quick, quiet work." / "You have no dagger you can wield yet. They are crafted from 2 bars and 1 Leather." /
  "{itemName} is your only dagger, and it is in your main hand. Daggers do best in pairs." / item: "A {metal} dagger: lighter
  blows than a sword, but quicker, and enemies mind it less. Best in pairs."

## Steps

1. RavenNest.Combat `Daggers.cs` (metals, ids, shares, speed/threat, `Count`, `PairStats`, `SyncScale`), `CombatSheet.Daggers`,
   `Tower.CapGear`, `MinThreatMultiplier`, the Twin Blades text; copy the dll to the game.
2. Models: `GearScore` (a dagger scores as its sword equivalent minus 1, plus 1 for those who prefer daggers), outfits.
3. Server `GameData.Daggers.cs` (`EnsureDaggers` after `EnsureClassGear` for Leather, before `ApplyVendorPrices`), the Rogue
   threat row, equip best with deterministic ties.
4. Game: the pair rule in `PlayerController` stats, `CombatRules.Sheet`/`ThreatBonus` floor, the `EnemyController` sword aggro
   exclusion, equip best, `!equip daggers`, texts, the details window row; phase 2 animations.
5. Assets (prefabs, fits, icons). 6. Website. 7. Simulator rows (one enemy, pack of 6, boss at 500/750/999; crowd of 20 and 35).
8. Docs (`dual-wield-design.md`, `class-gear-design.md`, balance review section 13). Tests: `DaggersTests` (ids, count table,
   ratios 0.97-1.05 from 200 to 999, blow order, synced cap), Wielding, outfits, data checks, animator dead ends, a local play.

## Owner's calls (default first)

| # | Call | Default |
|---|---|---|
| 1 | Identity | one-handed sword + fixed-id list (or a new ItemType) |
| 2 | Tiers | all 28 metals (or 8 at class gear tiers) |
| 3 | Numbers | power 0.85 (Elder 0.88), sword's aim, +7.5% speed, -10% threat each, no 2.5x |
| 4 | Pair rule | off-hand dagger counts in full only beside a main-hand dagger |
| 5 | Threat floor | 0.5 |
| 6 | Rogue line | -1% to -8% threat, prefers daggers in equip best |
| 7 | Sources | crafting + Black/Elder Black drops; Legendary dagger pair later |
| 8 | Animations | reuse at release, own Weapon 10/11 in the same release if there is time |
| 9 | Older games | accept (they see daggers as swords without a model) |
| 10 | `!equip daggers` | yes |
