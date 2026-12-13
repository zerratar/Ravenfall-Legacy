using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Assets.Scripts;
using RavenNest.Models;
using UnityEngine;

public enum LoadingState
{
    None,
    Loading,
    Loaded,
}

public class ItemManager : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private GameObject baseItemPrefab;

    // should have been a dictionary, but since we do so many different types of lookups
    // not just by ID, it was more a bother than what it would help. We will sacrifice the performance
    // to make it easier for ourselves here.
    private List<RavenNest.Models.Item> items = new List<Item>();
    private List<RavenNest.Models.RedeemableItem> redeemables = new List<RavenNest.Models.RedeemableItem>();
    private Dictionary<Guid, RavenNest.Models.Item> itemLookup = new Dictionary<Guid, Item>();

    private readonly object redeemableMutex = new object();
    private readonly object itemMutex = new object();

    private Dictionary<Guid, (int, int[])> femaleModelId = new Dictionary<Guid, (int, int[])>();
    private Dictionary<Guid, (int, int[])> maleModelId = new Dictionary<Guid, (int, int[])>();

    private Dictionary<string, GameObject> loadedItemPrefabs = new Dictionary<string, GameObject>();

    //private readonly object mutex = new object();
    private LoadingState state = LoadingState.None;

    [Header("Item Material Setup")]
    [SerializeField] private Material[] itemMaterials;
    [SerializeField] private RedeemableItem[] redeemableItems;

    private DateTime itemsLastUpdate;
    private TimeSpan itemsUpdateInterval = TimeSpan.FromMinutes(20);
    // a failed first load is tried again after this long, doubling up to half a minute
    private const float FirstRetrySeconds = 2f;
    private const float LongestRetrySeconds = 30f;
    private float retrySeconds = FirstRetrySeconds;
    private DateTime nextLoadAttempt = DateTime.MinValue;
    private List<ItemRecipe> recipes;
    private List<ResourceItemDrop> resourceDrops;

    public bool TryGetPrefab(string path, out GameObject prefab)
    {
        return loadedItemPrefabs.TryGetValue(path, out prefab);
    }

    public ((int, int[]), (int, int[])) GetModelIndices(Guid itemId)
    {
        if (!maleModelId.ContainsKey(itemId))
        {
            Shinobytes.Debug.LogError(itemId + " does not have male Model Id");
        }

        if (!femaleModelId.ContainsKey(itemId))
        {
            Shinobytes.Debug.LogError(itemId + " does not have female Model Id");
        }

        maleModelId.TryGetValue(itemId, out var mi);
        femaleModelId.TryGetValue(itemId, out var fi);

        return (mi, fi);
    }

    void Start()
    {
        MaterialProvider.Instance.RegisterBaseMaterials(itemMaterials);

        if (!game) game = GetComponent<GameManager>();
        if (!game) return;
        game.SetLoadingState("items", state);
    }

    void Update()
    {
        if (game == null || game.RavenNest == null)
        {
            return;
        }

        if (state == LoadingState.None && game && game.RavenNest.SessionStarted && DateTime.UtcNow >= nextLoadAttempt)
        {
            LoadItemsAsync();
        }

        if (state == LoadingState.None && game && Overlay.IsOverlay)
        {

        }

        var now = DateTime.UtcNow;
        //if (now - this.redeemablesLastUpdate >= redeemablesUpdateInterval)
        //{
        //    UpdateRedeemablesAsync();
        //}
        if (state != LoadingState.Loading && now - this.itemsLastUpdate >= itemsUpdateInterval)
        {
            //UpdateItemsAsync();
            LoadItemsAsync();
        }
    }

    public void SetItems(IEnumerable<RavenNest.Models.Item> items)
    {
        lock (itemMutex)
        {
            this.items = items.ToList();
            this.itemLookup = items.ToDictionary(x => x.Id, x => x);
            this.state = LoadingState.Loaded;
            LoadItemData();
        }
    }

    public void SetRedeemableItems(IEnumerable<RavenNest.Models.RedeemableItem> redeemables)
    {
        lock (redeemableMutex)
        {
            this.redeemables = redeemables.ToList();
            this.redeemableItems = redeemables.Select(MapRedeemable).ToArray();
        }
    }

    public void SetItemRecipes(IEnumerable<RavenNest.Models.ItemRecipe> recipes)
    {
        this.recipes = recipes.ToList();
    }

    public ItemRecipe GetItemRecipe(Guid itemId)
    {
        return recipes.FirstOrDefault(x => x.ItemId == itemId);
    }

    public ItemRecipe GetItemRecipe(Item item)
    {
        return recipes.FirstOrDefault(x => x.ItemId == item.Id);
    }

    public Item Find(Func<Item, bool> predicate)
    {
        lock (itemMutex)
            return items.FirstOrDefault(predicate);

    }
    public Item GetStreamerToken()
    {
        lock (itemMutex)
            return items.FirstOrDefault(x => x.Category == ItemCategory.StreamerToken);
    }

    /// <summary>
    ///     Gets wether or not the target item is dropped by training a skill.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool CanBeDropped(Item item)
    {
        return resourceDrops.Any(x => x.ItemId == item.Id);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetRequiredLevelForDrop(Item item)
    {
        return resourceDrops.FirstOrDefault(x => x.ItemId == item.Id)?.LevelRequirement ?? -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ResourceItemDrop GetResourceDrop(Guid itemId)
    {
        return resourceDrops.FirstOrDefault(x => x.ItemId == itemId);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ResourceItemDrop GetResourceDrop(Item item)
    {
        return GetResourceDrop(item.Id);
    }

    public IReadOnlyList<RedeemableItem> GetRedeemables()
    {
        var items = new List<RedeemableItem>();
        var date = DateTime.UtcNow;
        if (redeemableItems == null)
            return items;

        return redeemableItems;
    }

    // materials newer than the list on the scene's object, loaded by name when first asked for
    private readonly Dictionary<int, Material> namedMaterials = new Dictionary<int, Material>();

    /// <summary>
    /// The material of an <see cref="ItemMaterial"/>, by its value less one. The metal tiers (Bronze to Elder
    /// Atlarus) are the list set on this object; the ones after it (the class gear's: Apprentice to Aegis) are
    /// Resources/ClassGear/&lt;the value's name&gt;, made by tools/items/class-gear-materials.cs.
    /// </summary>
    public Material GetMaterial(int material)
    {
        if (material < 0) return null;
        if (itemMaterials != null && material < itemMaterials.Length) return itemMaterials[material];
        if (namedMaterials.TryGetValue(material, out var named)) return named;

        var value = (ItemMaterial)(material + 1);
        named = Enum.IsDefined(typeof(ItemMaterial), value)
            ? UnityEngine.Resources.Load<Material>("ClassGear/" + value)
            : null;
        // an event look's colors (Yuletide, Elfin) before tools/items/class-gear-materials.cs has made them: the class
        // gear tier nearest in color, so a Santa Coat is red and white and an Elf Tunic green, never the old part's
        if (!named && EventMaterialStandIns.TryGetValue(value, out var standIn))
            named = UnityEngine.Resources.Load<Material>("ClassGear/" + standIn);
        namedMaterials[material] = named;
        return named;
    }

    private static readonly Dictionary<ItemMaterial, ItemMaterial> EventMaterialStandIns = new Dictionary<ItemMaterial, ItemMaterial>
    {
        { ItemMaterial.Yuletide, ItemMaterial.Templar },
        { ItemMaterial.Elfin, ItemMaterial.Hunter },
    };

    public ItemController Create(Item item, bool useMalePrefab)
    {
        var itemController = Instantiate(baseItemPrefab).GetComponent<ItemController>();
        return itemController.Create(this, item, useMalePrefab);
    }
    public ItemController Create(GameInventoryItem item, bool useMalePrefab)
    {
        var itemController = Instantiate(baseItemPrefab).GetComponent<ItemController>();
        return itemController.Create(this, item, useMalePrefab);
    }

    public bool Loaded => state == LoadingState.Loaded;

    public IReadOnlyList<RavenNest.Models.RedeemableItem> GetRedeemableItems()
    {
        lock (redeemableMutex)
            return redeemables;
    }

    public IReadOnlyList<RavenNest.Models.Item> GetItems()
    {
        lock (itemMutex)
            return items;
    }

    private async void LoadItemsAsync()
    {
        if (state != LoadingState.Loaded)
            state = LoadingState.Loading;

        try
        {
            await DownloadItemsAsync();
            await DownloadItemRecipesAsync();
            await DownloadRedeemableItemsAsync();
            await DownloadItemResourceDropsAsync();

            if (items == null || items.Count == 0)
            {
                LoadFailed("the server sent no items");
                return;
            }

            retrySeconds = FirstRetrySeconds;

            // no need to set this status multiple times, after first time we load this data, should be ok.
            if (state != LoadingState.Loaded)
            {
                state = LoadingState.Loaded;
                game.SetLoadingState("items", state);
                if (Ravenfall.isBatchMode)
                {
                    Shinobytes.Debug.Log("All items loaded.");
                }
            }
        }
        catch (Exception exc)
        {
            // the server is away (restarting, a dropped connection): tried again shortly
            LoadFailed(exc.Message);
        }
    }

    /// <summary>
    /// A load that failed before the items ever arrived goes back to not loaded, so it is tried again. It used to stay
    /// "loading" for good, which nothing retried: a streamer whose game started while the server restarted sat on
    /// "Loading items" until they restarted the game.
    /// </summary>
    private void LoadFailed(string reason)
    {
        if (state == LoadingState.Loaded) return;
        state = LoadingState.None;
        nextLoadAttempt = DateTime.UtcNow.AddSeconds(retrySeconds);
        Shinobytes.Debug.LogWarning("Could not load the items (" + reason + "); trying again in " + retrySeconds + " s.");
        retrySeconds = Mathf.Min(retrySeconds * 2f, LongestRetrySeconds);
    }
    private async Task DownloadItemResourceDropsAsync()
    {
        if (Ravenfall.isBatchMode)
        {
            Shinobytes.Debug.Log("Downloading resource drop list from server...");
        }

        ResourceItemDropCollection resourceDrops = await game.RavenNest.Items.GetResourceDropsAsync();
        if (resourceDrops != null && resourceDrops.Count > 0)
        {
            this.resourceDrops = resourceDrops.ToList();
        }
    }
    private async Task DownloadRedeemableItemsAsync()
    {
        if (Ravenfall.isBatchMode)
        {
            Shinobytes.Debug.Log("Downloading redeemables from server...");
        }

        var redeemableItems = await game.RavenNest.Items.GetRedeemablesAsync();
        if (redeemableItems != null && redeemableItems.Count > 0)
        {
            redeemables = redeemableItems.ToList();
            this.redeemableItems = redeemables.Select(MapRedeemable).ToArray();
            game.Overlay.SendRedeemables(redeemables);
        }
    }

    private async Task DownloadItemRecipesAsync()
    {
        if (Ravenfall.isBatchMode)
        {
            Shinobytes.Debug.Log("Downloading item recipes from server...");
        }
        var recipes = await game.RavenNest.Items.GetRecipesAsync();
        if (recipes != null && recipes.Count > 0)
        {
            this.recipes = recipes.ToList();
        }
    }

    private async Task DownloadItemsAsync()
    {
        this.itemsLastUpdate = DateTime.UtcNow;

        if (Ravenfall.isBatchMode)
        {
            Shinobytes.Debug.Log("Downloading items from server...");
        }

        if (items != null && items.Count > 0)
        {
            var lastModified = items.Max(x => x.Modified.GetValueOrDefault());
            var deltas = await game.RavenNest.Items.GetDeltaAsync(lastModified);
            if (deltas == null || deltas.Count == 0)
            {
                this.itemsLastUpdate = this.itemsLastUpdate.AddMinutes(-(itemsUpdateInterval.TotalMinutes * 0.5));
                return;
            }
            foreach (var d in deltas)
            {
                var existing = items.FirstOrDefault(x => x.Id == d.Id);
                if (existing != null)
                {
                    UpdateItem(existing, d);
                }
                else
                {
                    items.Add(d);
                }
            }
        }
        else
        {
            var loadedItems = await game.RavenNest.Items.GetAsync();
            if (loadedItems == null) throw new Exception("no answer from the server");
            items = loadedItems.ToList();
        }

        // rebuild lookups
        itemLookup = items.ToDictionary(x => x.Id, x => x);
        game.Overlay.SendItems(items);
        LoadItemData();
    }

    /// <summary>
    /// The part indices of a model id ("21,4,15,5"): the main part first, then the others in the game's order for the
    /// item's type. A token that is not a number is -1, which no part has; empty when the first one is not a number.
    /// <para>
    /// A token of -1000 or less names a part that games before 0.9.7 do not have, for one position: -(1000 * (position
    /// + 1) + index). It takes that position's place and is not a position of its own, so "21,4,15,5,-1029,-3021" is
    /// torso 29 and upper arms 21 here, and torso 21, upper arms 15 in a 0.9.6 game, which reads every token as a
    /// number and only the positions it knows (a chest's first four, leggings' first two). That is how the Dark
    /// Fortress armor (docs/dark-fortress-armor-test.md) is on class gear items that older games still draw.
    /// </para>
    /// </summary>
    public static int[] ParseModelIds(string modelId)
    {
        if (string.IsNullOrEmpty(modelId)) return System.Array.Empty<int>();
        var tokens = modelId.Split(',');
        var ids = new List<int>(tokens.Length);
        List<(int position, int index)> newer = null;
        for (var i = 0; i < tokens.Length; ++i)
        {
            if (!int.TryParse(tokens[i], out var id))
            {
                if (i == 0) return System.Array.Empty<int>();
                ids.Add(-1);
                continue;
            }
            if (id <= -1000)
            {
                (newer ??= new List<(int, int)>()).Add((-id / 1000 - 1, -id % 1000));
                continue;
            }
            ids.Add(id);
        }
        if (newer != null)
        {
            foreach (var (position, index) in newer)
            {
                while (ids.Count <= position) ids.Add(-1);
                ids[position] = index;
            }
        }
        return ids.ToArray();
    }

    public void LoadItemData()
    {
        foreach (var item in items)
        {
            var FemaleModelID = -1;
            var MaleModelID = -1;
            int[] MaleAdditionalIndex = new int[0];
            int[] FemaleAdditionalIndex = new int[0];

            var femaleIds = ParseModelIds(item.FemaleModelId);
            if (femaleIds.Length > 0)
            {
                FemaleModelID = femaleIds[0];
                FemaleAdditionalIndex = femaleIds.Skip(1).ToArray();
            }

            var maleIds = ParseModelIds(item.MaleModelId);
            if (maleIds.Length > 0)
            {
                MaleModelID = maleIds[0];
                MaleAdditionalIndex = maleIds.Skip(1).ToArray();
            }

            femaleModelId[item.Id] = (FemaleModelID, FemaleAdditionalIndex);
            maleModelId[item.Id] = (MaleModelID, MaleAdditionalIndex);

            var Category = item.Category;
            var GenericPrefabPath = item.GenericPrefab;
            var MalePrefabPath = item.MalePrefab;
            var FemalePrefabPath = item.FemalePrefab;
            var IsGenericModel = item.IsGenericModel || Category == ItemCategory.Pet || !string.IsNullOrEmpty(GenericPrefabPath);

            if (!IsGenericModel && string.IsNullOrEmpty(FemalePrefabPath) && string.IsNullOrEmpty(MalePrefabPath))
            {
                continue;
            }

            if (IsGenericModel)
            {
                if (!loadedItemPrefabs.TryGetValue(GenericPrefabPath, out var prefab) || !prefab)
                {
                    prefab = UnityEngine.Resources.Load<GameObject>(GenericPrefabPath);
                    // a dagger whose own model is not in this build yet (tools/items/dagger-prefabs.cs makes them in
                    // the editor) shows its metal's sword, never nothing in the hand
                    if (!prefab && RavenNest.Combat.Daggers.Get(item.Id) is RavenNest.Combat.DaggerInfo dagger)
                        prefab = UnityEngine.Resources.Load<GameObject>(dagger.SwordPrefab);
                    // an event pet whose model is not in this build yet follows as the closest one the game has
                    if (!prefab && Category == ItemCategory.Pet)
                        prefab = PetModels.LoadStandIn(GenericPrefabPath) ?? UnityEngine.Resources.Load<GameObject>("Pets/Raven");
                    loadedItemPrefabs[GenericPrefabPath] = prefab;
                }
            }
            else
            {

                if (!string.IsNullOrEmpty(FemalePrefabPath) && (!loadedItemPrefabs.TryGetValue(FemalePrefabPath, out var fe) || !fe))
                {
                    loadedItemPrefabs[FemalePrefabPath] = UnityEngine.Resources.Load<GameObject>(FemalePrefabPath);
                }

                if (!string.IsNullOrEmpty(MalePrefabPath) && (!loadedItemPrefabs.TryGetValue(MalePrefabPath, out var ma) || !ma))
                {
                    loadedItemPrefabs[MalePrefabPath] = UnityEngine.Resources.Load<GameObject>(MalePrefabPath);
                }
            }
        }
    }

    private void UpdateItem(Item existing, Item updatedItem)
    {
        //existing.Id = updatedItem.Id;
        existing.Name = updatedItem.Name;
        existing.Description = updatedItem.Description;
        existing.Level = updatedItem.Level;
        existing.WeaponAim = updatedItem.WeaponAim;
        existing.WeaponPower = updatedItem.WeaponPower;
        existing.MagicAim = updatedItem.MagicAim;
        existing.MagicPower = updatedItem.MagicPower;
        existing.RangedAim = updatedItem.RangedAim;
        existing.RangedPower = updatedItem.RangedPower;
        existing.ArmorPower = updatedItem.ArmorPower;
        existing.RequiredAttackLevel = updatedItem.RequiredAttackLevel;
        existing.RequiredDefenseLevel = updatedItem.RequiredDefenseLevel;
        existing.RequiredMagicLevel = updatedItem.RequiredMagicLevel;
        existing.RequiredRangedLevel = updatedItem.RequiredRangedLevel;
        existing.RequiredSlayerLevel = updatedItem.RequiredSlayerLevel;
        existing.Category = updatedItem.Category;
        existing.Type = updatedItem.Type;
        existing.Material = updatedItem.Material;
        existing.MaleModelId = updatedItem.MaleModelId;
        existing.FemaleModelId = updatedItem.FemaleModelId;
        existing.GenericPrefab = updatedItem.GenericPrefab;
        existing.MalePrefab = updatedItem.MalePrefab;
        existing.FemalePrefab = updatedItem.FemalePrefab;
        existing.IsGenericModel = updatedItem.IsGenericModel;
        existing.ShopBuyPrice = updatedItem.ShopBuyPrice;
        existing.ShopSellPrice = updatedItem.ShopSellPrice;
        existing.Soulbound = updatedItem.Soulbound;
        existing.Modified = updatedItem.Modified;
    }

    private RedeemableItem MapRedeemable(RavenNest.Models.RedeemableItem src)
    {
        var startDate = new Date();
        var endDate = new Date();

        if (!string.IsNullOrEmpty(src.AvailableDateRange))
        {
            if (src.AvailableDateRange.Contains("=>"))
            {
                var data = src.AvailableDateRange.Split("=>");
                startDate = Parse(data[0]?.Trim());
                endDate = Parse(data[1]?.Trim());
            }
            else
            {
                startDate = Parse(src.AvailableDateRange.Trim());
            }
        }

        return new RedeemableItem
        {
            ItemId = src.ItemId,
            Cost = src.Cost,
            Name = Get(src.ItemId)?.Name,
            Currency = Get(src.CurrencyItemId)?.Name,
            YearStart = startDate.Year,
            MonthStart = startDate.Month,
            DayStart = startDate.Day,
            YearEnd = endDate.Year,
            MonthEnd = endDate.Month,
            DayEnd = endDate.Day,
            Window = src.AvailableDateRange,
            Season = RavenNest.Combat.Seasons.FromWindow(src.AvailableDateRange),
        };
    }

    public Item? Get(Guid? id)
    {
        if (id == null)
        {
            return null;
        }
        if (itemLookup.TryGetValue(id.Value, out var value))
        {
            return value;
        }
        return null;
    }

    public Item Get(Guid id)
    {
        if (itemLookup.TryGetValue(id, out var value))
        {
            return value;
        }

        return null;
    }

    private Date Parse(string str)
    {
        int year = 0;
        int month = 0;
        int day = 0;

        if (!string.IsNullOrEmpty(str))
        {
            var strData = str.Split('-');
            if (strData.Length > 0) int.TryParse(strData[0], out year);
            if (strData.Length > 1) int.TryParse(strData[1], out month);
            if (strData.Length > 2) int.TryParse(strData[2], out day);
        }

        return new Date
        {
            Year = year,
            Month = month,
            Day = day
        };
    }

    internal IReadOnlyList<ItemRecipe> GetItemRecipes()
    {
        return this.recipes;
    }

    internal ItemRecipe GetRecipeWithSingleIngredient(Item item)
    {
        return this.recipes.FirstOrDefault(x => x.Ingredients.Count == 1 && x.Ingredients[0].ItemId == item.Id && x.Ingredients[0].Amount <= 1);
    }

    internal PlayerSkinObject GetSkin(string fullBodySkinPath)
    {
        throw new NotImplementedException();
    }

    private struct Date
    {
        public int Year;
        public int Month;
        public int Day;
    }
}

[Serializable]
public struct DateRange
{
    public DateTime Start;
    public DateTime End;

    /// <summary>
    ///     Gets a collection of the dates in the date range.
    /// </summary>
    public IList<DateTime> Dates
    {
        get
        {
            var startDate = Start;

            return Enumerable.Range(0, Days)
                .Select(offset => startDate.AddDays(offset))
                .ToList();
        }
    }

    /// <summary>
    ///     Gets the number of whole days in the date range.
    /// </summary>
    public int Days
    {
        get { return (int)((End - Start).TotalDays + 1); }
    }
}

[Serializable]
public struct RedeemableItem
{
    public Guid ItemId;
    public string Name;
    public int Cost;
    public int YearStart;
    public int YearEnd;
    public int MonthStart;
    public int MonthEnd;
    public int DayStart;
    public int DayEnd;
    public string Currency;

    /// <summary>When it is sold (RavenNest.Models.RedeemableItem.AvailableDateRange): empty all year, "season:christmas" while the event runs.</summary>
    public string Window;

    /// <summary>The event it is sold in ("christmas"), or null for an item sold all year.</summary>
    public string Season;

    public DateRange GetRedeemableDateRange()
    {
        var min = DateTime.UnixEpoch;
        var max = DateTime.MaxValue;

        var yStart = YearStart > 0 ? YearStart : min.Year;
        var yEnd = YearEnd > 0 ? YearEnd : max.Year;
        var mStart = MonthStart > 0 ? MonthStart : min.Month;
        var mEnd = MonthEnd > 0 ? MonthEnd : max.Month;
        var dStart = DayStart > 0 ? DayStart : min.Day;
        var dEnd = DayEnd > 0 ? DayEnd : max.Day;

        return new DateRange
        {
            Start = new DateTime(yStart, mStart, dStart),
            End = new DateTime(yEnd, mEnd, dEnd)
        };
    }

    /// <summary>
    ///     Is it in the shop now: the server's rule (RavenNest.Combat.Seasons.IsWindowOpen), so an event's window follows
    ///     the event and a December to January window crosses New Year (the old check compared year, month and day one
    ///     by one, and a Christmas window closed on January 1).
    /// </summary>
    public bool IsRedeemable() => RavenNest.Combat.Seasons.IsWindowOpen(Window, DateTime.UtcNow);
}
public class MaterialProvider
{
    public static readonly MaterialProvider Instance = new MaterialProvider();
    private readonly Dictionary<ItemMaterial, Material> baseMaterials = new Dictionary<ItemMaterial, Material>();

    // make sure we can only use the Instance
    private MaterialProvider()
    {
    }

    internal void RegisterBaseMaterials(Material[] itemMaterials)
    {
        var materialTypes = Enum
            .GetValues(typeof(RavenNest.Models.ItemMaterial))
            .Cast<RavenNest.Models.ItemMaterial>()
            .ToArray();

        for (var i = 0; i < materialTypes.Length; ++i)
        {
            if (i < itemMaterials.Length)
            {
                RegisterMaterial(materialTypes[i], itemMaterials[i]);
            }
        }
    }
    private void RegisterMaterial(ItemMaterial itemMaterial, Material material)
    {
        baseMaterials[itemMaterial] = material;
    }
}