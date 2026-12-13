using System;
using System.Collections;
using System.Collections.Generic;
using Shinobytes.Linq;
using System.Runtime.CompilerServices;
using RavenNest.Models;
using UnityEngine;

public class GameInventoryItem
{
    public Item Item { get; }
    public Item SkinItem { get; set; }
    public IReadOnlyList<ItemEnchantment> Enchantments { get; set; }
    public Guid? TransmogrificationId { get; set; }
    public InventoryItem InventoryItem { get; set; }
    public PlayerController Player { get; }
    public GameInventoryItem(PlayerController owner, InventoryItem instance, Item item, Item? skinItem = null)
    {
        this.Player = owner;
        this.InventoryItem = instance;
        this.Item = item;
        this.SkinItem = skinItem;
        this.Enchantments = Inventory.GetItemEnchantments(instance.Enchantment);
        this.TransmogrificationId = instance.TransmogrificationId;

        Soulbound = instance.Soulbound || item.Soulbound;
        RequiredDefenseLevel = item.RequiredDefenseLevel;
        RequiredAttackLevel = item.RequiredAttackLevel;
        RequiredSlayerLevel = item.RequiredSlayerLevel;
        RequiredMagicLevel = item.RequiredMagicLevel;
        RequiredRangedLevel = item.RequiredRangedLevel;
        RequiredTamingLevel = RavenNest.Models.ItemLines.TamingLevelFor(item.Material, item.Level);
        Name = instance.Name ?? item.Name;
        ItemId = item.Id;
        Type = item.Type;
        Category = item.Category;
    }

    public bool IsEquippableType =>
        Category == ItemCategory.Weapon ||
        Category == ItemCategory.Armor ||
        Category == ItemCategory.Cosmetic ||
        Category == ItemCategory.Pet ||
        Category == ItemCategory.Skin ||
        Category == ItemCategory.Ring ||
        Category == ItemCategory.Amulet ||
        Category == BoatItems.Category;

    public bool CanBeEquipped()
    {
        if (!IsEquippableType)
            return false;

        if (Category == ItemCategory.Resource ||
            Category == ItemCategory.Food ||
            Category == ItemCategory.Scroll ||
            Type == ItemType.Woodcutting ||
            Type == ItemType.Alchemy ||
            Type == ItemType.Fishing ||
            Type == ItemType.Mining ||
            Type == ItemType.Farming ||
            Type == ItemType.Cooking ||
            Type == ItemType.Crafting ||
            Category == ItemCategory.LootBox ||
            Category == ItemCategory.QuestItem ||
            // a look is worn over gear, never alone: "!equip santa coat" puts it on what is worn (RavenNest.Models.Transmog)
            Category == ItemCategory.Skin)
            return false;

        return Player.Stats.Defense.Level >= RequiredDefenseLevel
            && Player.Stats.Attack.Level >= RequiredAttackLevel
            && Player.Stats.Slayer.Level >= RequiredSlayerLevel
            && (Player.Stats.Magic.Level >= RequiredMagicLevel || Player.Stats.Healing.Level >= RequiredMagicLevel)
            && Player.Stats.Ranged.Level >= RequiredRangedLevel
            && (RequiredTamingLevel <= 0 || Player.Stats.Taming.Level >= RequiredTamingLevel);
    }

    public bool Soulbound { get; set; }
    public int RequiredDefenseLevel { get; set; }
    public int RequiredAttackLevel { get; set; }
    public int RequiredSlayerLevel { get; set; }
    public int RequiredMagicLevel { get; set; }
    public int RequiredRangedLevel { get; set; }
    /// <summary>The Beastmaster line needs Taming (RavenNest.Models.ItemLines.TamingLevelFor); 0 for anything else.</summary>
    public int RequiredTamingLevel { get; set; }
    public string Name { get; set; }
    public Guid InstanceId { get => InventoryItem.Id; set => InventoryItem.Id = value; }
    public Guid ItemId { get; set; }
    public ItemCategory Category { get; set; }

    public ItemType Type { get; set; }

    public long Amount
    {
        get => InventoryItem.Amount;
        set => InventoryItem.Amount = value;
    }
    public ItemController Controller { get; set; }

    internal void UpdateAppearance()
    {
        Controller.CleanupModel();
        this.Controller.Skin = SkinItem;
        this.Controller.UpdateAppearance();
    }
    //public string Tag { get; set; }
    //public double Amount { get; set; }
}

public class Inventory : MonoBehaviour
{
    private List<GameInventoryItem> backpack = new List<GameInventoryItem>();
    private List<GameInventoryItem> equipped = new List<GameInventoryItem>();
    private PlayerController player;
    private PlayerEquipment equipment;
    private GameManager gameManager;
    private GameInventoryItem equippedMeleeWeapon;
    private GameInventoryItem lastAddedItem;
    private ItemManager itemManager;
    private readonly object mutex = new object();

    private void Awake()
    {
        if (!gameManager) gameManager = FindAnyObjectByType<GameManager>();
        player = GetComponent<PlayerController>();
        equipment = GetComponent<PlayerEquipment>();

        if (gameManager)
        {
            itemManager = gameManager.Items;
        }

        if (!itemManager)
        {
            itemManager = FindAnyObjectByType<ItemManager>();
        }
    }

    public IReadOnlyList<GameInventoryItem> Equipped => equipped;

    /// <summary>
    /// The server's inventory feed keeps this inventory (RavenNest.SDK.V2.InventorySync): whatever a server call
    /// changes arrives by itself, as the stacks are now. A handler must then not change the inventory again after the
    /// call: when the feed came first, the change counts twice (the negative coins after a gift, 2026-11-07, was the
    /// same race). The server has the say; the game shows what it sends. Bots are the game's own and not fed.
    /// Changing the inventory before a server call is fine (an item found): the feed's numbers follow.
    /// </summary>
    public bool FedByServer => player && !player.IsBot && gameManager && gameManager.RavenNest != null && gameManager.RavenNest.InventoryFeedOn;

    /// <summary>How many of an item the inventory holds, equipped or not.</summary>
    public long CountOf(Guid itemId)
    {
        lock (mutex)
        {
            long count = 0;
            foreach (var x in backpack) if (x.InventoryItem.ItemId == itemId) count += x.InventoryItem.Amount;
            foreach (var x in equipped) if (x.InventoryItem.ItemId == itemId) count += x.InventoryItem.Amount;
            return count;
        }
    }

    /// <summary>
    /// Waits for what a server call gave to come in by the feed (<see cref="FedByServer"/>): a stack of the item once
    /// the inventory holds more than <paramref name="countBefore"/> of it. Null when it did not come in time. Main
    /// thread.
    /// </summary>
    public System.Threading.Tasks.Task<GameInventoryItem> WaitForItemAsync(Guid itemId, long countBefore, float seconds = 6f)
    {
        return WaitForAsync(() => CountOf(itemId) > countBefore ? PlainStackOf(itemId) : null, seconds);
    }

    /// <summary>
    /// Waits for a stack to come in by the feed (<see cref="FedByServer"/>), and to be as <paramref name="ready"/>
    /// wants it when given. Null when it did not come in time. Main thread.
    /// </summary>
    public System.Threading.Tasks.Task<GameInventoryItem> WaitForStackAsync(Guid inventoryItemId, Func<GameInventoryItem, bool> ready = null, float seconds = 6f)
    {
        return WaitForAsync(() =>
        {
            var stack = GetInventoryItem(inventoryItemId);
            return stack != null && (ready == null || ready(stack)) ? stack : null;
        }, seconds);
    }

    private async System.Threading.Tasks.Task<GameInventoryItem> WaitForAsync(Func<GameInventoryItem> find, float seconds)
    {
        var until = Time.realtimeSinceStartup + seconds;
        while (this && player)
        {
            var found = find();
            if (found != null) return found;
            if (Time.realtimeSinceStartup >= until) return null;
            await System.Threading.Tasks.Task.Delay(100);
        }
        return null;
    }

    // a stack of the item without an enchantment or a skin, the backpack's first
    private GameInventoryItem PlainStackOf(Guid itemId)
    {
        lock (mutex)
        {
            GameInventoryItem any = null;
            foreach (var x in backpack.Concat(equipped))
            {
                if (x.InventoryItem.ItemId != itemId) continue;
                if (string.IsNullOrEmpty(x.InventoryItem.Enchantment) && x.InventoryItem.TransmogrificationId == null) return x;
                any ??= x;
            }
            return any;
        }
    }

    public void RemoveByItemId(Guid itemId, long amount)
    {
        lock (mutex)
        {
            var target = FromBackpack(itemId);
            if (target == null)
            {
                return;
            }

            target.InventoryItem.Amount -= amount;
            if (target.InventoryItem.Amount <= 0)
            {
                backpack.Remove(target);
            }
        }
    }

    public bool Contains(Guid itemId, int amount)
    {
        lock (mutex)
        {
            var target = FromBackpack(itemId);
            if (target == null)
            {
                return false;
            }

            return target.Amount >= amount;
        }
    }

    public void Remove(GameInventoryItem item, double amount, bool removeEquipped = false)
    {
        lock (mutex)
        {
            if (removeEquipped)
            {
                if (IsEquipped(item))
                {
                    equipped.Remove(item);
                    EquipAll();
                    return;
                }
            }

            item.Amount -= (long)amount;
            if (item.Amount <= 0)
            {
                backpack.Remove(item);
            }
        }
    }

    internal void RemoveByInventoryId(Guid inventoryItemId, long amount)
    {
        lock (mutex)
        {
            var equippedItem = this.equipped.FirstOrDefault(x => x.InstanceId == inventoryItemId);
            if (equippedItem != null)
            {
                this.equipped.Remove(equippedItem);
                EquipAll();
            }
            var backpackItem = this.backpack.FirstOrDefault(x => x.InstanceId == inventoryItemId);
            if (backpackItem != null)
            {

                if (amount >= backpackItem.Amount)
                {
                    this.backpack.Remove(backpackItem);
                }
                else
                {
                    backpackItem.Amount -= amount;
                }
            }
            //this.equipped
        }
    }

    public void Create(IReadOnlyList<InventoryItem> inventoryItems)
    {
        lock (mutex)
        {
            backpack.Clear();

            for (int i = 0; i < inventoryItems.Count; i++)
            {
                InventoryItem item = inventoryItems[i];
                var loadedItem = itemManager.Get(item.ItemId);
                if (loadedItem == null) continue;

                var skin = itemManager.Get(item.TransmogrificationId);
                var gameItem = new GameInventoryItem(this.player, item, loadedItem, skin);

                if (item.Equipped)
                {
                    Equip(gameItem, false);
                }
                else
                {
                    backpack.Add(gameItem);
                }
            }

            if (equipped.Count > 0)
            {
                equipment.EquipAll(equipped);
            }
            else
            {
                var appearance = player.Appearance;
                appearance.UpdateAppearance();
                appearance.Optimize();
            }
        }
    }

    /// <summary>
    /// Makes this inventory match the server's, for a player already in the game: the repair when the game finds
    /// it missed an inventory change. Unlike <see cref="Create"/> (for a freshly spawned player, which would leave the
    /// old equipment in place) it only changes what differs: amounts are set, stacks the server does not have are
    /// removed (a stack listed twice here keeps one) and the ones it has are added. With
    /// <paramref name="matchEquipment"/> equipment the server does not have equipped comes off; without it, what the
    /// game equipped on its own stays on (the inventory feed's quiet repair, see RavenNest.SDK.V2.InventorySync).
    /// Appearance and equipment effects are rebuilt once, at the end, if the equipment changed.
    /// </summary>
    /// <returns>How many stacks were changed, added or removed.</returns>
    public int SyncWithServer(IReadOnlyList<InventoryItem> serverItems, bool matchEquipment = true)
    {
        if (serverItems == null)
        {
            return 0;
        }

        lock (mutex)
        {
            var server = new Dictionary<Guid, InventoryItem>();
            foreach (var s in serverItems)
            {
                if (s != null && s.Amount > 0 && itemManager.Get(s.ItemId) != null)
                {
                    server[s.Id] = s;
                }
            }

            var changes = 0;
            var equipmentChanged = false;
            var seen = new HashSet<Guid>();

            // equipment the server does not have (or, matching equipment, does not have equipped) comes off; it is
            // not put in the backpack here, the backpack is matched to the server below
            foreach (var e in equipped.ToList())
            {
                if (!server.TryGetValue(e.InstanceId, out var s) || (matchEquipment && !s.Equipped) || !seen.Add(e.InstanceId))
                {
                    e.InventoryItem.Equipped = false;
                    equipped.Remove(e);
                    equipment.Unequip(e, false);
                    if (equippedMeleeWeapon == e) equippedMeleeWeapon = null;
                    equipmentChanged = true;
                    changes++;
                }
                else if (e.InventoryItem.Amount != s.Amount)
                {
                    e.InventoryItem.Amount = s.Amount;
                    changes++;
                }
            }

            // backpack stacks: gone (or equipped here, or matching equipment equipped on the server) are removed, the
            // rest take the server's amount
            foreach (var b in backpack.ToList())
            {
                if (!server.TryGetValue(b.InstanceId, out var s) || (matchEquipment && s.Equipped) || !seen.Add(b.InstanceId))
                {
                    backpack.Remove(b);
                    changes++;
                }
                else if (b.InventoryItem.Amount != s.Amount)
                {
                    b.InventoryItem.Amount = s.Amount;
                    changes++;
                }
            }

            // stacks the server has that this inventory does not
            foreach (var s in server.Values)
            {
                if (seen.Contains(s.Id))
                {
                    continue;
                }

                var gameItem = NewServerStack(s);
                if (s.Equipped)
                {
                    equipped.Add(gameItem);
                    if (IsMeleeWeapon(gameItem)) equippedMeleeWeapon = gameItem;
                    equipmentChanged = true;
                }
                else
                {
                    backpack.Add(gameItem);
                }
                changes++;
            }

            if (equipmentChanged)
            {
                EquipmentChanged();
            }

            return changes;
        }
    }

    /// <summary>
    /// Stacks as the server has them now, from its inventory feed: amounts set, empty stacks removed, new ones added.
    /// A stack's equipped state is taken from the server only where <paramref name="followEquipped"/> says the server
    /// changed it, so what the game equipped on its own is left alone until the server says otherwise.
    /// </summary>
    /// <returns>How many stacks changed here.</returns>
    public int ApplyServerStacks(IReadOnlyList<InventoryItem> stacks, IReadOnlyList<bool> followEquipped)
    {
        if (stacks == null || stacks.Count == 0)
        {
            return 0;
        }

        lock (mutex)
        {
            var changes = 0;
            var equipmentChanged = false;
            for (var i = 0; i < stacks.Count; ++i)
            {
                var s = stacks[i];
                var follow = followEquipped != null && i < followEquipped.Count && followEquipped[i];

                // every copy of the stack here (there should be one; a stack the game added twice keeps one)
                GameInventoryItem keep = null;
                var keepEquipped = false;
                foreach (var e in equipped.ToList())
                {
                    if (e.InstanceId != s.Id) continue;
                    if (keep == null) { keep = e; keepEquipped = true; continue; }
                    e.InventoryItem.Equipped = false;
                    equipped.Remove(e);
                    equipment.Unequip(e, false);
                    if (equippedMeleeWeapon == e) equippedMeleeWeapon = null;
                    equipmentChanged = true;
                    changes++;
                }
                foreach (var b in backpack.ToList())
                {
                    if (b.InstanceId != s.Id) continue;
                    if (keep == null) { keep = b; continue; }
                    backpack.Remove(b);
                    changes++;
                }

                // gone, or an item this game does not know
                if (s.Amount <= 0 || itemManager.Get(s.ItemId) == null)
                {
                    if (keep != null)
                    {
                        if (keepEquipped)
                        {
                            equipped.Remove(keep);
                            equipment.Unequip(keep, false);
                            if (equippedMeleeWeapon == keep) equippedMeleeWeapon = null;
                            equipmentChanged = true;
                        }
                        else backpack.Remove(keep);
                        changes++;
                    }
                    continue;
                }

                if (keep == null)
                {
                    keep = NewServerStack(s);
                    if (s.Equipped)
                    {
                        equipped.Add(keep);
                        if (IsMeleeWeapon(keep)) equippedMeleeWeapon = keep;
                        equipmentChanged = true;
                    }
                    else backpack.Add(keep);
                    changes++;
                    continue;
                }

                // another item, an enchantment, gems, a skin or a name: a new instance, so everything read from them is right
                var ii = keep.InventoryItem;
                if (ii.ItemId != s.ItemId || ii.Enchantment != s.Enchantment || ii.Sockets != s.Sockets || ii.TransmogrificationId != s.TransmogrificationId || ii.Name != s.Name)
                {
                    var replacement = NewServerStack(s);
                    replacement.InventoryItem.Equipped = keepEquipped;
                    if (keepEquipped)
                    {
                        equipped[equipped.IndexOf(keep)] = replacement;
                        if (equippedMeleeWeapon == keep) equippedMeleeWeapon = replacement;
                        equipmentChanged = true;
                    }
                    else backpack[backpack.IndexOf(keep)] = replacement;
                    keep = replacement;
                    ii = keep.InventoryItem;
                    changes++;
                }
                else if (ii.Amount != s.Amount || ii.Soulbound != s.Soulbound || ii.Tag != s.Tag || ii.Flags != s.Flags)
                {
                    // a Legendary's tag is its awakening count: its wearer's numbers follow, a new rank is shown
                    if (ii.Tag != s.Tag) LegendaryNews.TagChanged(player, keep, ii.Tag, s.Tag);
                    ii.Amount = s.Amount;
                    ii.Soulbound = s.Soulbound;
                    ii.Tag = s.Tag;
                    ii.Flags = s.Flags;
                    changes++;
                }

                if (follow && s.Equipped != keepEquipped)
                {
                    ii.Equipped = s.Equipped;
                    if (s.Equipped)
                    {
                        backpack.Remove(keep);
                        equipped.Add(keep);
                        if (IsMeleeWeapon(keep)) equippedMeleeWeapon = keep;
                    }
                    else
                    {
                        equipped.Remove(keep);
                        equipment.Unequip(keep, false);
                        if (equippedMeleeWeapon == keep) equippedMeleeWeapon = null;
                        backpack.Add(keep);
                    }
                    equipmentChanged = true;
                    changes++;
                }
            }

            // The server's word on a slot is final. Where it put a piece on (an outfit, "equip best", the website),
            // anything else the game has on in that slot comes off: a piece the game put on by itself that the server
            // did not know of, or the rest of a stack one piece was taken from. Without this both stayed "worn" here.
            if (equipmentChanged)
            {
                for (var i = 0; i < stacks.Count; ++i)
                {
                    var s = stacks[i];
                    if (!s.Equipped || s.Amount <= 0 || followEquipped == null || i >= followEquipped.Count || !followEquipped[i]) continue;
                    GameInventoryItem on = null;
                    foreach (var e in equipped)
                    {
                        if (e.InstanceId == s.Id) { on = e; break; }
                    }
                    if (on == null || on.Item == null) continue;
                    var slot = SlotOf(on);
                    if (slot == ItemSlot.None) continue;
                    foreach (var other in equipped.ToList())
                    {
                        if (other == on || other.Item == null || SlotOf(other) != slot) continue;
                        // (not another piece the server put on in this same update)
                        var alsoOn = false;
                        for (var j = 0; j < stacks.Count; ++j)
                        {
                            if (stacks[j].Id == other.InstanceId && stacks[j].Equipped && stacks[j].Amount > 0) { alsoOn = true; break; }
                        }
                        if (alsoOn) continue;
                        other.InventoryItem.Equipped = false;
                        equipped.Remove(other);
                        equipment.Unequip(other, false);
                        if (equippedMeleeWeapon == other) equippedMeleeWeapon = null;
                        if (!backpack.Contains(other)) backpack.Add(other);
                        changes++;
                    }
                }
            }

            if (equipmentChanged)
            {
                EquipmentChanged();
            }

            return changes;
        }
    }

    /// <summary>
    /// This inventory as a RavenNest.Protocol.InventoryChecksum, to compare with the server's copy (see
    /// RavenNest.SDK.V2.InventorySync).
    /// </summary>
    public ulong Checksum()
    {
        lock (mutex)
        {
            ulong checksum = 0;
            foreach (var x in backpack) checksum += RavenNest.Protocol.InventoryChecksum.Of(x.InstanceId, x.InventoryItem.ItemId, x.InventoryItem.Amount);
            foreach (var x in equipped) checksum += RavenNest.Protocol.InventoryChecksum.Of(x.InstanceId, x.InventoryItem.ItemId, x.InventoryItem.Amount);
            return checksum;
        }
    }

    private GameInventoryItem NewServerStack(InventoryItem s)
    {
        var copy = new InventoryItem
        {
            Id = s.Id,
            ItemId = s.ItemId,
            Amount = s.Amount,
            Equipped = s.Equipped,
            Tag = s.Tag,
            Soulbound = s.Soulbound,
            Enchantment = s.Enchantment,
            Sockets = s.Sockets,
            Name = s.Name,
            TransmogrificationId = s.TransmogrificationId,
            Flags = s.Flags
        };
        return new GameInventoryItem(player, copy, itemManager.Get(s.ItemId), itemManager.Get(s.TransmogrificationId));
    }

    private void EquipmentChanged()
    {
        equipment.EquipAll(equipped);
        player.UpdateEquipmentEffect(equipped);
        player.GameManager.ObservedPlayerDetails.PlayerEquipmentUpdated(player);
    }

    /// <summary>
    /// Scroll counts from the server (!scrolls). Ignored while <see cref="FedByServer"/>: the feed already has the
    /// scroll stacks as they are, and this would swap them for new ones the server does not know.
    /// </summary>
    public void UpdateScrolls(ScrollInfoCollection scrolls)
    {
        if (FedByServer || scrolls == null)
        {
            return;
        }

        lock (mutex)
        {
            var existingScrolls = GetInventoryItemsOfCategory(ItemCategory.Scroll);
            foreach (var scroll in existingScrolls)
            {
                backpack.Remove(scroll);
            }

            foreach (var s in scrolls)
            {
                var scrollItem = itemManager.Get(s.ItemId);
                if (scrollItem != null)
                {
                    AddToBackpack(scrollItem, s.Amount);
                }
            }
        }
    }

    internal long RemoveScroll(RavenNest.Models.ScrollType scroll)
    {
        lock (mutex)
        {
            var scrolls = GetInventoryItemsOfCategory(ItemCategory.Scroll);
            var s = scrolls.FirstOrDefault(x => x.Item.Name.IndexOf(scroll.ToString(), StringComparison.OrdinalIgnoreCase) >= 0);
            if (s != null && FedByServer)
            {
                return s.InventoryItem.Amount; // the server took it (maybe from the stash); the feed says what is left
            }

            if (s != null)
            {
                if (--s.InventoryItem.Amount <= 0)
                {
                    backpack.Remove(s);
                }

                return s.InventoryItem.Amount;
            }
            return 0L;
        }
    }


    public static IReadOnlyList<ItemEnchantment> GetItemEnchantments(InventoryItem item)
    {
        return GetItemEnchantments(item.Enchantment);
    }

    public static IReadOnlyList<ItemEnchantment> GetItemEnchantments(string enchantmentString)
    {
        List<ItemEnchantment> enchantments = null;

        if (enchantmentString == null)
        {
            return enchantments;
        }

        if (!string.IsNullOrEmpty(enchantmentString))
        {
            enchantments = new List<ItemEnchantment>();
            var en = enchantmentString.Split(';');
            foreach (var e in en)
            {
                var data = e.Split(':');
                var key = data[0];
                var value = GetValue(data[1], out var type);

                //var attr = availableAttributes.FirstOrDefault(x => x.Name == key);

                var description = "";

                if (type == AttributeValueType.Percent)
                {
                    //if (attr != null)
                    //{
                    //    description = attr.Description.Replace(attr.MaxValue, value + "%");
                    //}

                    description = "Increases " + key.ToLower() + " by " + value + "%";
                    value = value / 100d;
                }
                else
                {
                    description = "Increases " + key.ToLower() + " by " + value;
                    //if (attr != null)
                    //{
                    //    description = attr.Description.Replace(attr.MaxValue, value.ToString());
                    //}
                }

                enchantments.Add(new ItemEnchantment
                {
                    Name = (key[0] + key.ToLower().Substring(1)),
                    Value = value,
                    ValueType = type,
                    Description = description,
                });
            }
        }
        return enchantments;
    }

    public static double GetValue(string val, out AttributeValueType valueType)
    {
        valueType = AttributeValueType.Number;
        val = val.Replace(',', '.');
        if (string.IsNullOrEmpty(val))
        {
            return 0d;
        }
        else
        {
            if (val.EndsWith("%"))
            {
                if (TryParse(val.Replace("%", ""), out var value))
                {
                    valueType = AttributeValueType.Percent;
                    //return value / 100d;
                    return value;
                }
            }

            TryParse(val, out var number);
            return number;
        }
    }

    private static bool TryParse(string val, out double value)
    {
        if (double.TryParse(val, out value))
            return true;

        if (double.TryParse(val.Replace(',', '.'), out value))
            return true;

        return double.TryParse(val.Replace('.', ','), out value);
    }

    internal GameInventoryItem ApplyEnchantment(InventoryItem enchantedItem)
    {
        lock (mutex)
        {
            var existing = backpack.FirstOrDefault(x => x.InventoryItem.Id == enchantedItem.Id);
            if (existing == null)
            {
                existing = equipped.FirstOrDefault(x => x.InventoryItem.Id == enchantedItem.Id);
            }

            if (existing != null)
            {
                existing.Name = enchantedItem.Name;
                existing.InventoryItem = enchantedItem;
                existing.Enchantments = Inventory.GetItemEnchantments(enchantedItem.Enchantment);
                existing.Soulbound = enchantedItem.Soulbound;
                return existing;
            }

            return null;
        }
    }
    public GameInventoryItem GetInventoryItem(Guid inventoryItemId)
    {
        lock (mutex)
        {
            return GetAllItems().FirstOrDefault(x => x.InventoryItem.Id == inventoryItemId);
        }
    }

    public void UpdateInventoryItem(Guid inventoryItemId, long newAmount)
    {
        lock (mutex)
        {
            var existing = backpack.FirstOrDefault(x => x.InventoryItem.Id == inventoryItemId);
            if (existing == null)
            {
                return;
            }

            if (newAmount > 0)
            {
                existing.InventoryItem.Amount = newAmount;
            }
            else
            {
                backpack.Remove(existing);
            }
        }
    }

    public void RemoveOrSetInventoryItem(RavenNest.Models.InventoryItem item)
    {
        lock (mutex)
        {
            var existing = equipped.FirstOrDefault(x => x.InventoryItem.Id == item.Id);
            if (existing != null)
            {
                Unequip(item.Id, true, false);
                return;
            }

            existing = backpack.FirstOrDefault(x => x.InventoryItem.Id == item.Id);
            if (existing != null)
            {
                existing.InventoryItem.Amount = item.Amount;
                if (item.Amount <= 0)
                {
                    backpack.Remove(existing);
                }
            }
        }
    }

    public GameInventoryItem AddOrSetInventoryItem(RavenNest.Models.InventoryItem item)
    {
        if (item == null) return null;

        lock (mutex)
        {
            // we have a code smell somewhere, somewhere in our code we add an item to a player
            // but we don't properly set the InventoryItem property. Is this on enchant? gift? add? when?
            var existing = backpack.FirstOrDefault(x => x.InventoryItem != null && x.InventoryItem.Id == item.Id);
            if (existing != null)
            {
                existing.InventoryItem.Amount = item.Amount;
                return existing;
            }

            return CreateInstance(item, item.Amount);
        }
    }

    public GameInventoryItem AddToBackpack(RavenNest.Models.InventoryItem item, long amount)
    {
        lock (mutex)
        {
            var existing = backpack.FirstOrDefault(x => x.InventoryItem != null && x.InventoryItem.Id == item.Id);
            if (existing != null)
            {
                if (item.Soulbound || !string.IsNullOrEmpty(item.Enchantment) || item.TransmogrificationId != null)
                {
                    existing.Amount -= amount;
                    return (lastAddedItem = CreateInstance(item, amount));
                }

                existing.InventoryItem.Amount += amount;
                return existing;
            }

            return (lastAddedItem = CreateInstance(item, amount));
        }
    }

    private GameInventoryItem CreateInstance(InventoryItem item, long amount)
    {
        var skin = itemManager.Get(item.TransmogrificationId);
        var instance = new GameInventoryItem(this.player, new InventoryItem
        {
            Amount = amount,
            ItemId = item.ItemId,
            Id = item.Id,
            Tag = item.Tag,
            TransmogrificationId = item.TransmogrificationId,
            Enchantment = item.Enchantment,
            Name = item.Name,
            Flags = item.Flags,
            Soulbound = item.Soulbound,
        }, itemManager.Get(item.ItemId), skin);



        backpack.Add(instance);
        return instance;
    }

    public GameInventoryItem AddToBackpack(RavenNest.Models.CraftItemResult item)
    {
        lock (mutex)
        {
            if (item == null)
            {
                return null;
            }

            var existing = backpack.FirstOrDefault(x => x.InventoryItem != null && x.InventoryItem.Id == item.InventoryItemId);
            if (existing != null && existing.InventoryItem != null)
            {
                existing.InventoryItem.Amount += item.Value;
                return existing;
            }

            var i = itemManager.Get(item.ItemId);
            var instance = new GameInventoryItem(this.player, new InventoryItem
            {
                Amount = item.Value,
                ItemId = item.ItemId,
                Id = item.InventoryItemId,
                Name = i.Name,
                Soulbound = i.Soulbound,
            }, i);

            backpack.Add(instance);
            return instance;
        }
    }
    public GameInventoryItem AddToBackpack(RavenNest.Models.ItemAdd item)
    {
        lock (mutex)
        {
            var existing = backpack.FirstOrDefault(x => x.InventoryItem.Id == item.InventoryItemId);
            if (existing != null)
            {
                existing.InventoryItem.Amount += (long)item.Amount;
                return existing;
            }

            var skin = itemManager.Get(item.TransmogrificationId);
            var instance = new GameInventoryItem(this.player, new InventoryItem
            {
                Amount = item.Amount,
                ItemId = item.ItemId,
                Id = item.InventoryItemId,
                Tag = item.Tag,
                TransmogrificationId = item.TransmogrificationId,
                Enchantment = item.Enchantment,
                Name = item.Name,
                Flags = item.Flags,
                Soulbound = item.Soulbound,
            }, itemManager.Get(item.ItemId), skin);

            backpack.Add(instance);
            return instance;
        }
    }

    public void AddToBackpack(GameInventoryItem item, double amount = 1)
    {
        if (item == null)
        {
            return;
        }

        lock (mutex)
        {
            var existing = backpack.FirstOrDefault(x => x.InventoryItem.Id == item.InventoryItem.Id);
            if (existing != null)
            {
                existing.InventoryItem.Amount += (long)amount;
            }
            else
            {
                var ii = item.InventoryItem;

                var skin = itemManager.Get(item.TransmogrificationId);
                var instance = new GameInventoryItem(this.player, new InventoryItem
                {
                    Amount = (long)amount,
                    ItemId = item.Item.Id,
                    Id = ii.Id,
                    Tag = ii.Tag,
                    TransmogrificationId = ii.TransmogrificationId,
                    Enchantment = ii.Enchantment,
                    Name = ii.Name,
                    Flags = ii.Flags,
                    Soulbound = ii.Soulbound,
                }, item.Item, skin);

                backpack.Add(instance);
            }
        }
    }

    public GameInventoryItem LastAddedItem => lastAddedItem;

    public GameInventoryItem AddToBackpack(Guid inventoryItemId, RavenNest.Models.Item item, double amount = 1)
    {
        lock (mutex)
        {
            var existing = backpack.FirstOrDefault(x => x.InventoryItem.Id == inventoryItemId);
            if (existing != null)
            {
                existing.Amount += (long)amount;
                lastAddedItem = existing;
                return existing;
            }

            var result = new GameInventoryItem(this.player, new InventoryItem
            {
                Id = inventoryItemId,
                Amount = (long)amount,
                ItemId = item.Id,
            }, item);

            backpack.Add(result);

            lastAddedItem = result;

            return result;
        }
    }

    public GameInventoryItem AddToBackpack(RavenNest.Models.Item item, double amount = 1)
    {
        if (item == null)
        {
            return null;
        }

        lock (mutex)
        {
            GameInventoryItem result = null;
            var existing = backpack.FirstOrDefault(x => x.Item.Id == item.Id && (x.Enchantments == null || x.Enchantments.Count == 0));
            if (existing != null)
            {
                existing.Amount += (long)amount;
                result = existing;
            }
            else
            {
                result = new GameInventoryItem(this.player, new InventoryItem
                {
                    Id = Guid.NewGuid(),
                    Amount = (long)amount,
                    ItemId = item.Id,
                }, item);
                backpack.Add(result);
            }
            lastAddedItem = result;
            return result;
        }
    }

    internal void AddStreamerTokens(int amount)
    {
        var token = itemManager.GetStreamerToken();
        if (token != null)
        {
            AddToBackpack(token, amount);
        }
    }

    internal void RemoveStreamerTokens(int result)
    {
        var token = GetInventoryItemsOfCategory(ItemCategory.StreamerToken).FirstOrDefault();
        if (token != null)
        {
            Remove(token, result);
        }
    }

    public void EquipAll()
    {
        equipment.EquipAll(equipped);
        this.player.GameManager.ObservedPlayerDetails.PlayerEquipmentUpdated(this.player);
    }

    public void Unequip(Guid instanceId, bool rebuildMeshIfNecessary = false, bool addToBackpack = true)
    {
        lock (mutex)
        {
            var targetItem = this.equipped.FirstOrDefault(x => x.InventoryItem.Id == instanceId);
            if (targetItem != null)
            {
                targetItem.InventoryItem.Equipped = false;
                if (addToBackpack) AddToBackpack(targetItem);
                equipped.Remove(targetItem);
                equipment.Unequip(targetItem, rebuildMeshIfNecessary);

                this.player.GameManager.ObservedPlayerDetails.PlayerEquipmentUpdated(this.player);
            }
        }
    }

    public void Unequip(GameInventoryItem item, bool rebuildMeshIfNecessary = false)
    {
        Unequip(item.InstanceId, rebuildMeshIfNecessary);
    }

    public void Unequip(ItemCategory category, ItemType type, bool rebuildMesh = false)
    {
        lock (mutex)
        {
            var equip = GetEquipmentOfType(category, type);
            if (equip != null)
            {
                equip.InventoryItem.Equipped = false;
                AddToBackpack(equip);
                equipped.Remove(equip);
                equipment.Unequip(equip, rebuildMesh);

                this.player.GameManager.ObservedPlayerDetails.PlayerEquipmentUpdated(this.player);
            }
        }
    }

    public bool Equip(ItemController i, bool updateAppearance = true)
    {
        //var item = itemManager.Get(i.Id);
        //return Equip(item, updateAppearance);
        return Equip(i.Definition, updateAppearance);
    }

    public bool EquipByItemId(Guid itemId, bool updateAppearance = true)
    {
        var item = this.GetInventoryItemsByItemId(itemId).FirstOrDefault();
        return Equip(item, updateAppearance);
    }

    public void Equip(Guid instanceId, bool updateAppearance = true)
    {
        lock (mutex)
        {
            var targetItem = this.backpack.FirstOrDefault(x => x.InventoryItem.Id == instanceId);
            if (targetItem != null)
            {
                Equip(targetItem, updateAppearance);
            }
        }
    }

    public bool Equip(GameInventoryItem item, bool updateAppearance = true, bool updateEquipmentEffect = true)
    {
        if (item == null || !player || player == null || !player.transform || player.transform == null || !CanEquipItem(item))
            return false;

        if (!item.CanBeEquipped())
            return false;

        player.transform.localScale = Vector3.one;

        lock (mutex)
        {

            // a weapon of both hands takes the off-hand weapon off (dual wielding), the spear too
            if (InventoryItemFlags.IsTwoHanded(item.Item.Type))
            {
                var offHand = GetOffHandWeapon();
                if (offHand != null)
                {
                    offHand.InventoryItem.Equipped = false;
                    offHand.InventoryItem.Flags &= ~InventoryItemFlags.OffHand;
                    AddToBackpack(offHand);
                    equipped.Remove(offHand);
                    equipment.Unequip(offHand);
                }
            }

            // a shield goes in the off-hand: a weapon of both hands takes it off, the spear too
            if (InventoryItemFlags.IsTwoHanded(item.Item.Type))
            {
                var shield = GetEquipmentOfType(ItemCategory.Armor, ItemType.Shield);
                if (shield != null)
                {
                    shield.InventoryItem.Equipped = false;
                    AddToBackpack(shield);
                    equipped.Remove(shield);
                    equipment.Unequip(shield);
                }
            }

            if (IsMeleeWeapon(item))
            {
                this.equippedMeleeWeapon = item;
            }


            var equip = GetEquipmentOfType(item.Item.Category, item.Item.Type);
            if (equip != null)
            {
                // the look on the piece coming off goes to the new one, as the server does (PlayerInventory.MoveLook)
                MoveLook(equip, item);
                equip.InventoryItem.Equipped = false;
                AddToBackpack(equip);
                equipped.Remove(equip);
                equipment.Unequip(equip);
            }

            item.InventoryItem.Equipped = true;
            equipped.Add(item);

            if (item.Amount == 1)
            {
                backpack.Remove(item);
            }
            else
            {
                RemoveByItemId(item.Item.Id, 1);
            }

            // a head piece that is a model of its own (the Dark Fortress helmets) changes what of the head shows, so the
            // character is dressed again from nothing, as for armor made of parts
            var newItemIsGeneric = !string.IsNullOrEmpty(item.Item.GenericPrefab) && !SyntyPlayerAppearance.IsModelHeadPiece(item.Item);
            var oldItemWasGeneric = equip != null && !string.IsNullOrEmpty(equip.Item.GenericPrefab) && !SyntyPlayerAppearance.IsModelHeadPiece(equip.Item);

            if (updateAppearance && (!newItemIsGeneric || (equip != null && !oldItemWasGeneric)))
            {
                equipment.EquipAll(equipped);
            }
            else
            {
                equipment.Equip(item, false);
            }

            if (updateEquipmentEffect)
            {
                player.UpdateEquipmentEffect(equipped);
            }

            player.transform.localScale = player.TempScale;

            this.player.GameManager.ObservedPlayerDetails.PlayerEquipmentUpdated(this.player);
            return true;
        }
    }

    public void UpdateEquipmentEffect()
    {
        player.UpdateEquipmentEffect(equipped);
    }

    /// <summary>
    ///     A look follows its slot (RavenNest.Models.Transmog.Follows, docs/event-cosmetics-and-pets-design.md): the look
    ///     on the piece coming off goes to the piece going on when that one has none and the look fits it. The server does
    ///     the same in PlayerInventory.EquipItem, so the two agree; its item sync, when it comes, says the same.
    /// </summary>
    private bool MoveLook(GameInventoryItem from, GameInventoryItem to)
    {
        if (from == null || to == null || from == to || from.InventoryItem == null || to.InventoryItem == null) return false;
        var lookId = from.InventoryItem.TransmogrificationId ?? from.TransmogrificationId;
        if (lookId == null) return false;
        var look = from.SkinItem ?? (itemManager ? itemManager.Get(lookId.Value) : null);
        if (look == null || to.Item == null) return false;
        var hasLook = (to.InventoryItem.TransmogrificationId ?? to.TransmogrificationId) != null;
        if (!Transmog.Follows(look, to.Item, hasLook)) return false;

        to.InventoryItem.TransmogrificationId = lookId;
        to.TransmogrificationId = lookId;
        to.SkinItem = look;
        from.InventoryItem.TransmogrificationId = null;
        from.TransmogrificationId = null;
        from.SkinItem = null;
        LastMovedLook = (to, look);
        return true;
    }

    /// <summary>The last look that followed its slot, for "!equip"'s reply (Your new ... kept the ... look).</summary>
    public (GameInventoryItem Piece, Item Look) LastMovedLook { get; set; }

    /// <summary>
    ///     What a look goes on: the worn piece it fits (the chest piece for a Santa Coat, the one-handed sword in the main
    ///     hand for a Candy Cane, the bow for a Holly Bow); null when nothing worn takes it.
    /// </summary>
    public GameInventoryItem GetWornForLook(Item look)
    {
        if (look == null) return null;
        lock (mutex)
        {
            GameInventoryItem offHand = null;
            foreach (var e in equipped)
            {
                if (e?.Item == null || !Transmog.CanSkin(look, e.Item)) continue;
                if (IsOffHand(e)) { offHand ??= e; continue; }
                return e;
            }
            return offHand;
        }
    }

    /// <summary>The worn pieces of a slot as players say it ("chest", "weapon": the sword, the bow and the staff are all worn at once).</summary>
    public List<GameInventoryItem> GetWornInSlot(LookSlot slot)
    {
        var result = new List<GameInventoryItem>();
        lock (mutex)
        {
            foreach (var e in equipped)
            {
                if (e?.Item == null || !Transmog.CanTakeLook(e.Item.Category, e.Item.Type)) continue;
                var s = Transmog.SlotOf(e.Item.Type);
                if (s == LookSlot.Weapon && IsOffHand(e)) s = LookSlot.OffHand;
                if (s == slot) result.Add(e);
            }
        }
        return result;
    }

    public GameInventoryItem GetEquipmentOfCategory(ItemCategory itemCategory)
    {
        lock (mutex)
        {
            // always default to melee weapon when no type is used.
            if (itemCategory == ItemCategory.Weapon)
            {
                for (var i = 0; i < equipped.Count; ++i)
                {
                    var item = equipped[i];
                    if (IsMeleeWeapon(item)) return item;
                }
                return null;
            }

            for (var i = 0; i < equipped.Count; ++i)
            {
                var item = equipped[i];
                if (item.Item.Category == itemCategory) return item;
            }
            return null;
        }
    }

    public IReadOnlyList<GameInventoryItem> GetEquipmentsOfCategory(ItemCategory itemCategory)
    {
        lock (mutex)
        {
            return equipped.AsList(x => x.Item.Category == itemCategory);
        }
    }

    public IReadOnlyList<GameInventoryItem> GetInventoryItemsOfType(ItemCategory itemCategory, RavenNest.Models.ItemType type)
    {
        lock (mutex)
            return backpack.AsList(x => x.Item.Category == itemCategory && x.Item.Type == type);
    }

    public IReadOnlyList<GameInventoryItem> GetInventoryItemsOfCategory(ItemCategory itemCategory)
    {
        lock (mutex)
            return backpack.AsList(x => x.Item.Category == itemCategory);
    }

    public IReadOnlyList<GameInventoryItem> GetAllItems()
    {
        lock (mutex)
            return backpack.Concat(equipped);
    }

    public GameInventoryItem GetEquipped(Guid inventoryItemId)
    {
        lock (mutex)
        {
            return equipped.FirstOrDefault(x => x.InventoryItem.Id == inventoryItemId);
        }
    }

    public List<GameInventoryItem> GetBackpackItems() { lock (mutex) return backpack; }
    public List<GameInventoryItem> GetEquippedItems() { lock (mutex) return equipped; }

    internal IReadOnlyList<InventoryItem> GetInventoryItems()
    {
        lock (mutex)
        {
            var i = new List<InventoryItem>();
            foreach (var eq in equipped)
            {
                i.Add(new InventoryItem
                {
                    Amount = 1,
                    Equipped = true,
                    Id = eq.InventoryItem.Id,
                    ItemId = eq.Item.Id,
                    Soulbound = eq.Item.Soulbound,
                    Enchantment = eq.InventoryItem.Enchantment,
                    Flags = eq.InventoryItem.Flags,
                });
            }
            foreach (var eq in backpack)
            {
                i.Add(new InventoryItem
                {
                    Amount = (long)eq.InventoryItem.Amount,
                    Equipped = false,
                    Id = eq.InventoryItem.Id,
                    ItemId = eq.Item.Id,
                    Soulbound = eq.Item.Soulbound,
                    Enchantment = eq.InventoryItem.Enchantment,
                    Flags = eq.InventoryItem.Flags,

                });
            }
            return i;
        }
    }
    internal IReadOnlyList<GameInventoryItem> GetInventoryItemsByItemId(Guid itemId)
    {
        lock (mutex)
        {
            return backpack.AsList(x => x.Item.Id == itemId);
        }
    }

    public bool IsEquipped(GameInventoryItem item)
    {
        lock (mutex)
        {
            return equipped.Any(x => x.InstanceId == item.InstanceId);
        }
    }

    public GameInventoryItem GetEquippedItem(Guid itemId)
    {
        lock (mutex)
        {
            return equipped.FirstOrDefault(x => x.Item.Id == itemId);
        }
    }

    public GameInventoryItem GetEquipmentOfType(RavenNest.Models.ItemType type)
    {
        lock (mutex)
        {
            return equipped.FirstOrDefault(x => x.Item.Type == type);
        }
    }

    public ItemSlot GetEquipmentSlot(GameInventoryItem item)
    {
        return SlotOf(item);
    }

    /// <summary>
    /// A one-handed melee weapon held in the off-hand (dual wielding, docs/dual-wield-design.md): the server marks the
    /// stack (<see cref="InventoryItemFlags.OffHand"/>) and it takes the shield's slot.
    /// </summary>
    public static bool IsOffHand(GameInventoryItem item)
    {
        return item != null && item.InventoryItem != null && item.Item != null &&
            InventoryItemFlags.IsOffHand(item.InventoryItem.Flags) && InventoryItemFlags.CanBeOffHand(item.Item.Type);
    }

    /// <summary>A worn stack's slot: its type's, or the shield's for a weapon held in the off-hand.</summary>
    public static ItemSlot SlotOf(GameInventoryItem item)
    {
        if (item == null || item.Item == null) return ItemSlot.None;
        return IsOffHand(item) ? ItemSlot.Shield : GetEquipmentSlot(item.Item.Type);
    }

    /// <summary>The melee weapon held is one of both hands (no shield with it).</summary>
    public bool HoldsTwoHanded()
    {
        var main = GetMeleeWeapon();
        return main != null && main.Item != null && InventoryItemFlags.IsTwoHanded(main.Item.Type);
    }

    /// <summary>The weapon held in the off-hand, when dual wielding.</summary>
    public GameInventoryItem GetOffHandWeapon()
    {
        lock (mutex)
        {
            for (var i = 0; i < equipped.Count; ++i)
            {
                if (IsOffHand(equipped[i])) return equipped[i];
            }
            return null;
        }
    }

    public static ItemSlot GetEquipmentSlot(ItemType type)
    {
        switch (type)
        {
            case ItemType.Amulet: return ItemSlot.Amulet;
            case ItemType.Ring: return ItemSlot.Ring;
            case ItemType.Shield: return ItemSlot.Shield;
            case ItemType.Hat: return ItemSlot.Head;
            case ItemType.Mask: return ItemSlot.Head;
            case ItemType.Helmet: return ItemSlot.Head;
            case ItemType.HeadCovering: return ItemSlot.Head;
            case ItemType.Chest: return ItemSlot.Chest;
            case ItemType.Gloves: return ItemSlot.Gloves;
            case ItemType.Leggings: return ItemSlot.Leggings;
            case ItemType.Boots: return ItemSlot.Boots;
            case ItemType.Pet: return ItemSlot.Pet;
            case ItemType.OneHandedAxe: return ItemSlot.MeleeWeapon;
            case ItemType.TwoHandedAxe: return ItemSlot.MeleeWeapon;
            case ItemType.TwoHandedSpear: return ItemSlot.MeleeWeapon;
            case ItemType.OneHandedSword: return ItemSlot.MeleeWeapon;
            case ItemType.TwoHandedSword: return ItemSlot.MeleeWeapon;
            case ItemType.TwoHandedStaff: return ItemSlot.MagicWeapon;
            case ItemType.TwoHandedBow: return ItemSlot.RangedWeapon;
            case BoatItems.Type: return ItemSlot.Boat;
        }

        return ItemSlot.None;
    }

    public GameInventoryItem GetEquipmentBySlot(ItemSlot slot)
    {
        lock (mutex)
        {
            return equipped.FirstOrDefault(x => SlotOf(x) == slot);
        }
    }

    public GameInventoryItem GetEquipmentBySlot(RavenNest.Models.ItemType type)
    {
        lock (mutex)
        {
            var slot = GetEquipmentSlot(type);
            return equipped.FirstOrDefault(x => SlotOf(x) == slot);
        }
    }

    public GameInventoryItem GetEquipmentOfType(ItemCategory itemCategory, RavenNest.Models.ItemType type)
    {
        lock (mutex)
        {
            if (itemCategory == ItemCategory.Weapon && IsMeleeWeapon(type))
            {
                return equipped.FirstOrDefault(IsMeleeWeapon);
            }

            var exact = equipped.FirstOrDefault(x => x.Item.Category == itemCategory && x.Item.Type == type);
            if (exact != null)
                return exact;

            // maybe its a type mismatch but same slot, example Helmet and Hat
            var slot = GetEquipmentSlot(type);
            return equipped.FirstOrDefault(x => SlotOf(x) == slot);
        }
    }

    public GameInventoryItem GetMeleeWeapon()
    {
        lock (mutex)
        {
            if (equippedMeleeWeapon == null)
            {
                equippedMeleeWeapon = equipped.FirstOrDefault(IsMeleeWeapon);
            }

            return equippedMeleeWeapon;
        }
    }

    public void UnequipArmor()
    {
        Unequip(ItemCategory.Amulet);
        Unequip(ItemCategory.Armor);

        // rebuilding the appearance drops the old combined mesh, armour and all
        equipment.UpdateAppearance();

        UpdateEquipmentEffect();
    }


    internal void UnequipAll()
    {
        lock (mutex)
        {
            try
            {
                var equipments = this.equipped.ToList();
                for (int i = 0; i < equipments.Count; i++)
                {
                    Unequip(equipments[i]);
                }
            }
            catch { }
        }
        equipment.UpdateAppearance();
        UpdateEquipmentEffect();
    }

    private void Unequip(ItemCategory category)
    {
        var equippedItems = GetEquipmentsOfCategory(category);
        foreach (var eq in equippedItems)
        {
            Unequip(eq);
        }
    }

    /// <summary>The fitting line chosen for a whole "equip best", while it runs (GearScore.OneLine); null otherwise.</summary>
    private int? outfitFits;

    /// <summary>
    ///     Daggers are preferred for a whole "equip best", while it runs (RavenNest.Combat.Daggers.Prefers: the Rogue
    ///     line worn before anything moved, or asked for); the server's rule too.
    /// </summary>
    private bool prefersDaggers;

    /// <summary>How many pieces of the Rogue line are worn (docs/daggers-design.md: from three, daggers are preferred).</summary>
    private int RoguePiecesWorn()
    {
        var count = 0;
        lock (mutex)
        {
            for (var i = 0; i < equipped.Count; ++i)
            {
                if (equipped[i]?.Item != null && ItemLines.IsOf(ItemLine.Rogue, equipped[i].Item.Material)) count++;
            }
        }
        return count;
    }

    /// <summary>
    ///     A weapon's worth for "equip best": a dagger counts as the sword of its metal, a little under it, or over it
    ///     for those who prefer daggers (RavenNest.Combat.Daggers.Score, the server's rule too).
    /// </summary>
    private int WeaponValue(GameInventoryItem item, int value)
    {
        if (item?.Item == null || !RavenNest.Combat.Daggers.IsDagger(item.Item.Id)) return value;
        return RavenNest.Combat.Daggers.Score(item.Item.Id, value, item.Item.WeaponPower, prefersDaggers);
    }

    /// <summary>
    ///     The lines that fit what the player trains, narrowed to one for a whole outfit when several fit: the line
    ///     whose pieces, worn or in the bag and wearable, are worth the most together (GearScore.OneLine, the server's
    ///     rule too). Without it the slots were filled from whichever line scored a point more each, and a healer
    ///     came out in a paladin's helm over a monk's wrap.
    /// </summary>
    /// <param name="arriving">An item that is not in the bag yet (one that was just found), counted too.</param>
    public int OutfitFits(GameInventoryItem arriving = null)
    {
        // an outfit that was asked for ("!equip tank") counts in place of what is trained, until "!equip all"
        var outfit = AskedOutfit;
        var fits = outfit != null ? outfit.Fits : ItemLines.Fits(player.ActiveSkill);
        if (ItemLines.In(fits).Length < 2) return fits;
        var materials = new List<ItemMaterial>();
        var classics = new List<int>();
        var slots = new List<int>();
        var worn = new List<bool>();
        void Count(GameInventoryItem item, bool isWorn)
        {
            if (item == null || item.Item == null || !ItemLines.IsClassGear(item.Item.Material)) return;
            if (!isWorn && !CanEquipItem(item)) return;
            materials.Add(item.Item.Material);
            classics.Add(GetItemValue(item));
            slots.Add((int)SlotOf(item));
            worn.Add(isWorn);
        }
        lock (mutex)
        {
            for (var i = 0; i < equipped.Count; ++i) Count(equipped[i], true);
            for (var i = 0; i < backpack.Count; ++i) Count(backpack[i], false);
        }
        Count(arriving, false);
        return GearScore.OneLine(fits, outfit != null ? outfit.Line : ItemLine.Plate, materials.ToArray(), classics.ToArray(), slots.ToArray(), worn.ToArray());
    }

    /// <summary>
    ///     The outfit the player asked for with "!equip tank" or "!equip rogue" (a role or a class gear line,
    ///     RavenNest.Models.GearOutfit); null when the gear follows what is trained. While it is set, "equip best" and
    ///     every piece that arrives (PlayerController.EquipIfBetter) are ranked for it, and a worn piece of the outfit
    ///     is only replaced by another one of it: a found piece of the trained skill's line, or plate that ranks
    ///     higher, does not take the outfit apart again. "!equip all" clears it. Kept by the game for as long as the
    ///     player is in it: the server does not know it (it only equips when asked).
    /// </summary>
    public GearOutfit AskedOutfit { get; set; }

    public void EquipBestItems()
    {
        EquipBest();
        // outfits per skill: nothing replaces a pinned piece, so those of the outfit that is on go back on
        if (player) player.Outfits.WearPinned();
    }

    private void EquipBest()
    {
        var outfit = AskedOutfit;
        // what is worn before anything moves: between equal pieces of the outfit's line that one stays
        var wornBefore = outfit != null ? WornItemIds() : null;

        // one line for the whole outfit, decided before the first slot so it cannot change half way
        var fits = OutfitFits();
        outfitFits = fits;
        prefersDaggers = RavenNest.Combat.Daggers.Prefers(RoguePiecesWorn(), outfit != null && outfit.Line == ItemLine.Rogue);
        try
        {
            EquipBestItemsOfEachKind();
        }
        finally
        {
            outfitFits = null;
            prefersDaggers = false;
        }

        // an outfit that was asked for is worn whatever other armor is worth: "equip best" alone leaves plate on
        // that ranks higher (someone at Ranged 797 in Elder Atlarus plate who asks for ranger gear gets it)
        if (outfit == null) return;
        if (outfit.OnlyLine) EquipLine(outfit.Line, wornBefore);
        else
        {
            var lines = ItemLines.In(fits);
            if (lines.Length == 1) EquipLine(lines[0], wornBefore);
        }
    }

    /// <summary>
    ///     Dresses the player for a role or in a class gear line, whatever they train ("!equip tank", "!equip rogue"),
    ///     and keeps that as their <see cref="AskedOutfit"/>. A role is "equip best" as if its skill were trained, with
    ///     the class gear of that skill worn whatever other armor is worth. A line by name is the best piece of that
    ///     line in each armor slot and nothing else.
    /// </summary>
    /// <returns>False when a line was asked for by name and the player has nothing of it to wear: nothing changed.</returns>
    public bool EquipOutfit(GearOutfit outfit)
    {
        if (outfit == null) return false;
        if (outfit.OnlyLine)
        {
            if (!EquipLine(outfit.Line, null)) return false;
            AskedOutfit = outfit;
            if (player) player.Outfits.WearPinned();
            return true;
        }

        AskedOutfit = outfit;
        EquipBestItems();
        return true;
    }

    private HashSet<Guid> WornItemIds()
    {
        var ids = new HashSet<Guid>();
        lock (mutex)
        {
            for (var i = 0; i < equipped.Count; ++i)
            {
                if (equipped[i] != null && equipped[i].Item != null) ids.Add(equipped[i].Item.Id);
            }
        }
        return ids;
    }

    private static readonly ItemSlot[] armorSlots = { ItemSlot.Head, ItemSlot.Chest, ItemSlot.Gloves, ItemSlot.Leggings, ItemSlot.Boots };

    /// <summary>Head, chest, gloves, leggings and boots: the slots class gear has pieces for.</summary>
    public static bool IsArmorSlot(ItemSlot slot) => Array.IndexOf(armorSlots, slot) >= 0;

    // armor of a line: class gear of that line, or for plate any armor that is not class gear
    // (hats and masks that are not class gear are looks, as for "equip best")
    private static bool IsPieceOfLine(GameInventoryItem item, ItemLine line)
    {
        if (item == null || item.Item == null || item.Item.Category != ItemCategory.Armor) return false;
        if (!ItemLines.IsOf(line, item.Item.Material)) return false;
        return ItemLines.IsClassGear(item.Item.Material) || (item.Item.Type != ItemType.Hat && item.Item.Type != ItemType.Mask);
    }

    /// <summary>
    ///     The best piece of one line in each armor slot, among what is worn and what the player could wear, even when
    ///     other armor is worth more (GearScore.PickOfLine, the server's rule too). Slots the line has nothing for
    ///     stay as they are, and so does everything that is not armor.
    /// </summary>
    /// <param name="wornBefore">The items that count as worn for the pick, when "equip best" has already moved
    /// things (the server takes everything off first, and both sides must pick the same of two equal pieces);
    /// null for what is equipped now.</param>
    /// <returns>Whether any piece of the line is worn afterwards.</returns>
    private bool EquipLine(ItemLine line, HashSet<Guid> wornBefore)
    {
        var any = false;
        var changed = false;
        lock (mutex)
        {
            foreach (var slot in armorSlots)
            {
                var pieces = new List<GameInventoryItem>();
                var values = new List<int>();
                var names = new List<string>();
                var worn = new List<bool>();
                void Count(GameInventoryItem item, bool isWorn)
                {
                    pieces.Add(item);
                    values.Add(GetItemValue(item));
                    names.Add(item.Item.Name);
                    worn.Add(isWorn);
                }
                var equippedItem = GetEquipmentBySlot(slot);
                if (IsPieceOfLine(equippedItem, line)) Count(equippedItem, wornBefore == null || wornBefore.Contains(equippedItem.Item.Id));
                for (var i = 0; i < backpack.Count; ++i)
                {
                    var item = backpack[i];
                    if (item == null || item.Item == null || GetEquipmentSlot(item.Item.Type) != slot) continue;
                    if (!IsPieceOfLine(item, line) || !CanEquipItem(item) || !item.CanBeEquipped()) continue;
                    Count(item, wornBefore != null && wornBefore.Contains(item.Item.Id));
                }

                var pick = GearScore.PickOfLine(values.ToArray(), worn.ToArray(), names.ToArray());
                if (pick < 0) continue;
                if (pieces[pick] == equippedItem) any = true;
                else if (Equip(pieces[pick], false, false))
                {
                    any = true;
                    changed = true;
                }
            }

            if (changed)
            {
                player.UpdateEquipmentEffect(equipped);
                equipment.EquipAll(equipped);
            }
        }
        return any;
    }

    private void EquipBestItemsOfEachKind()
    {
        EquipBestItem(ItemCategory.Amulet);
        EquipBestItem(ItemCategory.Ring);
        EquipBestItem(ItemCategory.Weapon, ItemType.TwoHandedStaff);
        EquipBestItem(ItemCategory.Weapon, ItemType.TwoHandedBow);
        EquipBestItem(ItemCategory.Armor, ItemType.Helmet);

        // TODO: Equip best suitable out of the Masks, Hat, HeadCoverings and Helmets

        EquipBestItem(ItemCategory.Armor, ItemType.Leggings);
        EquipBestItem(ItemCategory.Armor, ItemType.Gloves);
        EquipBestItem(ItemCategory.Armor, ItemType.LeftShoulder);
        EquipBestItem(ItemCategory.Armor, ItemType.RightShoulder);
        EquipBestItem(ItemCategory.Armor, ItemType.Boots);
        EquipBestItem(ItemCategory.Armor, ItemType.Chest);
        EquipBestItem(ItemCategory.Armor, ItemType.Shield);

        EquipBestItem(ItemCategory.Weapon);

        player.UpdateEquipmentEffect(equipped);

        equipment.EquipAll(equipped);
    }


    private void EquipBestItem(ItemCategory category, ItemType? type = null)
    {
        ItemSlot slot = ItemSlot.None;
        if (type != null)
        {
            slot = GetEquipmentSlot(type.Value);
        }

        var equippedItem = type != null && slot != ItemSlot.None
            ? GetEquipmentBySlot(slot)
            : GetEquipmentOfCategory(category);

        // class gear is ranked by what the player trains; training nothing that names a line keeps the line worn here
        // (several lines can fit one skill: a set of lines)
        var fits = GearScore.KeepWorn(outfitFits ?? OutfitFits(), equippedItem != null ? equippedItem.Item.Material : ItemMaterial.None);

        // what a candidate has to beat: what is worn, then the best found so far (nothing worn is worth nothing)
        var bestMaterial = equippedItem != null ? equippedItem.Item.Material : ItemMaterial.None;
        var bestValue = equippedItem != null
            ? equippedItem.GetTotalStats()
            : 0;
        // daggers count as their swords, a little under or over (docs/daggers-design.md)
        var weapons = category == ItemCategory.Weapon;
        if (weapons && equippedItem != null) bestValue = WeaponValue(equippedItem, bestValue);

        // a weapon held in the off-hand is the dual wielder's pick, never swapped for a shield here; and no shield
        // goes on with a weapon of both hands
        if (IsOffHand(equippedItem)) return;
        if (slot == ItemSlot.Shield && HoldsTwoHanded()) return;

        if ((category == ItemCategory.Pet && equippedItem != null) ||
            (player.IsDiaperModeEnabled &&
            category != ItemCategory.Weapon &&
            category != ItemCategory.Pet &&
            category != ItemCategory.Ring))
        {
            return;
        }

        var dualWielding = category == ItemCategory.Weapon && GetOffHandWeapon() != null;
        lock (mutex)
        {
            GameInventoryItem bestItem = null;

            for (var i = 0; i < backpack.Count; ++i)
            {
                var item = backpack[i];

                // hats and masks are looks, except class gear's (a Wizard Hat is the mage's head piece)
                if (item.Item.Category == ItemCategory.Skin || item.Item.Category == ItemCategory.Cosmetic ||
                    ((item.Item.Type == ItemType.Hat || item.Item.Type == ItemType.Mask) && !ItemLines.IsClassGear(item.Item.Material)))
                {
                    continue;
                }

                var eqSlot = GetEquipmentSlot(item.Item.Type);
                if (eqSlot == slot || item.Item.Category == category && (type == null || item.Item.Type == type))
                {
                    // a dual wielder keeps a weapon in each hand: no weapon of both hands for the main hand
                    if (dualWielding && InventoryItemFlags.IsTwoHanded(item.Item.Type)) continue;

                    var itemValue = GetItemValue(item);
                    if (weapons) itemValue = WeaponValue(item, itemValue);

                    var canEquip = CanEquipItem(item);

                    //if (equippedItem != null && equippedItem.Item.Name == item.Item.Name)
                    //    continue;

                    // the higher gear score wins; between two fitting class lines of one tier the first one stays
                    if (canEquip && GearScore.Beats(item.Item.Material, itemValue, bestMaterial, bestValue, fits))
                    {
                        bestMaterial = item.Item.Material;
                        bestValue = itemValue;
                        bestItem = item;
                    }
                    // equal weapons go by name, then by id, as on the server (what is worn stays between equals)
                    else if (weapons && canEquip && bestItem != null && itemValue == bestValue && item.Item.Material == bestMaterial
                        && (string.CompareOrdinal(item.Item.Name, bestItem.Item.Name) < 0
                            || (string.CompareOrdinal(item.Item.Name, bestItem.Item.Name) == 0 && item.Item.Id.CompareTo(bestItem.Item.Id) < 0)))
                    {
                        bestItem = item;
                    }
                }
            }

            if (bestItem != null)
            {
                Equip(bestItem, false, false);
            }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private GameInventoryItem FromBackpack(Guid itemId)
    {
        var s = backpack.Count;
        for (var i = 0; i < s; ++i)
        {
            var tmp = backpack[i];
            // no enchantments is a null list as often as an empty one (an item whose enchantment string is null)
            if ((tmp.Enchantments == null || tmp.Enchantments.Count == 0) && tmp.ItemId == itemId)
            {
                return tmp;
            }
        }
        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private GameInventoryItem FromEquipped(Guid itemId)
    {
        var s = equipped.Count;
        for (var i = 0; i < s; ++i)
        {
            var tmp = equipped[i];
            // no enchantments is a null list as often as an empty one (an item whose enchantment string is null)
            if ((tmp.Enchantments == null || tmp.Enchantments.Count == 0) && tmp.ItemId == itemId)
            {
                return tmp;
            }
        }
        return null;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool CanEquipItem(Item item)
    {
        return player.IsGameAdmin ||
                player.Stats.Defense.Level >= item.RequiredDefenseLevel &&
                player.Stats.Attack.Level >= item.RequiredAttackLevel &&
                player.Stats.Ranged.Level >= item.RequiredRangedLevel &&
                (player.Stats.Magic.Level >= item.RequiredMagicLevel || player.Stats.Healing.Level >= item.RequiredMagicLevel) &&
                player.Stats.Slayer.Level >= item.RequiredSlayerLevel &&
                player.Stats.Taming.Level >= RavenNest.Models.ItemLines.TamingLevelFor(item.Material, item.Level); // the Beastmaster line
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool CanEquipItem(GameInventoryItem item)
    {
        return CanEquipItem(item.Item);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetItemValue(GameInventoryItem item)
    {
        if (item.Enchantments == null || item.Enchantments.Count == 0)
        {
            item.Item.GetTotalStats();
        }

        return item.GetItemStats().Sum(x => (int)x);
    }

    public void UpdateAppearance()
    {
        equipment.EquipAll(equipped);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsMeleeWeapon(Item item)
    {
        return item.Category == ItemCategory.Weapon && IsMeleeWeapon(item.Type);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsMeleeWeapon(GameInventoryItem item)
    {
        // the main hand's: a weapon held in the off-hand is not it
        return item.Item.Category == ItemCategory.Weapon && IsMeleeWeapon(item.Item.Type) && !IsOffHand(item);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsMeleeWeapon(ItemType type)
    {
        return type != ItemType.TwoHandedBow && type != ItemType.TwoHandedStaff;
    }

    internal void SyncItems(ItemSync data)
    {
        lock (mutex)
        {
            // 1. Snapshot equipped item IDs before sync
            var equippedBefore = new HashSet<Guid>(equipped.Select(x => x.InstanceId));
            bool equipmentChanged = false;

            // 2. Process only items present in the update
            foreach (var i in data.Items)
            {
                // Remove if amount is 0
                if (i.Amount <= 0)
                {
                    var equippedStack = GetEquipped(i.Id);
                    if (equippedStack != null)
                    {
                        Unequip(equippedStack.InstanceId, true, false);
                        equipmentChanged = true;
                        continue;
                    }
                    var existingStack = GetInventoryItem(i.Id);
                    if (existingStack != null)
                    {
                        Remove(existingStack, existingStack.Amount);
                    }
                    continue;
                }

                // Find existing item (equipped or backpack)
                var localItem = GetAllItems().FirstOrDefault(x => x.InstanceId == i.Id);

                if (localItem == null)
                {
                    var itemDef = itemManager.Get(i.ItemId);
                    var skin = itemManager.Get(i.TransmogrificationId);
                    var newItem = new GameInventoryItem(this.player, i, itemDef, skin);

                    if (i.Equipped)
                    {
                        Equip(newItem, false);
                        equipmentChanged = true;
                    }
                    else
                    {
                        backpack.Add(newItem);
                    }
                    continue;
                }

                // Update properties
                localItem.InventoryItem = i;
                localItem.Enchantments = GetItemEnchantments(i.Enchantment);
                localItem.Soulbound = i.Soulbound;
                localItem.Name = i.Name ?? localItem.Item.Name;
                localItem.Amount = i.Amount;

                var oldTransmogrificationId = localItem.TransmogrificationId;

                localItem.TransmogrificationId = i.TransmogrificationId;
                localItem.SkinItem = gameManager.Items.Get(i.TransmogrificationId);
                if (oldTransmogrificationId != localItem.TransmogrificationId)
                {
                    equipmentChanged = true;
                    localItem.UpdateAppearance();
                }
                // Handle equipped/unequipped state
                if (i.Equipped)
                {
                    if (!IsEquipped(localItem))
                    {
                        Equip(localItem, false);
                        equipmentChanged = true;
                    }
                }
                else
                {
                    if (IsEquipped(localItem))
                    {
                        Unequip(localItem.InstanceId, true, false);
                        equipmentChanged = true;
                    }
                    if (!backpack.Contains(localItem))
                    {
                        backpack.Add(localItem);
                    }
                }
            }

            // 3. Only update appearance if equipment changed
            if (equipmentChanged)
            {
                equipment.EquipAll(equipped);
                player.UpdateEquipmentEffect(equipped);
            }
        }
    }



    private class ItemComparer : IComparer<RavenNest.Models.Item>
    {
        public int Compare(RavenNest.Models.Item item1, RavenNest.Models.Item item)
        {
            var stats1 = item1.GetTotalStats();
            var stats2 = item.GetTotalStats();
            return stats1 - stats2;
        }
    }
    //public class ItemEnchantment
    //{
    //    public string Name { get; set; }
    //    public string Description { get; set; }
    //    public AttributeValueType ValueType { get; set; }
    //    public double Value { get; set; }
    //}
}


public enum ItemSlot
{
    None,
    Head,
    Amulet,
    Ring,
    Chest,
    Gloves,
    Belt,
    Leggings,
    Boots,
    MeleeWeapon,
    MagicWeapon,
    RangedWeapon,
    Shield,
    Pet,
    Cape,
    Boat
}