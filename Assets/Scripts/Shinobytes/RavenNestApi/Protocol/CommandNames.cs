// Copied from RavenNest/src/RavenNest.Protocol by tools/sync-protocol.ps1. Change it there, not here.
namespace RavenNest.Protocol
{
    /// <summary>
    /// The commands the server answers on the v2 connection, with their arguments in order and what they return.
    /// They mirror the game's REST calls of the same purpose, with the same argument and result models, so moving a
    /// call from REST to v2 changes how it travels and nothing else. A name is never reused for something else.
    /// </summary>
    public static class Commands
    {
        // Players joining and leaving

        /// <summary>(PlayerJoinData) -> PlayerJoinResult</summary>
        public const string PlayerJoin = "players.join";

        /// <summary>(PlayerRestoreData) -> PlayerRestoreResult</summary>
        public const string PlayerRestore = "players.restore";

        /// <summary>(Guid characterId) -> bool</summary>
        public const string PlayerRemove = "players.remove";

        /// <summary>(Guid characterId, string reason) -> bool</summary>
        public const string PlayerRemoveFailed = "players.remove-failed";

        // Items

        /// <summary>(Guid characterId, Guid itemId) -> AddItemResult</summary>
        public const string AddItem = "items.add";

        /// <summary>(Guid characterId, InventoryItem item) -> AddItemInstanceResult</summary>
        public const string AddItemInstance = "items.add-instance";

        /// <summary>(Guid characterId, Guid recipeId, long amount) -> ItemProductionResult</summary>
        public const string Produce = "items.produce";

        /// <summary>(Guid characterId, Guid itemId, int amount) -> CraftItemResult</summary>
        public const string Craft = "items.craft";

        /// <summary>(Guid characterId, Guid itemId) -> RedeemItemResult</summary>
        public const string Redeem = "items.redeem";

        /// <summary>(Guid characterId, Guid listingId, long amount) -> StreamerShopBuyResult: buys from a tavern shelf.</summary>
        public const string ShopBuy = "shop.buy";

        /// <summary>(Guid characterId, Guid inventoryItemId, string argument or null) -> ItemUseResult</summary>
        public const string UseItem = "items.use";

        /// <summary>(Guid characterId, Guid inventoryItemId, long amount) -> long (coins received)</summary>
        public const string Vendor = "items.vendor";

        /// <summary>(Guid characterId, Guid receiverUserId, Guid inventoryItemId, long amount) -> GiftItemResult</summary>
        public const string Gift = "items.gift";

        /// <summary>(Guid characterId, string receiverAlias, Guid inventoryItemId, long amount) -> GiftItemResult</summary>
        public const string SendItem = "items.send";

        /// <summary>(Guid senderCharacterId, Guid receiverCharacterId, long amount) -> long</summary>
        public const string SendCoins = "coins.send";

        /// <summary>(Guid characterId, int amount) -> bool</summary>
        public const string AddTokens = "tokens.add";

        // Equipment

        /// <summary>(Guid characterId, Guid inventoryItemId) -> bool</summary>
        public const string Equip = "equipment.equip";
        /// <summary>A one-handed melee weapon into the off-hand (dual wielding): character id, inventory stack or item id.</summary>
        public const string EquipOffHand = "equipment.equip-offhand";

        /// <summary>(Guid characterId, Guid itemId) -> bool</summary>
        public const string EquipItem = "equipment.equip-item";

        /// <summary>
        /// (Guid characterId, Guid wornInventoryItemId, Guid lookItemId) -> bool. A look from the bag onto a worn piece
        /// ("!equip santa coat", "!skin"; RavenNest.Models.Transmog).
        /// </summary>
        public const string SkinItem = "items.skin";

        /// <summary>(Guid characterId, Guid wornInventoryItemId) -> bool. The look on a worn piece back into the bag ("!skin off chest").</summary>
        public const string UnskinItem = "items.unskin";

        /// <summary>
        /// (Guid characterId, string outfit) -> bool. The outfit is optional (v0.9.7): the word of "!equip tank" or
        /// "!equip rogue" (RavenNest.Models.GearOutfit); without it, the best for what the character trains.
        /// </summary>
        public const string EquipBest = "equipment.equip-best";

        /// <summary>(Guid characterId, Guid inventoryItemId) -> bool</summary>
        public const string Unequip = "equipment.unequip";

        /// <summary>(Guid characterId) -> bool</summary>
        public const string UnequipAll = "equipment.unequip-all";

        /// <summary>(Guid characterId) -> bool</summary>
        public const string ToggleHelmet = "equipment.toggle-helmet";

        /// <summary>(Guid characterId) -> bool (whether the cape shows now)</summary>
        public const string ToggleCape = "equipment.toggle-cape";

        // Outfits per skill (docs/outfits-design.md in the game repo); skills are RavenNest.Models.Skill numbers, and
        // every answer has the character's outfits as they are now (RavenNest.Models.CharacterOutfits' text)

        /// <summary>(Guid characterId) -> OutfitResult: the character's outfits</summary>
        public const string OutfitGet = "outfits.get";

        /// <summary>(Guid characterId, int trained, bool fighting, int from) -> OutfitResult: training changed, or a raid, dungeon or tower floor began or ended; the outfit that belongs to it goes on. "from" is the skill the game takes to be worn, for a character with nothing kept yet</summary>
        public const string OutfitFollow = "outfits.follow";

        /// <summary>(Guid characterId, int skill) -> OutfitResult: that skill's outfit goes on now; NoOutfit when it has none</summary>
        public const string OutfitWear = "outfits.wear";

        /// <summary>(Guid characterId, int skill, int mode) -> OutfitResult: what is worn becomes the skill's outfit (mode 0), is pinned as it (1), or every slot of it is "best" again (2)</summary>
        public const string OutfitSave = "outfits.save";

        /// <summary>(Guid characterId, int follow, int upgrade) -> OutfitResult: the two switches, each -1 as it is, 0 off, 1 on</summary>
        public const string OutfitSwitches = "outfits.switches";

        /// <summary>(Guid characterId, Guid inventoryItemId (empty: not known yet), Guid itemId) -> OutfitResult: a piece that arrived, for the outfits that are not on</summary>
        public const string OutfitOffer = "outfits.offer";

        // Enchanting

        /// <summary>(Guid characterId, Guid inventoryItemId) -> ItemEnchantmentResult</summary>
        public const string Enchant = "enchanting.enchant";

        /// <summary>(Guid characterId, Guid inventoryItemId) -> ItemEnchantmentResult</summary>
        public const string Disenchant = "enchanting.disenchant";

        /// <summary>(Guid characterId) -> EnchantmentCooldownResult</summary>
        public const string EnchantmentCooldown = "enchanting.cooldown";

        /// <summary>(Guid characterId) -> ClearEnchantmentCooldownResult</summary>
        public const string ClearEnchantmentCooldown = "enchanting.clear-cooldown";

        // Gems (docs/gems-design.md in the game repo); kinds and tiers are RavenNest.Combat's GemKind and GemTier

        /// <summary>(Guid characterId, int kind, int amount) -> GemResult: raw gems enchanted by the clan</summary>
        public const string GemEnchant = "gems.enchant";

        /// <summary>(Guid characterId, int kind, int tier, int times) -> GemResult: three of a tier into one of the next</summary>
        public const string GemCombine = "gems.combine";

        /// <summary>(Guid characterId, Guid inventoryItemId, int kind, int tier (-1 the best owned), int socket (0 the first free), bool confirm) -> GemResult; NeedsConfirm when it would replace a gem and confirm is false</summary>
        public const string GemSocket = "gems.socket";

        /// <summary>(Guid characterId, Guid inventoryItemId, int socket (0 the last filled), bool confirm) -> GemResult; NeedsConfirm (the gem and its keep chance) when confirm is false</summary>
        public const string GemUnsocket = "gems.unsocket";

        // Battle pets (docs/battle-pets-design.md in the game repo); species are RavenNest.Combat.PetSpecies ids

        /// <summary>(Guid characterId) -> PetResult with Pets: the stable</summary>
        public const string PetList = "pets.list";

        /// <summary>(Guid characterId, string species, Guid treatItemId (empty: none)) -> PetResult: a creature tamed (the game rolled the chance; the treat is eaten)</summary>
        public const string PetTame = "pets.tame";

        /// <summary>(Guid characterId, string species) -> PetResult: a starter pet, for a character whose stable is empty</summary>
        public const string PetStarter = "pets.starter";

        /// <summary>(Guid characterId, Guid itemId) -> PetResult: a pet item the character has, woken to fight</summary>
        public const string PetWake = "pets.wake";

        /// <summary>(Guid characterId, Guid petId (empty: put the pet away)) -> PetResult</summary>
        public const string PetUse = "pets.use";

        /// <summary>(Guid characterId, Guid petId, string name) -> PetResult</summary>
        public const string PetRename = "pets.rename";

        /// <summary>(Guid characterId, Guid petId, int slot (0 based), string skill (empty clears)) -> PetResult</summary>
        public const string PetSlot = "pets.slot";

        /// <summary>(Guid characterId, Guid petId) -> PetResult</summary>
        public const string PetEvolve = "pets.evolve";

        /// <summary>(Guid characterId, Guid petId) -> PetResult: let go for good</summary>
        public const string PetRelease = "pets.release";

        /// <summary>(Guid characterId, Guid petId, bool home) -> PetResult: to the pet home, or back to the stable</summary>
        public const string PetHome = "pets.home";

        /// <summary>(Guid characterId, Guid petId, double experience) -> PetResult: what the pet earned while out</summary>
        public const string PetExperience = "pets.exp";
        public const string PetHatch = "pets.hatch";
        public const string PetIncubate = "pets.incubate";

        // Raids and dungeons

        /// <summary>(Guid[] characterIds) -> bool[]</summary>
        public const string AutoJoinRaid = "autojoin.raid";

        /// <summary>(Guid[] characterIds) -> bool[]</summary>
        public const string AutoJoinDungeon = "autojoin.dungeon";

        /// <summary>() -> int</summary>
        public const string AutoJoinRaidCost = "autojoin.raid-cost";

        /// <summary>(Guid[] characterIds) -> int[]: per character 0 not enough coins, 1 paid, 2 free (a patron's free auto join for the day), 3 the account's own limit reached</summary>
        public const string AutoJoinRaidResults = "autojoin.raid-results";

        /// <summary>(Guid[] characterIds) -> int[], as autojoin.raid-results</summary>
        public const string AutoJoinDungeonResults = "autojoin.dungeon-results";

        /// <summary>(Guid characterId, string limit) -> long[] { paid today, paid in 7 days, own limit or -1, free raids left today, free dungeons left today, free raids a day, free dungeons a day, discount percent, raid price, dungeon price }; an empty limit only reads, "off" removes it; null when the limit could not be read</summary>
        public const string AutoJoinLimit = "autojoin.limit";

        // Other

        /// <summary>(Guid characterId, string skill) -> int (rank)</summary>
        public const string Highscore = "highscore.rank";

        /// <summary>(LoyaltyUpdate) -> bool</summary>
        public const string LoyaltyUpdate = "loyalty.update";

        // Inventory

        /// <summary>
        /// (Guid characterId) -> nothing; the result's Inventory holds the character's whole inventory (Full), at the
        /// revision the server has reached. For a game whose copy no longer adds up to the server's checksum.
        /// </summary>
        public const string InventoryGet = "inventory.get";
    }
}
