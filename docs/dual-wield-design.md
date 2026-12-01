# Dual wielding (v0.9.8)

The owner, 2026-11-30, from a Discord request ("2 swords, dual wielding"): dual wield any one-handed melee weapon,
unlocked by a skill tree node, with more nodes that boost it, and slightly more skill points to earn.

## The rules

- **Measured against the classes 2026-12-01** (docs/balance-review-2026-12.md section 11; the simulator counts dual
  wielding since then): 1.3 to 1.5 times a two-hander's damage at the same armor, and about 2.2 times a Might
  fighter on a boss with both melee trees and two endings. Whether to trim it is the owner's call; nothing changed.
- **Unlock**: Twin Blades, a node of the Precision (Attack) tree at tier 2 (level 180 since the balance review of 2026-12-01; 300 before), after Deadly. Precision is
  the tree of attack speed, crits and Flurry, and the Rogue gear line is Attack's. Bulwark (Defense) is built round
  the shield and stays so.
- **What can be held**: any one-handed melee weapon in the off-hand (today OneHandedSword and OneHandedAxe; more
  one-handed types later count by themselves). The off-hand takes the shield's place: an off-hand weapon and a shield
  are never worn together, and a two-handed weapon takes off both.
- **What it does**:
  - the off-hand weapon's power and aim count at half (50%), on top of the main hand's;
  - swings are 15% faster while dual wielding;
  - no shield: its armor and block are gone (the trade-off).
- **Boosting nodes** (Precision):
  - Off-hand Mastery, tier 3, 3 ranks: the off-hand counts 10 points more each rank (50% to 80%).
  - Twin Strike, tier 3, 3 ranks: each rank a 5% chance that a swing also lands an off-hand blow (up to 15%),
    a blow at the off-hand's share.
- **Points**: combat skill points come a little faster past 1,000 total combat levels: 1 per 35 levels there instead
  of 1 per 40 (1 per 25 since the balance review of 2026-12-01: 379 with all eight at 999). Taming and trade points stay.

## How it is built

- **Shared rules** (RavenNest.Combat): the nodes, a `DualWield` flag on a node and `SkillBuild.DualWield`, the
  off-hand share and the strike chance as gear stats, the points formula, tests.
- **Server**: an equipped stack carries an off-hand mark (`InventoryItem.Flags`, bit `OffHand`); equipping a
  one-handed weapon to the off-hand needs the Twin Blades node and takes off a shield; the load-time cleanup that kept
  one equipped stack per item type keeps a main hand and an off-hand.
- **Game**: the off-hand weapon in the left hand (its own fit, from the Equipment Fit tool), its stats at the
  off-hand share, the faster swings, Twin Strike, and the dual attack clips already in the project (the RPG pack's
  Attack-Dual 1 to 3) as a new weapon state in the player animator. `!equip offhand <item>` and the auto-equip of the
  best gear.
- **Website**: the off-hand shown on the gear page and in the 3D preview.

## Built (2026-11-30)

- **Shared rules** (RavenNest.Combat, RavenNest.Models): `DualWield` (shares, speed, Twin Strike), the nodes, the
  points formula, `InventoryItemFlags` (OffHand, CanBeOffHand, IsTwoHanded: the melee weapons of both hands, the spear
  too; a staff or bow is a slot of its own and leaves the hands alone).
- **Server**: `equipment.equip-offhand` (PlayerManager.EquipOffHand, Twin Blades checked), the off-hand flag cleared
  when it comes off, a two-handed melee weapon takes it off, unlearning Twin Blades takes it off. Outfits keep an
  off-hand weapon in the shield's slot and put it back there (OutfitPiece.OffHand, OutfitPlan.OffHand); an arriving
  shield never replaces it. "Equip best" keeps a dual wielder dual wielding: the best one-handed weapon in the main
  hand, the best other one in the off-hand when it beats what is there, and no shield.
- **Game**: the off-hand stack takes the shield's slot (Inventory.SlotOf, GetOffHandWeapon); its model is the
  main-hand fit mirrored (the left hand bone is the right one with all three axes flipped, so no new fits are needed);
  its aim, power and weapon stats count at the share; +15% attack speed; Twin Strike (PlayerCombat.TwinStrike); the
  animator's "Dual Wield" state machine (Weapon 9, a copy of the spear's with the RPG pack's Attack-Dual 1 to 3 and
  the one-handed idle and run); `!equip offhand <weapon>` (also "off-hand", "off hand", "oh"); auto-equip and
  arriving gear never take a dual wielder out of it.
- **Played** on the local server: refused while a two-handed sword was held; two Elder Atlarus Swords (one in each
  hand) gave power 592 to 866 (half of 547 added) and 1,030 with Off-hand Mastery 3 (80%); the shield came off;
  swapping to Defense put on its two-handed sword and shield, back to Attack brought both swords back; the dual
  attacks play; Twin Strike landed 56 of 400 swings at rank 3.
- **Not built**: the website's 3D preview of the off-hand (the gear page lists it); the hero mode skills keep their
  one-handed swings.

## Open calls for the owner

- The spear counts as two-handed and takes the off-hand off (it does not take a shield off today).
- Whether Ranged and Magic get an off-hand of their own later (a dagger for magic, a quiver).
- Whether Flowing Steel (the Blade Dancer capstone) should gain more while dual wielding.
