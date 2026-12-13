using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RavenNest.Models;

/// <summary>
///     Looks (docs/event-cosmetics-and-pets-design.md): a look item (Category Skin: the Santa Coat, the Candy Cane) has no
///     stats and is never worn alone; it goes over what is worn in its slot, and stays in the slot when the gear under it
///     changes. "!skin" lists the looks worn, "!skin santa coat" puts one on (as "!equip santa coat" does), and
///     "!skin off chest" takes the one on a slot off, back into the bag. The server applies the rule
///     (RavenNest.Models.Transmog) and pushes the stacks; the game shows what it pushes.
/// </summary>
public class SkinCommand : ChatBotCommandHandler<string>
{
    public SkinCommand(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override async void Handle(string data, GameMessage gm, GameClient client)
    {
        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        try
        {
            var text = (data ?? "").Trim();
            if (text.Length == 0 || text.Equals("list", StringComparison.OrdinalIgnoreCase) || text.Equals("looks", StringComparison.OrdinalIgnoreCase))
            {
                List(player, gm, client);
                return;
            }

            var lower = text.ToLowerInvariant();
            foreach (var word in new[] { "off ", "remove ", "clear " })
            {
                if (lower.StartsWith(word))
                {
                    await TakeOff(Game, player, text.Substring(word.Length).Trim(), gm, client);
                    return;
                }
            }
            if (lower == "off" || lower == "remove" || lower == "clear")
            {
                client.SendReply(gm, Localization.MSG_LOOK_OFF_WHICH);
                return;
            }

            var ioc = Game.gameObject.GetComponent<IoCContainer>();
            var itemResolver = ioc.Resolve<IItemResolver>();
            var queried = itemResolver.ResolveInventoryItem(player, text, 5, EquippedState.NotEquipped, includeSkinnedItems: false);
            if (queried.InventoryItem == null)
            {
                if (queried.SuggestedItemNames != null && queried.SuggestedItemNames.Length > 0)
                    client.SendReply(gm, Localization.MSG_ITEM_NOT_FOUND_SUGGEST, text, string.Join(", ", queried.SuggestedItemNames));
                else
                    client.SendReply(gm, Localization.MSG_LOOK_NOT_OWNED, text);
                return;
            }

            if (!Transmog.IsLook(queried.InventoryItem.Item))
            {
                client.SendReply(gm, Localization.MSG_LOOK_NOT_A_LOOK, queried.InventoryItem.Item.Name);
                return;
            }

            await PutOn(Game, player, queried.InventoryItem, gm, client);
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("!skin failed: " + exc);
            client.SendReply(gm, Localization.MSG_LOOK_FAILED, data);
        }
    }

    /// <summary>"!equip santa coat" and "!skin santa coat": the look item from the bag onto what is worn in its slot.</summary>
    public static async Task PutOn(GameManager game, PlayerController player, GameInventoryItem lookStack, GameMessage gm, GameClient client)
    {
        var look = lookStack.Item;
        var worn = player.Inventory.GetWornForLook(look);
        if (worn == null)
        {
            // something in the slot that the look does not fit (a staff for a Candy Cane), or nothing there at all
            var slot = Transmog.SlotOf(look.Type);
            var inSlot = player.Inventory.GetWornInSlot(slot).FirstOrDefault();
            if (inSlot != null)
                client.SendReply(gm, Localization.MSG_LOOK_WRONG_TYPE, look.Name, TypeName(look.Type), inSlot.Item.Name);
            else
                client.SendReply(gm, Localization.MSG_LOOK_NOTHING_THERE, look.Name, SlotWords(slot));
            return;
        }

        if (await game.RavenNest.Players.SkinItemAsync(player.Id, worn.InstanceId, look.Id))
        {
            client.SendReply(gm, Localization.MSG_LOOK_APPLIED, player.PlayerName, worn.Item.Name, look.Name);
        }
        else
        {
            client.SendReply(gm, Localization.MSG_LOOK_FAILED, worn.Item.Name);
        }
    }

    /// <summary>"!skin off chest": the looks on a slot back into the bag.</summary>
    public static async Task TakeOff(GameManager game, PlayerController player, string slotWord, GameMessage gm, GameClient client)
    {
        var slot = Transmog.ParseSlot(slotWord);
        if (slot == LookSlot.None)
        {
            client.SendReply(gm, Localization.MSG_LOOK_OFF_WHICH);
            return;
        }

        var skinned = player.Inventory.GetWornInSlot(slot).Where(x => LookOf(game, x) != null).ToList();
        if (skinned.Count == 0)
        {
            client.SendReply(gm, Localization.MSG_LOOK_OFF_NONE, Transmog.SlotName(slot));
            return;
        }

        foreach (var worn in skinned)
        {
            var look = LookOf(game, worn);
            if (await game.RavenNest.Players.UnskinItemAsync(player.Id, worn.InstanceId))
                client.SendReply(gm, Localization.MSG_LOOK_REMOVED, worn.Item.Name, look.Name);
            else
                client.SendReply(gm, Localization.MSG_LOOK_OFF_FAILED, worn.Item.Name);
        }
    }

    private void List(PlayerController player, GameMessage gm, GameClient client)
    {
        var parts = new List<string>();
        foreach (var worn in player.Inventory.Equipped)
        {
            var look = LookOf(Game, worn);
            if (look == null || worn.Item == null) continue;
            var slot = Transmog.SlotOf(worn.Item.Type);
            if (slot == LookSlot.Weapon && Inventory.IsOffHand(worn)) slot = LookSlot.OffHand;
            parts.Add(string.Format(Localization.MSG_LOOK_LIST_ITEM, look.Name, slot == LookSlot.Weapon ? worn.Item.Name : Transmog.SlotName(slot)));
        }

        if (parts.Count == 0) client.SendReply(gm, Localization.MSG_LOOK_LIST_NONE);
        else client.SendReply(gm, Localization.MSG_LOOK_LIST, string.Join(", ", parts));
    }

    private static Item LookOf(GameManager game, GameInventoryItem worn)
    {
        if (worn == null) return null;
        var id = worn.InventoryItem?.TransmogrificationId ?? worn.TransmogrificationId;
        if (id == null) return null;
        return worn.SkinItem ?? game.Items.Get(id.Value);
    }

    /// <summary>"your head", "your chest", "your main hand".</summary>
    private static string SlotWords(LookSlot slot)
    {
        switch (slot)
        {
            case LookSlot.Weapon: return "a weapon";
            case LookSlot.OffHand: return "your off-hand";
            default: return "your " + Transmog.SlotName(slot);
        }
    }

    /// <summary>A weapon type as players say it: "a one-handed sword".</summary>
    private static string TypeName(ItemType type)
    {
        switch (type)
        {
            case ItemType.OneHandedSword: return "a one-handed sword";
            case ItemType.TwoHandedSword: return "a two-handed sword";
            case ItemType.OneHandedAxe: return "a one-handed axe";
            case ItemType.TwoHandedAxe: return "a two-handed axe";
            case ItemType.TwoHandedStaff: return "a staff";
            case ItemType.TwoHandedBow: return "a bow";
            case ItemType.TwoHandedSpear: return "a spear";
            case ItemType.Shield: return "a shield";
            default: return "your " + Transmog.SlotName(Transmog.SlotOf(type));
        }
    }

    /// <summary>
    ///     What "!equip" says when a look followed its slot: the look on the piece coming off, when it fits the new one
    ///     and that one has none (RavenNest.Models.Transmog.Follows, as the server moves it); null when none moves.
    /// </summary>
    public static Item LookThatFollows(GameManager game, PlayerController player, GameInventoryItem newPiece)
    {
        if (newPiece?.Item == null || newPiece.TransmogrificationId != null || newPiece.InventoryItem?.TransmogrificationId != null) return null;
        var old = player.Inventory.GetEquipmentOfType(newPiece.Item.Category, newPiece.Item.Type);
        if (old == null || old == newPiece) return null;
        var look = LookOf(game, old);
        return look != null && Transmog.Follows(look, newPiece.Item, false) ? look : null;
    }
}
