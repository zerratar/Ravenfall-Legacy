using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;

public class EnchantItem : ChatBotCommandHandler<string>
{
    public EnchantItem(
        GameManager game,
        RavenBotConnection server,
        PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override async void Handle(string inputQuery, GameMessage gm, GameClient client)
    {
        //// Only game admins can use enchant in this version.
        //if (!GameVersion.TryParse("0.7.9.2a", out var minVersion))
        //{
        //    return;
        //}

        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        if (player.clanHandler == null || !player.clanHandler.InClan)
        {
            client.SendReply(gm, Localization.MSG_ENCHANT_CLAN_SKILL);
            return;
        }

        if (string.IsNullOrEmpty(inputQuery))
        {
            client.SendReply(gm, Localization.MSG_ENCHANT_MISSING_ARGS);
            return;
        }

        var query = inputQuery;

        // req or requirement anywhere asks what it takes. It was only seen between two words, and with an item you own the
        // word was taken out and the item enchanted for real
        var words = query.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        var checkForCost = words.Any(IsReqWord);
        if (checkForCost) query = string.Join(" ", words.Where(x => !IsReqWord(x)));

        var isReplace = query.ToLower().IndexOf("replace") >= 0;
        if (isReplace) query = query.Replace("replace", "");


        var inventoryItem = player.Inventory.GetAllItems().FirstOrDefault(x => x.Name.Equals(query.Trim(), System.StringComparison.OrdinalIgnoreCase));

        if (inventoryItem == null)
        {

            var ioc = Game.gameObject.GetComponent<IoCContainer>();
            var itemResolver = ioc.Resolve<IItemResolver>();
            var queriedItem = itemResolver.ResolveTradeQuery(query, parsePrice: false, parseAmount: false, playerToSearch: player);

            if (queriedItem.SuggestedItemNames.Length > 0)
            {
                client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND_SUGGEST, query, string.Join(", ", queriedItem.SuggestedItemNames));
                return;
            }

            if (queriedItem.Item == null)
            {
                client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND, query);
                return;
            }

            if (checkForCost)
            {
                client.SendReply(gm, Localization.MSG_ENCHANT_COST_NO_REQ, queriedItem.Item.Name);
                return;
            }

            //var item = queriedItem.InventoryItem;
            //if (item == null)
            //{
            //    client.SendReply(gm, Localization.MSG_ITEM_NOT_OWNED, queriedItem.Item.Name);
            //    return;
            //}

            client.SendReply(gm, Localization.MSG_ITEM_NOT_OWNED, queriedItem.Item.Name);
            return;
        }

        if (checkForCost)
        {
            client.SendReply(gm, Localization.MSG_ENCHANT_COST_NO_REQ, inventoryItem.Name);
            return;
        }

        if ((inventoryItem.Enchantments != null && inventoryItem.Enchantments.Count > 0) || !string.IsNullOrEmpty(inventoryItem.InventoryItem.Enchantment))
        {
            if (!isReplace)
            {
                client.SendReply(gm, Localization.MSG_ENCHANT_WARN_REPLACE, inventoryItem.Name, FormatEnchantmentValues(inventoryItem.Enchantments));
                return;
            }
        }

        var result = await Game.RavenNest.Players.EnchantInventoryItemAsync(player.Id, inventoryItem.InstanceId);
        if (result == null || result.Result == ItemEnchantmentResultValue.Error)
        {
            client.SendReply(gm, Localization.MSG_ENCHANT_UNKNOWN_ERROR);
            return;
        }

        // when it is ready again (EnchantReminder); an item that cannot be enchanted starts no cooldown
        if (result.Cooldown != null) EnchantReminder.Set(player, result.Cooldown);

        var cooldown = result.Cooldown.GetValueOrDefault() - System.DateTime.UtcNow;
        var cooldownString = GetCooldownString(cooldown);
        if (!result.Success)
        {

            if (result.Result == ItemEnchantmentResultValue.NotAvailable)
            {
                client.SendReply(gm, Localization.MSG_ENCHANT_NOT_AVAILABLE);
                return;
            }

            if (result.Result == ItemEnchantmentResultValue.NotEnchantable)
            {
                client.SendReply(gm, Localization.MSG_ENCHANT_NOT_ENCHANTABLE, inventoryItem.Name);
                return;
            }

            if (result.Result == ItemEnchantmentResultValue.Failed)
            {
                client.SendReply(gm, Localization.MSG_ENCHANT_FAILED, inventoryItem.Name, cooldownString);
                return;
            }

            client.SendReply(gm, Localization.MSG_ENCHANT_COOLDOWN, cooldownString);
            return;
        }

        var enchantedItem = result.EnchantedItem;
        var oldItemName = result.OldItemStack.Name ?? Game.Items.Get(result.OldItemStack.ItemId)?.Name;

        GameInventoryItem addedItem = null;

        var inventory = player.Inventory;
        var wasEquipped = inventory.IsEquipped(inventoryItem);
        if (inventory.FedByServer)
        {
            // the server's feed brings the enchanted stack (server authority); the reply's copy names it until then
            addedItem = new GameInventoryItem(player, enchantedItem, Game.Items.Get(enchantedItem.ItemId));
            WearWhenArrived(player, enchantedItem, wasEquipped);
        }
        else
        {
            if (wasEquipped)
            {
                player.Unequip(inventoryItem);
            }

            if (result.OldItemStack.Id != enchantedItem.Id)
            {
                inventory.RemoveByInventoryId(result.OldItemStack.Id, 1);
                addedItem = inventory.AddToBackpack(enchantedItem, 1);
            }
            else
            {
                addedItem = inventory.ApplyEnchantment(enchantedItem);
            }

            if (wasEquipped)
            {
                player.Equip(addedItem, false);
            }

            inventory.UpdateEquipmentEffect();
        }

        if (string.IsNullOrEmpty(result.OldItemStack.Enchantment))
        {
            client.SendReply(gm, Localization.MSG_ENCHANT_SUCCESS, oldItemName, addedItem.Name, cooldownString);
        }
        else
        {
            client.SendReply(gm, Localization.MSG_ENCHANT_REPLACE, oldItemName, addedItem.Name, cooldownString);
        }

        client.SendReply(gm, Localization.MSG_ENCHANT_STATS, FormatEnchantmentValues(addedItem.Enchantments), addedItem.Name);

        player.LastEnchantedItem = addedItem;
        player.LastEnchantedItemExpire = DateTime.UtcNow.AddMinutes(2);
    }

    // The enchanted stack, once the feed has it with its enchantment: worn again if the item was, and the one
    // !disenchant last means. Taking one off a stack of several leaves the server's new stack unequipped.
    private static async void WearWhenArrived(PlayerController player, InventoryItem enchanted, bool wasEquipped)
    {
        try
        {
            var stack = await player.Inventory.WaitForStackAsync(enchanted.Id, x => x.InventoryItem.Enchantment == enchanted.Enchantment);
            if (!player || stack == null) return;
            if (player.LastEnchantedItem != null && player.LastEnchantedItem.InstanceId == stack.InstanceId) player.LastEnchantedItem = stack;
            if (wasEquipped && !player.Inventory.IsEquipped(stack))
            {
                player.Equip(stack, false);
                player.Inventory.UpdateEquipmentEffect();
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("EnchantItem.WearWhenArrived: " + exc);
        }
    }

    private string FormatEnchantmentValues(IReadOnlyList<ItemEnchantment> enchantments)
    {
        if (enchantments == null) return string.Empty;
        return string.Join(", ", enchantments.Select(x => Localization.StatName(x.Name) + " +" + (x.ValueType == AttributeValueType.Percent ? (int)(x.Value * 100) + "%" : x.Value.ToString())));
    }

    private string GetCooldownString(System.TimeSpan cooldown)
    {
        if (cooldown.Hours > 0)
        {
            return string.Format(Localization.MSG_ENCHANT_TIME_HOURS, (int)cooldown.TotalHours);
        }

        if (cooldown.Minutes > 0)
        {
            return string.Format(Localization.MSG_ENCHANT_TIME_MINUTES, (int)cooldown.TotalMinutes);
        }

        if (cooldown.Seconds > 0)
        {
            return string.Format(Localization.MSG_ENCHANT_TIME_SECONDS, (int)cooldown.TotalSeconds);
        }

        return Localization.MSG_ENCHANT_TIME_MOMENT;
    }

    private static bool IsReqWord(string word) =>
        word.Equals("req", System.StringComparison.OrdinalIgnoreCase) || word.Equals("requirement", System.StringComparison.OrdinalIgnoreCase) || word.Equals("requirements", System.StringComparison.OrdinalIgnoreCase);
}
