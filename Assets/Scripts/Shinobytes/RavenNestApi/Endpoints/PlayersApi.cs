using System;
using System.Linq;
using System.Threading.Tasks;
using RavenNest.Models;
using RavenNest.Protocol;

namespace RavenNest.SDK.Endpoints
{

    public class PlayersApi
    {
        private readonly IApiRequestBuilderProvider request;
        private readonly RavenNestClient client;
        private readonly ILogger logger;

        public PlayersApi(
            RavenNestClient client,
            ILogger logger,
            IApiRequestBuilderProvider request)
        {
            this.client = client;
            this.logger = logger;
            this.request = request;
        }

        public Task<bool> PlayerRemoveFailedAsync(Guid characterId, string reason)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.PlayerRemoveFailed, CommandArgs.Pack(characterId, reason));
            }

            var req = request.Create()
                .AddParameter(characterId)
                .Method("remove-failed")
                .Build();

            return req.SendAsync<bool, string>(
                ApiRequestTarget.Players,
                ApiRequestType.Post,
                reason);
        }

        public Task PlayerRemoveAsync(Guid characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.PlayerRemove, CommandArgs.Pack(characterId));
            }

            return request.Create()
               .AddParameter(characterId)
                .Build()
               .SendAsync<bool>(
                   ApiRequestTarget.Players,
                   ApiRequestType.Remove);
        }

        public Task<RavenNest.Models.PlayerJoinResult> PlayerJoinAsync(PlayerJoinData playerData)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<PlayerJoinResult>(Commands.PlayerJoin, CommandArgs.Pack(playerData));
            }

            return request.Create()
                .Build()
                .SendAsync<PlayerJoinResult, PlayerJoinData>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Post,
                    playerData);
        }

        public Task<RavenNest.Models.PlayerRestoreResult> RestoreAsync(PlayerRestoreData playerData)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<PlayerRestoreResult>(Commands.PlayerRestore, CommandArgs.Pack(playerData));
            }

            return request.Create()
                .Method("restore")
                .Build()
                .SendAsync<PlayerRestoreResult, PlayerRestoreData>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Post,
                    playerData);
        }

        /// <summary>Adds players back without taking anyone else out of the session (players the state file did not have).</summary>
        public Task<RavenNest.Models.PlayerRestoreResult> RestoreMoreAsync(PlayerRestoreData playerData)
        {
            return request.Create()
                .Method("restore-more")
                .Build()
                .SendAsync<PlayerRestoreResult, PlayerRestoreData>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Post,
                    playerData);
        }

        public Task<AddItemInstanceResult> AddItemAsync(Guid characterId, GameInventoryItem item)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<AddItemInstanceResult>(Commands.AddItemInstance, CommandArgs.Pack(characterId, item.InventoryItem));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("item")
                .Build()
                .SendAsync<AddItemInstanceResult, InventoryItem>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Post,
                    item.InventoryItem);
        }

        public Task<AddItemResult> AddItemAsync(Guid characterId, Guid item)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<AddItemResult>(Commands.AddItem, CommandArgs.Pack(characterId, item));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("item")
                .AddParameter(item.ToString())
                .Build()
                .SendAsync<AddItemResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<ItemProductionResult> ProduceItemAsync(Guid characterId, Guid recipeId, long amount)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<ItemProductionResult>(Commands.Produce, CommandArgs.Pack(characterId, recipeId, amount));
            }

            return request.Create()
                .Identifier(characterId.ToString())
                .Method("produce")
                .AddParameter(recipeId.ToString())
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<ItemProductionResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<CraftItemResult> CraftItemsAsync(Guid characterId, Guid item, int amount = 1)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<CraftItemResult>(Commands.Craft, CommandArgs.Pack(characterId, item, amount));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("craft")
                .AddParameter(item.ToString())
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<CraftItemResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<RedeemItemResult> RedeemItemAsync(Guid characterId, Guid itemId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<RedeemItemResult>(Commands.Redeem, CommandArgs.Pack(characterId, itemId));
            }

            return request.Create()
                .Identifier(characterId.ToString())
                .Method("redeem-item")
                .AddParameter(itemId.ToString())
                .Build()
                .SendAsync<RedeemItemResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<bool> AddTokensAsync(Guid characterId, int amount)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.AddTokens, CommandArgs.Pack(characterId, amount));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("add-tokens")
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        // gems (docs/gems-design.md): only over the v2 connection; older servers have none
        public Task<GemResult> GemEnchantAsync(Guid characterId, int kind, int amount) =>
            client.UseV2 ? client.V2.Commands.CallAsync<GemResult>(Commands.GemEnchant, CommandArgs.Pack(characterId, kind, amount)) : Task.FromResult<GemResult>(null);

        public Task<GemResult> GemCombineAsync(Guid characterId, int kind, int tier, int times) =>
            client.UseV2 ? client.V2.Commands.CallAsync<GemResult>(Commands.GemCombine, CommandArgs.Pack(characterId, kind, tier, times)) : Task.FromResult<GemResult>(null);

        // confirm: taking a gem out (or socketing over it) most likely destroys it; without it the server answers
        // NeedsConfirm with the gem and its keep chance, and does nothing
        public Task<GemResult> GemSocketAsync(Guid characterId, Guid inventoryItem, int kind, int tier, int socket, bool confirm = false) =>
            client.UseV2 ? client.V2.Commands.CallAsync<GemResult>(Commands.GemSocket, CommandArgs.Pack(characterId, inventoryItem, kind, tier, socket, confirm)) : Task.FromResult<GemResult>(null);

        public Task<GemResult> GemUnsocketAsync(Guid characterId, Guid inventoryItem, int socket, bool confirm = false) =>
            client.UseV2 ? client.V2.Commands.CallAsync<GemResult>(Commands.GemUnsocket, CommandArgs.Pack(characterId, inventoryItem, socket, confirm)) : Task.FromResult<GemResult>(null);

        // battle pets (docs/battle-pets-design.md): only over the v2 connection; older servers have none
        public Task<PetResult> PetListAsync(Guid characterId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetList, CommandArgs.Pack(characterId)) : Task.FromResult<PetResult>(null);

        // Outfits per skill (docs/outfits-design.md): the server keeps them and decides what is worn; the changes to
        // what is worn come with each answer. Only on the v2 connection: an older path has no outfits.

        public Task<OutfitResult> OutfitGetAsync(Guid characterId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<OutfitResult>(Commands.OutfitGet, CommandArgs.Pack(characterId)) : Task.FromResult<OutfitResult>(null);

        /// <summary>Training changed, or a raid, dungeon or tower floor began or ended: the outfit that belongs to it goes on.</summary>
        public Task<OutfitResult> OutfitFollowAsync(Guid characterId, int trained, bool fighting, int from) =>
            client.UseV2 ? client.V2.Commands.CallAsync<OutfitResult>(Commands.OutfitFollow, CommandArgs.Pack(characterId, trained, fighting, from)) : Task.FromResult<OutfitResult>(null);

        public Task<OutfitResult> OutfitWearAsync(Guid characterId, int skill) =>
            client.UseV2 ? client.V2.Commands.CallAsync<OutfitResult>(Commands.OutfitWear, CommandArgs.Pack(characterId, skill)) : Task.FromResult<OutfitResult>(null);

        /// <summary>Mode 0 keeps what is worn as the skill's outfit, 1 pins it, 2 makes every slot "best" again.</summary>
        public Task<OutfitResult> OutfitSaveAsync(Guid characterId, int skill, int mode) =>
            client.UseV2 ? client.V2.Commands.CallAsync<OutfitResult>(Commands.OutfitSave, CommandArgs.Pack(characterId, skill, mode)) : Task.FromResult<OutfitResult>(null);

        /// <summary>The two switches: -1 leaves one as it is, 0 turns it off, 1 on.</summary>
        public Task<OutfitResult> OutfitSwitchesAsync(Guid characterId, int follow, int upgrade) =>
            client.UseV2 ? client.V2.Commands.CallAsync<OutfitResult>(Commands.OutfitSwitches, CommandArgs.Pack(characterId, follow, upgrade)) : Task.FromResult<OutfitResult>(null);

        /// <summary>A piece that arrived, for the outfits that are not on.</summary>
        public Task<OutfitResult> OutfitOfferAsync(Guid characterId, Guid inventoryItemId, Guid itemId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<OutfitResult>(Commands.OutfitOffer, CommandArgs.Pack(characterId, inventoryItemId, itemId)) : Task.FromResult<OutfitResult>(null);

        public Task<PetResult> PetTameAsync(Guid characterId, string species, Guid treatItemId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetTame, CommandArgs.Pack(characterId, species, treatItemId)) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetStarterAsync(Guid characterId, string species) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetStarter, CommandArgs.Pack(characterId, species)) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetWakeAsync(Guid characterId, Guid itemId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetWake, CommandArgs.Pack(characterId, itemId)) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetUseAsync(Guid characterId, Guid petId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetUse, CommandArgs.Pack(characterId, petId)) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetRenameAsync(Guid characterId, Guid petId, string name) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetRename, CommandArgs.Pack(characterId, petId, name ?? "")) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetSlotAsync(Guid characterId, Guid petId, int slot, string skill) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetSlot, CommandArgs.Pack(characterId, petId, slot, skill ?? "")) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetEvolveAsync(Guid characterId, Guid petId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetEvolve, CommandArgs.Pack(characterId, petId)) : Task.FromResult<PetResult>(null);

        /// <summary>A pet to the pet home, or back to the stable.</summary>
        public Task<PetResult> PetHomeAsync(Guid characterId, Guid petId, bool home) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetHome, CommandArgs.Pack(characterId, petId, home)) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetReleaseAsync(Guid characterId, Guid petId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetRelease, CommandArgs.Pack(characterId, petId)) : Task.FromResult<PetResult>(null);

        public Task<PetResult> PetExperienceAsync(Guid characterId, Guid petId, double experience) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetExperience, CommandArgs.Pack(characterId, petId, experience)) : Task.FromResult<PetResult>(null);

        /// <summary>An egg from the bag into the stable, to warm while the character plays.</summary>
        public Task<PetResult> PetHatchAsync(Guid characterId, Guid itemId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetHatch, CommandArgs.Pack(characterId, itemId)) : Task.FromResult<PetResult>(null);

        /// <summary>The eggs' minute of warmth; the answer's stable has the hatched ones.</summary>
        public Task<PetResult> PetIncubateAsync(Guid characterId) =>
            client.UseV2 ? client.V2.Commands.CallAsync<PetResult>(Commands.PetIncubate, CommandArgs.Pack(characterId)) : Task.FromResult<PetResult>(null);

        public Task<ItemEnchantmentResult> EnchantInventoryItemAsync(Guid characterId, Guid inventoryItem)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<ItemEnchantmentResult>(Commands.Enchant, CommandArgs.Pack(characterId, inventoryItem));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("enchant-instance")
                .AddParameter(inventoryItem.ToString())
                .Build()
                .SendAsync<ItemEnchantmentResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        internal Task<int> GetAutoJoinDungeonCostAsync()
        {
            return request.Create().Method("dungeon-auto-cost").Build().SendAsync<int>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        public Task<int> GetAutoJoinRaidCostAsync()
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<int>(Commands.AutoJoinRaidCost, CommandArgs.Pack());
            }

            return request.Create().Method("raid-auto-cost").Build().SendAsync<int>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        public Task<ItemUseResult> UseItemAsync(Guid characterId, Guid inventoryItemId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<ItemUseResult>(Commands.UseItem, CommandArgs.Pack(characterId, inventoryItemId, (string)null));
            }

            return request.Create()
                .Identifier(characterId.ToString())
                .Method("use")
                .AddParameter(inventoryItemId.ToString())
                .Build()
                .SendAsync<ItemUseResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get, true);
        }


        public Task<ItemUseResult> UseItemAsync(Guid characterId, Guid inventoryItemId, string arg)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<ItemUseResult>(Commands.UseItem, CommandArgs.Pack(characterId, inventoryItemId, arg));
            }

            return request.Create()
                .Identifier(characterId.ToString())
                .Method("use")
                .AddParameter(inventoryItemId.ToString())
                .AddParameter(arg)
                .Build()
                .SendAsync<ItemUseResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get, true);
        }

        public Task<bool> AutoJoinDungeon(Guid characterId)
        {
            if (client.UseV2)
            {
                return FirstOf(client.V2.Commands.CallAsync<bool[]>(Commands.AutoJoinDungeon, CommandArgs.Pack(new[] { characterId })));
            }

            return request.Create()
                .Identifier("" + characterId)
                .Method("dungeon-auto")
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get, true);
        }

        public Task<bool> AutoJoinRaid(Guid characterId)
        {
            if (client.UseV2)
            {
                return FirstOf(client.V2.Commands.CallAsync<bool[]>(Commands.AutoJoinRaid, CommandArgs.Pack(new[] { characterId })));
            }

            return request.Create()
                .Identifier("" + characterId)
                .Method("raid-auto")
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get, true);
        }

        public Task<bool[]> AutoJoinRaid(Guid[] characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool[]>(Commands.AutoJoinRaid, CommandArgs.Pack(characterId));
            }

            return request.Create()
                .Method("raid-auto")
                .AddParameter("values", characterId)
                .Build()
                .SendAsync<bool[]>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Post, true);
        }

        /// <summary>
        /// Auto joins a raid with why each one did or did not join: 0 not enough coins, 1 paid, 2 free (a patron's free
        /// join for the day), 3 their own daily limit reached (<see cref="AutoJoinResult"/>).
        /// </summary>
        public async Task<int[]> AutoJoinRaidResults(Guid[] characterIds)
        {
            if (client.UseV2)
            {
                return await client.V2.Commands.CallAsync<int[]>(Commands.AutoJoinRaidResults, CommandArgs.Pack(characterIds));
            }
            var joined = await AutoJoinRaid(characterIds);
            return joined?.Select(x => x ? AutoJoinResult.Paid : AutoJoinResult.NotEnoughCoins).ToArray();
        }

        /// <summary>As <see cref="AutoJoinRaidResults"/>, for a dungeon.</summary>
        public async Task<int[]> AutoJoinDungeonResults(Guid[] characterIds)
        {
            if (client.UseV2)
            {
                return await client.V2.Commands.CallAsync<int[]>(Commands.AutoJoinDungeonResults, CommandArgs.Pack(characterIds));
            }
            var joined = await AutoJoinDungeon(characterIds);
            return joined?.Select(x => x ? AutoJoinResult.Paid : AutoJoinResult.NotEnoughCoins).ToArray();
        }

        /// <summary>
        /// The character's account's auto join spending and patron perk: { paid today, paid in 7 days, own limit (-1
        /// none), free raids left, free dungeons left, free raids a day, free dungeons a day, discount percent, raid
        /// price, dungeon price }. A limit (as typed: 50k, 1.5m, off) is set first; empty only reads. Null when it failed.
        /// </summary>
        public Task<long[]> AutoJoinLimit(Guid characterId, string limit)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<long[]>(Commands.AutoJoinLimit, CommandArgs.Pack(characterId, limit ?? ""));
            }
            return Task.FromResult<long[]>(null);
        }

        public Task<bool[]> AutoJoinDungeon(Guid[] characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool[]>(Commands.AutoJoinDungeon, CommandArgs.Pack(characterId));
            }

            return request.Create()
                .Method("dungeon-auto")
                .AddParameter("values", characterId)
                .Build()
                .SendAsync<bool[]>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Post, true);
        }


        public Task<ItemEnchantmentResult> DisenchantInventoryItemAsync(Guid characterId, Guid inventoryItem)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<ItemEnchantmentResult>(Commands.Disenchant, CommandArgs.Pack(characterId, inventoryItem));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("disenchant-instance")
                .AddParameter(inventoryItem.ToString())
                .Build()
                .SendAsync<ItemEnchantmentResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<ClearEnchantmentCooldownResult> ClearEnchantmentCooldownAsync(Guid characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<ClearEnchantmentCooldownResult>(Commands.ClearEnchantmentCooldown, CommandArgs.Pack(characterId));
            }

            return request.Create()
                .Identifier("" + characterId)
                .Method("clear-enchantment-cooldown")
                .Build()
                .SendAsync<ClearEnchantmentCooldownResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }


        public Task<EnchantmentCooldownResult> GetEnchantmentCooldownAsync(Guid characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<EnchantmentCooldownResult>(Commands.EnchantmentCooldown, CommandArgs.Pack(characterId));
            }

            return request.Create()
                .Identifier("" + characterId)
                .Method("enchantment-cooldown")
                .Build()
                .SendAsync<EnchantmentCooldownResult>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }


        public Task<bool> UnequipInventoryItemAsync(Guid characterId, Guid inventoryItem)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.Unequip, CommandArgs.Pack(characterId, inventoryItem));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("unequip-instance")
                .AddParameter(inventoryItem.ToString())
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<bool> UnequipAllItemsAsync(Guid characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.UnequipAll, CommandArgs.Pack(characterId));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("unequipall")
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<bool> EquipInventoryItemAsync(Guid characterId, Guid inventoryItem)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.Equip, CommandArgs.Pack(characterId, inventoryItem));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("equip-instance")
                .AddParameter(inventoryItem.ToString())
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        /// <summary>
        /// A one-handed melee weapon into the off-hand (dual wielding, docs/dual-wield-design.md): the server checks
        /// Twin Blades is learned, takes a shield or the weapon there off, and pushes the stacks as they are now.
        /// Only over the v2 connection (servers before v0.9.8 do not know it).
        /// </summary>
        public Task<bool> EquipOffHandAsync(Guid characterId, Guid inventoryItem)
        {
            if (!client.UseV2) return Task.FromResult(false);
            return client.V2.Commands.CallAsync<bool>(Commands.EquipOffHand, CommandArgs.Pack(characterId, inventoryItem));
        }

        /// <summary>
        /// A look from the bag onto a worn piece ("!equip santa coat", "!skin"; docs/event-cosmetics-and-pets-design.md):
        /// the server checks the rule (RavenNest.Models.Transmog), takes the look item out of the bag and pushes the
        /// stacks as they are now. Only over the v2 connection (servers before the looks, after v0.9.8.3a, do not know it).
        /// </summary>
        public Task<bool> SkinItemAsync(Guid characterId, Guid wornInventoryItem, Guid lookItemId)
        {
            if (!client.UseV2) return Task.FromResult(false);
            return client.V2.Commands.CallAsync<bool>(Commands.SkinItem, CommandArgs.Pack(characterId, wornInventoryItem, lookItemId));
        }

        /// <summary>The look on a worn piece back into the bag ("!skin off chest").</summary>
        public Task<bool> UnskinItemAsync(Guid characterId, Guid wornInventoryItem)
        {
            if (!client.UseV2) return Task.FromResult(false);
            return client.V2.Commands.CallAsync<bool>(Commands.UnskinItem, CommandArgs.Pack(characterId, wornInventoryItem));
        }

        [Obsolete("Use EquipInventoryItemAsync instead")]
        public Task<bool> EquipItemAsync(Guid characterId, Guid item)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.EquipItem, CommandArgs.Pack(characterId, item));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("equip")
                .AddParameter(item.ToString())
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        /// <summary>
        /// "Equip best" on the server. With an <paramref name="outfit"/> (the word of "!equip tank" or "!equip rogue",
        /// RavenNest.Models.GearOutfit.Word) the server dresses the character for that role or line, as the game
        /// just did; without one, for what the character trains.
        /// </summary>
        public Task<bool> EquipBestItemsAsync(Guid characterId, string outfit = null)
        {
            if (client.UseV2)
            {
                return string.IsNullOrEmpty(outfit)
                    ? client.V2.Commands.CallAsync<bool>(Commands.EquipBest, CommandArgs.Pack(characterId))
                    : client.V2.Commands.CallAsync<bool>(Commands.EquipBest, CommandArgs.Pack(characterId, outfit));
            }

            if (!string.IsNullOrEmpty(outfit))
            {
                return request.Create()
                    .Identifier("v2/" + characterId)
                    .Method("equipall")
                    .AddParameter(outfit)
                    .Build()
                    .SendAsync<bool>(
                        ApiRequestTarget.Players,
                        ApiRequestType.Get);
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("equipall")
                .Build()
                .SendAsync<bool>(
                    ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        public Task<bool> ToggleHelmetAsync(Guid characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.ToggleHelmet, CommandArgs.Pack(characterId));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("toggle-helmet")
                .Build()
                .SendAsync<bool>(ApiRequestTarget.Players,
                    ApiRequestType.Get);
        }

        /// <summary>
        /// Hides the character's cape or shows it again; true when it shows now. Only over the V2 connection: there
        /// is no older web call for it, and a server that does not know the command answers false, which the caller
        /// does not act on (the game has already toggled, and the next appearance from the server says how it is).
        /// </summary>
        public Task<bool> ToggleCapeAsync(Guid characterId)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.ToggleCape, CommandArgs.Pack(characterId));
            }

            return Task.FromResult(false);
        }

        public Task<bool> UpdateAppearanceAsync(Guid characterId, int[] appearance)
        {
            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("appearance")
                .AddParameter("values", appearance)
                .Build()
                .SendAsync<bool>(ApiRequestTarget.Players, ApiRequestType.Post);
        }

        public Task<GiftItemResult> GiftItemAsync(Guid characterId, Guid receiverUserId, Guid inventoryItemId, long amount)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<GiftItemResult>(Commands.Gift, CommandArgs.Pack(characterId, receiverUserId, inventoryItemId, amount));
            }

            return request.Create()
                .Identifier("v3/" + characterId)
                .Method("gift")
                .AddParameter(receiverUserId.ToString())
                .AddParameter(inventoryItemId.ToString())
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<GiftItemResult>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        /// <summary>
        /// Sends coins from one character to another
        /// </summary>
        /// <param name="senderCharacterId"></param>
        /// <param name="receiverCharacterId"></param>
        /// <param name="amount"></param>
        /// <returns>The amount that was transfered. Returns -1 if amount is <= 0 or characters does not exist. -2 if coins are 0</returns>
        public Task<long> SendCoinsAsync(Guid senderCharacterId, Guid receiverCharacterId, long amount)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<long>(Commands.SendCoins, CommandArgs.Pack(senderCharacterId, receiverCharacterId, amount));
            }

            return request.Create()
                .Identifier(senderCharacterId.ToString())
                .Method("send-coins")
                .AddParameter(receiverCharacterId.ToString())
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<long>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        public Task<GiftItemResult> SendItemAsync(Guid characterId, string alias, Guid inventoryItemId, long amount)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<GiftItemResult>(Commands.SendItem, CommandArgs.Pack(characterId, alias, inventoryItemId, amount));
            }

            return request.Create()
                .Identifier(characterId.ToString())
                .Method("send")
                .AddParameter(alias)
                .AddParameter(inventoryItemId.ToString())
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<GiftItemResult>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        public Task<long> VendorInventoryItemAsync(Guid characterId, Guid inventoryItemId, long amount)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<long>(Commands.Vendor, CommandArgs.Pack(characterId, inventoryItemId, amount));
            }

            return request.Create()
                .Identifier("v2/" + characterId)
                .Method("vendor-instance")
                .AddParameter(inventoryItemId.ToString())
                .AddParameter(amount.ToString())
                .Build()
                .SendAsync<long>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        /// <summary>The character as the server has it now, inventory included (used to repair a missed inventory change).</summary>
        public Task<RavenNest.Models.Player> GetPlayerAsync(Guid characterId)
        {
            return request.Create()
                .Identifier(characterId.ToString())
                .Build()
                .SendAsync<RavenNest.Models.Player>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        public Task<int> GetHighscoreAsync(Guid id, string skill)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<int>(Commands.Highscore, CommandArgs.Pack(id, skill));
            }

            return request.Create()
               .Method("highscore")
               .AddParameter(id.ToString())
               .AddParameter(skill)
               .Build()
               .SendAsync<int>(ApiRequestTarget.Players, ApiRequestType.Get);
        }

        public Task<bool> SendLoyaltyUpdateAsync(LoyaltyUpdate req)
        {
            if (client.UseV2)
            {
                return client.V2.Commands.CallAsync<bool>(Commands.LoyaltyUpdate, CommandArgs.Pack(req));
            }

            return request.Create()
               .Method("loyalty")
               .Build()
               .SendAsync<bool>(ApiRequestTarget.Players, ApiRequestType.Post, req);
        }

        /// <summary>Everything the stream's players have on !auto use, for their pages on the website. Needs a server from after 0.9.8.5.</summary>
        public Task<bool> ReportAutoUseAsync(AutoUseReport report)
        {
            return request.Create()
               .Method("auto-use")
               .Build()
               .SendAsync<bool>(ApiRequestTarget.Players, ApiRequestType.Post, report);
        }


        private static async Task<bool> FirstOf(Task<bool[]> all)
        {
            var result = await all;
            return result != null && result.Length > 0 && result[0];
        }
    }

    public class AutoUseReport
    {
        public AutoUseReportEntry[] Entries { get; set; }
    }

    /// <summary>Kind: 0 = raid scrolls, 1 = dungeon scrolls, 2 = the item in ItemId.</summary>
    public class AutoUseReportEntry
    {
        public Guid CharacterId { get; set; }
        public int Kind { get; set; }
        public Guid ItemId { get; set; }
        public int Used { get; set; }
        public int Limit { get; set; }
    }
}