using System.Collections.Generic;
using RavenNest.Models;

public class EquipItem : ChatBotCommandHandler<string>
{
    public EquipItem(
        GameManager game,
        RavenBotConnection server,
        PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override async void Handle(string targetItem, GameMessage gm, GameClient client)
    {
        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        if (string.IsNullOrEmpty(targetItem))
        {
            return;
        }

        if (targetItem.Trim().Equals("all", System.StringComparison.OrdinalIgnoreCase))
        {
            // back to what is trained: an outfit asked for earlier ("!equip tank") is over
            player.Inventory.AskedOutfit = null;
            player.Outfits.Asked(null);
            player.EquipBestItems();
            await Game.RavenNest.Players.EquipBestItemsAsync(player.Id);
            client.SendReply(gm, Localization.MSG_EQUIPPED_ALL);
            return;
        }

        // "!equip offhand <weapon>": a one-handed weapon in the off-hand (dual wielding)
        if (TryOffHand(targetItem, out var offHandName))
        {
            await EquipOffHand(player, offHandName, gm, client);
            return;
        }

        // "!equip daggers": the best dagger in the main hand, the next one in the off-hand with Twin Blades
        if (IsDaggersWord(targetItem) && !OwnsItemNamed(player, targetItem.Trim()))
        {
            await EquipDaggers(player, gm, client);
            return;
        }

        // a role or a class gear line ("!equip tank", "!equip rogue"): only as the whole argument, and an item the
        // player owns by exactly that name comes first
        var outfit = GearOutfit.Parse(targetItem);
        if (outfit != null && !OwnsItemNamed(player, targetItem.Trim()))
        {
            await EquipOutfit(player, outfit, gm, client);
            return;
        }

        var ioc = Game.gameObject.GetComponent<IoCContainer>();
        var itemResolver = ioc.Resolve<IItemResolver>();
        var queriedItem = itemResolver.ResolveInventoryItem(player, targetItem, 5, EquippedState.NotEquipped);

        if (queriedItem.SuggestedItemNames.Length > 0)
        {
            client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND_SUGGEST, targetItem, string.Join(", ", queriedItem.SuggestedItemNames));
            return;
        }

        if (queriedItem.Item == null)
        {
            client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND, targetItem);
            return;
        }

        if (queriedItem.InventoryItem == null)
        {
            client.SendReply(gm, Localization.MSG_ITEM_NOT_OWNED, queriedItem.Item.Name);
            return;
        }

        // a look (the Santa Coat, the Candy Cane) is never worn alone: it goes over what is worn in its slot
        if (Transmog.IsLook(queriedItem.InventoryItem.Item))
        {
            await SkinCommand.PutOn(Game, player, queriedItem.InventoryItem, gm, client);
            return;
        }

        if (!queriedItem.InventoryItem.IsEquippableType)
        {
            client.SendReply(gm, Localization.MSG_EQUIP_NOT_EQUIPPABLE, queriedItem.InventoryItem.Name);
            return;
        }

        // the look on the piece it replaces moves to it (the server does the same): said in the reply
        var keptLook = SkinCommand.LookThatFollows(Game, player, queriedItem.InventoryItem);
        if (await player.EquipAsync(queriedItem.InventoryItem))
        {
            if (keptLook != null)
                client.SendReply(gm, Localization.MSG_LOOK_KEPT, queriedItem.InventoryItem.Name, keptLook.Name);
            else
                client.SendReply(gm, Localization.MSG_EQUIPPED, queriedItem.InventoryItem.Name);
        }
        else
        {
            player.AnnounceLevelToLowToEquip(queriedItem.InventoryItem);
        }
    }

    private static readonly string[] OffHandWords = { "offhand ", "off-hand ", "off hand ", "oh " };

    private static bool TryOffHand(string text, out string itemName)
    {
        itemName = null;
        var t = text.Trim();
        foreach (var word in OffHandWords)
        {
            if (t.Length > word.Length && t.StartsWith(word, System.StringComparison.OrdinalIgnoreCase))
            {
                itemName = t.Substring(word.Length).Trim();
                return itemName.Length > 0;
            }
        }
        return false;
    }

    /// <summary>
    /// "!equip offhand Rune Sword" (dual wielding, docs/dual-wield-design.md): with Twin Blades learned, a one-handed
    /// melee weapon goes into the off-hand, in place of a shield. The server decides; the game shows what it pushes.
    /// </summary>
    private async System.Threading.Tasks.Task EquipOffHand(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        if (player.SkillBuild == null || !player.SkillBuild.DualWield)
        {
            client.SendReply(gm, Localization.MSG_OFFHAND_NEEDS_TWIN_BLADES);
            return;
        }

        var ioc = Game.gameObject.GetComponent<IoCContainer>();
        var itemResolver = ioc.Resolve<IItemResolver>();
        var queried = itemResolver.ResolveInventoryItem(player, name, 5, EquippedState.NotEquipped);
        if (queried.SuggestedItemNames.Length > 0)
        {
            client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND_SUGGEST, name, string.Join(", ", queried.SuggestedItemNames));
            return;
        }
        if (queried.Item == null)
        {
            client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND, name);
            return;
        }
        if (queried.InventoryItem == null)
        {
            client.SendReply(gm, Localization.MSG_ITEM_NOT_OWNED, queried.Item.Name);
            return;
        }

        var item = queried.InventoryItem;
        if (!InventoryItemFlags.CanBeOffHand(item.Item.Type))
        {
            client.SendReply(gm, Localization.MSG_OFFHAND_ONE_HANDED, item.Name);
            return;
        }
        var main = player.Inventory.GetMeleeWeapon();
        if (main != null && InventoryItemFlags.IsTwoHanded(main.Item.Type))
        {
            client.SendReply(gm, Localization.MSG_OFFHAND_TWO_HANDED, main.Name);
            return;
        }
        if (!player.Inventory.CanEquipItem(item))
        {
            player.AnnounceLevelToLowToEquip(item);
            return;
        }

        if (await Game.RavenNest.Players.EquipOffHandAsync(player.Id, item.InstanceId))
        {
            client.SendReply(gm, Localization.MSG_EQUIPPED_OFFHAND, item.Name);
        }
        else
        {
            client.SendReply(gm, Localization.MSG_OFFHAND_FAILED, item.Name);
        }
    }

    private static bool IsDaggersWord(string text)
    {
        var t = text.Trim();
        return t.Equals(RavenNest.Combat.Daggers.Word, System.StringComparison.OrdinalIgnoreCase)
            || t.Equals("dagger", System.StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     "!equip daggers" (docs/daggers-design.md): the server equips the best dagger in the main hand and, with Twin
    ///     Blades, the next one (or a second of the same) in the off-hand, picked by RavenNest.Combat.Daggers.Pick; the
    ///     game picks the same way for the reply and shows what the server pushes. Without Twin Blades the shield stays.
    /// </summary>
    private async System.Threading.Tasks.Task EquipDaggers(PlayerController player, GameMessage gm, GameClient client)
    {
        var twinBlades = player.SkillBuild != null && player.SkillBuild.DualWield;
        var owned = new List<RavenNest.Combat.Daggers.Owned>();
        var names = new Dictionary<System.Guid, string>();
        foreach (var item in player.Inventory.GetAllItems())
        {
            if (item?.Item == null || !RavenNest.Combat.Daggers.IsDagger(item.Item.Id) || item.Amount <= 0) continue;
            if (!player.Inventory.CanEquipItem(item)) continue;
            var score = RavenNest.Combat.Daggers.Score(item.Item.Id, Inventory.GetItemValue(item), item.Item.WeaponPower, true);
            owned.Add(new RavenNest.Combat.Daggers.Owned { ItemId = item.Item.Id, Name = item.Item.Name, Score = score, Amount = item.Amount });
            names[item.Item.Id] = item.Item.Name;
        }

        RavenNest.Combat.Daggers.Pick(owned, twinBlades, out var mainId, out var offId);
        if (mainId == System.Guid.Empty)
        {
            client.SendReply(gm, Localization.MSG_EQUIP_DAGGERS_NONE);
            return;
        }

        var main = player.Inventory.GetMeleeWeapon();
        var off = player.Inventory.GetOffHandWeapon();
        var already = main?.Item != null && main.Item.Id == mainId
            && (offId == System.Guid.Empty || (off?.Item != null && off.Item.Id == offId));

        if (!already && !await Game.RavenNest.Players.EquipBestItemsAsync(player.Id, RavenNest.Combat.Daggers.Word))
        {
            client.SendReply(gm, Localization.MSG_EQUIP_DAGGERS_FAILED);
            return;
        }

        var mainName = names[mainId];
        if (offId != System.Guid.Empty)
        {
            client.SendReply(gm, already ? Localization.MSG_EQUIPPED_DAGGERS_ALREADY : Localization.MSG_EQUIPPED_DAGGERS, mainName, names[offId]);
        }
        else if (twinBlades)
        {
            client.SendReply(gm, Localization.MSG_EQUIPPED_DAGGER_ONLY_ONE, mainName);
        }
        else
        {
            client.SendReply(gm, Localization.MSG_EQUIPPED_DAGGER_NO_TWIN_BLADES, mainName);
        }
    }

    private static bool OwnsItemNamed(PlayerController player, string name)
    {
        foreach (var item in player.Inventory.GetAllItems())
        {
            if (item == null || item.Item == null) continue;
            if (name.Equals(item.Item.Name, System.StringComparison.OrdinalIgnoreCase) ||
                name.Equals(item.Name, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    ///     "!equip tank", "!equip rogue": the game dresses the player for the role or in the line, then the server
    ///     does the same from the same word (RavenNest.Models.GearOutfit), and the reply names what is worn.
    /// </summary>
    private async System.Threading.Tasks.Task EquipOutfit(PlayerController player, GearOutfit outfit, GameMessage gm, GameClient client)
    {
        var before = WornArmor(player);
        if (!player.Inventory.EquipOutfit(outfit))
        {
            // a line by name the player has nothing of: nothing changed, here or on the server
            client.SendReply(gm, Localization.MSG_EQUIP_OUTFIT_NO_GEAR, GearOutfit.NameOf(outfit.Line));
            return;
        }

        // what is worn now, read before the server answers. Compared by item, not by stack: "equip best" may take a
        // piece off and the outfit puts it back on, which makes a new entry for the same item here
        var after = WornArmor(player);
        var wornBefore = new HashSet<System.Guid>();
        foreach (var item in before) wornBefore.Add(item.Item.Id);
        var changed = after.Count != before.Count;
        for (var i = 0; !changed && i < after.Count; ++i) changed = !wornBefore.Contains(after[i].Item.Id);
        var worn = WornOf(outfit, after, out var line);
        var kept = !outfit.OnlyLine
            ? outfit.Skill != player.ActiveSkill
            : !ItemLines.Has(ItemLines.Fits(player.ActiveSkill), outfit.Line);

        // with outfits per skill the role or line belongs to the outfit that is on: the server keeps it with that
        // outfit, so it comes back with it and is forgotten with "!equip all" (docs/outfits-design.md)
        player.Outfits.Asked(outfit);
        await Game.RavenNest.Players.EquipBestItemsAsync(player.Id, outfit.Word);

        if (worn == null)
        {
            // a role, and the player has no class gear for it: the best of everything is on, as after "!equip all"
            client.SendReply(gm, Localization.MSG_EQUIP_OUTFIT_NO_ROLE_GEAR, outfit.Skill.ToString().ToLowerInvariant());
            return;
        }

        var format = !changed ? Localization.MSG_EQUIPPED_OUTFIT_ALREADY
            : kept ? Localization.MSG_EQUIPPED_OUTFIT_KEPT
            : Localization.MSG_EQUIPPED_OUTFIT;
        client.SendReply(gm, format, GearOutfit.NameOf(line), worn);
    }

    private static List<GameInventoryItem> WornArmor(PlayerController player)
    {
        var worn = new List<GameInventoryItem>();
        foreach (var item in player.Inventory.GetEquipmentsOfCategory(ItemCategory.Armor))
        {
            if (item != null && item.Item != null && Inventory.IsArmorSlot(Inventory.GetEquipmentSlot(item.Item.Type))) worn.Add(item);
        }
        return worn;
    }

    /// <summary>
    ///     What the reply names: the line of the outfit that is worn (for a role, the fitting line with the most
    ///     pieces on) and its tiers by name, the best first: "Aegis", "Windrunner and Warden". Null when no piece of
    ///     the outfit is worn.
    /// </summary>
    private static string WornOf(GearOutfit outfit, List<GameInventoryItem> worn, out ItemLine line)
    {
        line = outfit.Line;
        if (!outfit.OnlyLine)
        {
            var most = 0;
            foreach (var candidate in ItemLines.In(outfit.Fits))
            {
                var count = 0;
                foreach (var item in worn)
                {
                    if (ItemLines.IsClassGear(item.Item.Material) && ItemLines.Of(item.Item.Material) == candidate) count++;
                }
                // between two lines with as many pieces on, the one the word names
                if (count > most || (count == most && count > 0 && candidate == outfit.Line))
                {
                    most = count;
                    line = candidate;
                }
            }
            if (most == 0) return null;
        }

        // the tiers worn of that line, the highest first (materials are in the order of their tiers); three names at most
        var pieces = new List<GameInventoryItem>();
        foreach (var item in worn)
        {
            var material = item.Item.Material;
            if (ItemLines.IsOf(line, material)) pieces.Add(item);
        }
        if (pieces.Count == 0) return null;
        pieces.Sort((a, b) => ((int)b.Item.Material).CompareTo((int)a.Item.Material));
        var names = new List<string>();
        foreach (var item in pieces)
        {
            var name = item.Item.Material != ItemMaterial.None ? Utility.AddSpacesToSentence(item.Item.Material.ToString()) : item.Item.Name;
            if (!names.Contains(name) && names.Count < 3) names.Add(name);
        }
        if (names.Count == 1) return names[0];
        return string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
    }
}
