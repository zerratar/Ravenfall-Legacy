# Event cosmetics and event pets (design draft, 2026-12-13)

Luan's Discord request (2026-12-08): seasonal no-stat outfits and weapon looks worn as a skin over gear, and strong event-only
pets (epic to legendary, 100-200 tokens). Owner 2026-12-13: "good idea, something we should look into". The owner approved
every default in the calls at the end on 2026-12-13; the code side of wave 0 and wave 1 is built (see "Built" at the end).

## Two blockers found

- Token earn rate: tokens only come from dungeons, raids, tower and hero chests (RavenNest `GameManager.cs` 444-516, 787-858):
  dungeon 5% direct roll for 1 (about 1% in the item pick), raid 2.5% (then about 0.6%), chests about 1%, seasonal quests none.
  8 dungeons + 8 raids a day is about 0.76 tokens a day, 2 + 2 about 0.19: about 28 or 7 tokens over the 37-day festival. A
  100-200 token pet would take years.
- Looks are lost on every upgrade: a skin (`InventoryItem.TransmogrificationId`) sits on one item, so an auto-upgrade or outfit
  swap puts on a piece without it.

## Today

- Christmas shop (`EnsureSeasonalRedeems`, `GameData.Entities.cs` 859-884): White Cat 20, Santa Octopus 20, Santa Raccoon 20,
  Magic Raccoon 30, Black Santa Hat 50, 10 Snowballs for 1. Halloween: Ghoul 15 up to the Witches and Tiki Masks 30.
- The Santa Hat is only a rare December drop. Santa Raven, Black/Magic Santa Raven, the three Santa Metalons, Yeti, Bat, Ghost,
  Pumpkin, Spider and Werewolf pets cannot be obtained at all; their models are in the game.
- No token shop page on the website (only `api/items/redeemable` and the tavern's seasonal stands).
- Four separate season checks: `RavenNest.Combat.Seasons` (Christmas Dec 1-Jan 6, Halloween Oct 15-Nov 5), item drops by month
  (Halloween Tokens Oct 1-Nov 1), the unused buggy `AvailableDateRange` (server `ValidateDateRange` compares
  `now.Year < startDate.Month`; neither side crosses New Year), and `TavernHandler.SetActiveTheme` by local month (Christmas
  stands vanish on Jan 1).
- Skins: Armor, Weapon and Amulet pieces only, same `ItemType` (any head on any head; one look per weapon type), unequipped and
  unenchanted look items, from bag or stash; only applied on the website; the server does not check the type rule; a skinned
  piece cannot be gifted or sold. `ItemCategory.Skin` exists unused, and both sides already never auto-equip Skin/Cosmetic
  items. Armor looks are kit parts plus a material, like class gear.
- Battle pets have no rarity: stage x1.0/1.15/1.30 at levels 30 and 100; a damage pet adds 28-35% damage at the owner's level, a
  tank takes 54-60% of hits; level-synced in the tower. No winter damage pet today.
- Models: Poly Christmas (candy cane, wreath, bell, holly, gingerbread man, snowmen, nutcracker; rigged elf man/woman), EpiXR hats
  (Christmas elf, winter, antlers, witch, devil horns, spider, pharaoh), Poly Halloween (scythe, broom, witch hat, lollipops,
  pumpkins), DownrainDC Scarecrow 1-3 and Gargoyle 1-3 (unused), Malbers Unka the Dragon (with egg). No festive Synty weapons:
  icy weapons are recolors like `tools/items/eclipse-swords.cs`.

## Rules for every event

1. Looks have no stats and are not worn alone: `ItemCategory.Skin` items put on what is worn in that slot (`!equip santa coat`).
2. A look stays in its slot when the gear under it changes (upgrades, outfits and `!equip` move it to the new piece).
3. Event pets have a rarity: Epic x1.08, Legendary x1.15 plus a signature skill, no extra slot, synced in the tower. A fully
   evolved Legendary is about +5 points of owner damage over a normal pet (33-40% instead of 28-35%). Check in the simulator's
   `pets` scenario and one tower floor, with Pack Leader on top.
4. Sold only while the event runs, back every year at the same price, one new pet and one new set a year. Tokens carry over.
   Existing shop items stay buyable all year.
5. Event pets soulbound; looks tradeable until applied.
6. Prices from the earn rate: a dedicated player affords the Legendary in one festival, a casual one the Epic.

## Winter festival 2026

Token boost (server only, can deploy now): dungeon direct roll 5% -> 15%, raid 2.5% -> 10%, seasonal daily quest 2 Christmas
Tokens (3 this year as the shop opens late), the sleigh chain 10 tokens plus a one-time grant to Sleigh Mender holders. About 2.5
tokens a day casual, 4.1 dedicated; from about Dec 16 to Jan 6 about 84 casual and 118 dedicated plus savings. Query real token
holdings (bag + stash, percentiles) before fixing prices.

Pets:
- Epic Gingerbread Man (Poly Christmas model, needs a walking bob): healer, fire, ranged bolt; Gingerbread Man / Knight / King
  (the King wears the EpiXR crown); signature Fresh Batch (every 10 s heals the most hurt ally 1.8x plus 0.6x over 6 s, in place
  of Lick Wounds 1.5x every 8 s). 100 tokens. Alternative: a Nutcracker tank.
- Legendary Frostwing (Unka recolored ice blue/white): damage, ice, bite; Frostwing / Frostwing Drake / Winter Wyrm; signature
  Winter's Breath (every 14 s a 1.8x ice cone, enemies hit attack 15% slower for 5 s, 8% on bosses; or DamageDealt -10% if attack
  speed does not work on enemies); a faint frost glow. 150 tokens. Risk: Unka is a complex Malbers prefab (copy without scripts);
  fallback the Dragon Spark recolored.

Looks (materials Yuletide red #C8102E / white #F5F5F0 / black #1A1A1A / gold #D4AF37, Elfin green #1E7B3A / red / brown #6B3E1E;
part numbers are first picks, confirm in `tools/items/class-gear-preview.cs`):

| Item | Slot | Parts | Price |
|---|---|---|---|
| Santa Coat | Chest | Witch Hunter coat 4,20,18,0, no shoulder/elbow pads | 30 |
| Santa Trousers | Leggings | Ranger trousers 6 | 20 |
| Santa Mittens | Gloves | Healer gloves 13,18 | 10 |
| Santa Boots | Boots | Witch Hunter boots 4 | 15 |
| Santa Hat | Head | existing, newly sold | 15 |
| Elf Hat | Head | EpiXR ChristmasElfHat01 | 15 |
| Elf Tunic | Chest | Ranger jerkin 14,20,10,0 | 25 |
| Elf Leggings | Leggings | 6 | 20 |
| Elf Shoes | Boots | Monk footwraps 3 | 15 |

Weapon looks (prefabs under `Character/Weapons/Festive/`, fitted in the Equipment Fit window): Candy Cane (1h sword) 20, Candy
Cane Staff 25, Wreath Shield 20, Holly Bow 20, Icicle Greatsword 25 in update 1; Bauble Mace (1h axe) 20, Icicle Cleaver 25,
Icicle Spear 25 in update 2.

Old pets back in the shop: Santa Raven 30, Black Santa Raven 40, Magic Santa Raven 40, each Santa Metalon 35, Yeti 35.

Chat texts: "Santa's Workshop is open until January 6. Spend Christmas Tokens with !redeem <item>. The full list is on the
website's festival page." / "{itemName} is sold only during the {eventName}, {from} to {to}. It comes back next year." /
"{player}'s {itemName} now looks like {lookName}. The look stays when you change gear in that slot." / "Your new {itemName} kept
the {lookName} look." / "{lookName} is a look for {slot}, and you have nothing there to put it on." / "{itemName} has its own look
again, and {lookName} is back in your bag." / "Your looks: {list}. !skin off <slot> takes one off."

## Waves

- Wave 0, server only (about Dec 15): `RavenNest.Combat/EventShop.cs` (per event: token, roll chances, quest tokens, shop
  entries); seasonal drops follow Seasons; quest and chain tokens plus the Sleigh Mender grant; `season:<key>` shop windows (and
  the `ValidateDateRange` bugs fixed); old pets in the shop; a website festival page (`Pages/Front/Festival.razor`: dates,
  countdown, how to earn, shop cards with a copyable `!redeem`); a news post.
- Wave 1, game update (about Dec 19-20): `ItemMaterial` Yuletide/Elfin with explicit values from 1000 (and
  `ItemLines.IsClassGear` must stop at Wyrmkin, it is "material >= Apprentice" today); shared `Transmog.CanSkin`/`Follows` in
  RavenNest.Models; pet `Rarity`/`Event`, the multiplier, two species and signature skills; server `EquipItem` moves the look,
  `CanEquipItem` refuses Skin items, `items.skin`/`items.unskin` commands; game `Inventory.Equip` mirrors the move, `!skin` and
  `!skin off <slot>` (and RavenBot), `TavernHandler` on Seasons, `RedeemableDisplay` builds armor looks, `MapRedeemable` reads
  `season:`; assets (materials in `tools/items/class-gear-materials.cs`, `tools/festival/gingerbread.cs` and `frostwing.cs`,
  `tools/items/festive-weapons.cs`, the Elf Hat via HatMaker, icons); website skins dialog "Looks", pet rarity badges, gear export,
  wiki, notes, Discord post.
- Wave 2 (about Dec 23-27): Frostwing if Unka slips, the rest of the icy weapons, a simulator pass on rarity.

Template for later events: Halloween 2027 with a Witch set ("Witching" purple/black), Reaper robe, Scythe, Broom, Lollipop,
Jack-o'-lantern shield, Epic Scarecrow and Legendary Gargoyle as eggs (three models each, left out of the random egg tables), the
old Halloween pets back. Every event: a Seasons window, a token, the same roll and quest numbers, 1-2 outfits, 4-8 weapon looks,
one Epic and one Legendary, a quest chain and decor.

## Owner's calls (default first)

| # | Call | Default |
|---|---|---|
| 1 | Rarity strength | Epic x1.08, Legendary x1.15 + signature skill, no extra slot, synced in the tower |
| 2 | Pet type | pet items for winter, eggs where models come in three steps |
| 3 | Trading | event pets soulbound, looks tradeable until applied |
| 4 | Return | back every year at the same price, nothing exclusive to one year |
| 5 | Old shop items | buyable all year |
| 6 | Earn numbers | dungeon 15%, raid 10%, 2 tokens a seasonal quest (3 this year), 10 for the chain + grant |
| 7 | Prices | Epic 100, Legendary 150, outfit pieces 10-30, weapon looks 20-25, old pets 30-40 (after querying holdings) |
| 8 | Looks follow the slot | always, no toggle |
| 9 | Skin items | cannot be worn alone; `!equip <look>` applies them; existing Cosmetic hats stay wearable |
| 10 | Weapon looks | same type only (attack animations) |
| 11 | Halloween window | widen to Oct 1-Nov 5 |
| 12 | Epic pet | Gingerbread Man healer (or a Nutcracker tank) |

## Built (2026-12-13, code side; unplayed)

Owner changes to the defaults: token rates are a middle ground (RavenNest `SeasonalTokens.cs`: dungeon 8%, raid 5%, 1 token
a seasonal quest, 10 for the sleigh chain), Gingerbread Man 80 tokens, Frostwing 120. Commits: RavenNest d56c4742, RavenBot
cff7f89 + dea006e, the game's commit with this section.

Shared rules (RavenNest.Models and RavenNest.Combat, copied into `Assets/Libraries`):
- `ItemMaterial.Yuletide = 1000`, `Elfin = 1001` in both enums; `ItemLines.IsClassGear` stops at Wyrmkin (`LastClassMaterial`).
- `Transmog`: `CanSkin` (same type, or both on the head; a look takes no look; targets are armor, weapons, amulets and the
  cosmetic hats), `Follows`, `IsLook` (Category Skin), `SlotOf`, `ParseSlot`/`SlotName` for `!skin off <slot>`. The server,
  the website's skins dialog (`ItemService.CanTransmogrify`) and the game all use it.
- `PetRarity` (Common, Epic, Legendary), `PetSpecies.Rarity/Event/Signature/IsRare`, `BattlePets.RarityMultiplier` (1.0,
  1.08, 1.15) inside `PetSpecies.Sheet`, so it holds under the tower's level sync too. `BattlePets.EventPets`.
- `companion-gingerbread` (Epic healer, fire, bolts; Gingerbread Man / Knight / King, a model per stage) with Fresh Batch
  (every 10 s, the most hurt ally 1.8x plus 0.6x over 6 s, in place of Lick Wounds); `companion-frostwing` (Legendary damage,
  ice, bites; Frostwing / Frostwing Drake / Winter Wyrm, dragon family) with Winter's Breath (every 14 s a 1.8x ice cone,
  attack speed -15% for 5 s, -8% on bosses through the new `SkillEffect.BossAmount`).
- `Seasons`: Halloween is Oct 1-Nov 5 (call 11); `IsWindowOpen` for shop windows (`season:<key>`, dates with or without a
  year, crossing New Year), `FromWindow`, `Name`, `Dates`, `NextRun`, `IsKnown`. Tests in `EventPetsTests.cs`.

Server: `GameData.EventCosmetics.cs` makes the 15 items with fixed ids (Santa Coat, Trousers, Mittens, Boots; Elf Hat,
Tunic, Leggings, Shoes; Candy Cane, Candy Cane Staff, Wreath Shield, Holly Bow, Icicle Greatsword; the two pets, soulbound)
and sells them, and the old Santa Hat for 15, in Santa's Workshop with the window `season:christmas`
(`EnsureRedeemable(..., window)`; the old shop rows are put back to no window, all year). `ValidateDateRange` uses
`Seasons.IsWindowOpen`; out of season `!redeem` says "sold only during the winter festival, December 1 to January 6".
`PlayerInventory.EquipItem` and `EquipOffHand` move the look to the new piece (`MoveLook`), `AddTransmogrification`
checks `CanSkin`, both `CanEquipItem` refuse Skin items. `PlayerManager.SkinItem/UnskinItem` behind the new commands
`items.skin` and `items.unskin`. Tests in `EventCosmeticsServerTests.cs`.

Website: `/festival` (also `/winter-festival`, `/santas-workshop`; menu "Winter festival"): dates, a countdown, how tokens
are earned (read from `SeasonalTokens`), the shop from the server's own list, festival-only first, with a copy button for
the `!redeem`. Rarity chips (Epic purple, Legendary gold) on `/pets` and the stable tab, an "Event pets" group on `/pets`.

Game: `!equip <look>` and the new `!skin` (`SkinCommand`, "skin_command"): `!skin` lists, `!skin santa coat` puts one on,
`!skin off chest` takes it off; the server applies and pushes the stacks. `Inventory.Equip` mirrors the move and `!equip`
says "Your new X kept the Y look." `CanBeEquipped` refuses Skin items. A look whose model is not in the build shows the gear
under it (`ItemController.Shown`); Yuletide and Elfin fall back to the Templar and Hunter materials until
`class-gear-materials.cs` has run; the pet items fall back to the Santa Raven and Dragon Spark (`PetModels.LoadStandIn`), and
a companion with stage models uses them. `RedeemableItem.IsRedeemable` reads the window (crosses New Year), `TavernHandler`
picks its theme from `Seasons.Running`. A hop while walking for pets without a walk clip, Winter's Breath's boss amount,
"Epic healer"/"Legendary damage" in the pet texts. Equipment Fit lists `Weapons/Festive`.

Editor scripts to run in this order (`unity command eval_file --file <script> --timeout 60`, edit mode), none run yet:
1. `tools/items/class-gear-materials.cs` (set `only` to "Yuletide,Elfin" to leave the class gear alone)
2. `tools/festival/gingerbread.cs` (Gingerbread Man, Knight, King)
3. `tools/festival/frostwing.cs` (Unka recolored; falls back to the Dragon Spark by itself)
4. `tools/items/festive-weapons.cs`, then fit the five in Ravenfall > Equipment Fit
5. `tools/festival/elf-hat.cs`
6. `tools/festival/festival-icons.cs` (pets and the Elf Hat)
7. `tools/festival/festive-weapon-icons.cs`, wait for `Temp/festive-weapon-icons.done`
8. `tools/festival/festive-look-icons.cs`, wait for `Temp/festive-look-icons.done`

Left out or open: the old Yeti pet is not in the shop (it was in the list above, not in the owner's six); `RedeemableDisplay`
shows only the price for an armor look (no mannequin); the website skins dialog still says "skin"; update 2 weapons, the
gear export, wiki, notes and the Discord post.

Needs play testing: `!equip santa coat` over a chest piece and with nothing worn, `!skin` / `!skin off chest`, an upgrade or
`!equip all` keeping the look (and the reply), a Candy Cane on a staff refused, redeeming in and out of season, the pets'
stand-ins before the scripts run and their own models after, the Gingerbread hop, Winter's Breath on a boss, rarity numbers in
the tower, the tavern theme on January 1-6, the `/festival` page.
