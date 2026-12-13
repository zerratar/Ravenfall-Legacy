using RavenNest.Models;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using Skill = RavenNest.Models.Skill;
namespace Assets.Scripts
{
    public class VillageManager : MonoBehaviour
    {
        [SerializeField] private TownHallManager townHallManager;
        [SerializeField] private TownHouseManager townHouseManager;
        [SerializeField] private TownHallInfoManager info;
        [SerializeField] private GameManager gameManager;

        private readonly ConcurrentDictionary<int, TownHouseExpBonus> expBonusBySlot = new ConcurrentDictionary<int, TownHouseExpBonus>();
        private readonly ConcurrentDictionary<TownHouseSlotType, TownHouseExpBonus> expBonusByType = new ConcurrentDictionary<TownHouseSlotType, TownHouseExpBonus>();

        private LoadingState state = LoadingState.None;

        /// <summary>Whether the village has come from the server once, for the loading panel.</summary>
        public bool IsLoaded => state == LoadingState.Loaded;

        private VillageRoads roads;

        /// <summary>The roads the streamer drew, loaded with the village.</summary>
        public VillageRoads Roads => roads ? roads : (roads = GetComponent<VillageRoads>() ?? gameObject.AddComponent<VillageRoads>());

        private VillageDecor decor;

        /// <summary>The village's decor: the island's trees and flowers with its changes, and what it placed.</summary>
        public VillageDecor Decor => decor ? decor : (decor = GetComponent<VillageDecor>() ?? gameObject.AddComponent<VillageDecor>());
        private DateTime lastVillageLoad = DateTime.UnixEpoch;
        public TownHallManager TownHall => townHallManager;
        public TownHouseManager TownHouses => townHouseManager;

        public bool HousesAreUpdating { get; private set; }

        /// <summary>
        /// False when the server did not answer the placements call, as an older server will not.
        /// Build mode tells the streamer that moving buildings needs a server update.
        /// </summary>
        public bool PlacementSupported { get; private set; }

        /// <summary>Whether the server can store where the town hall was moved to.</summary>
        public bool TownHallPlacementSupported { get; private set; }

        // Start is called before the first frame update
        void Start()
        {
            if (!gameManager) gameManager = FindAnyObjectByType<GameManager>();
            if (!info) info = FindAnyObjectByType<TownHallInfoManager>();
            if (!townHallManager) townHallManager = FindAnyObjectByType<TownHallManager>();
            if (!townHouseManager) townHouseManager = FindAnyObjectByType<TownHouseManager>();

            //if (!gameManager) return;
            //gameManager.SetLoadingState("village", state);
        }

        private void Update()
        {
            if (gameManager == null || gameManager.RavenNest == null)
            {
                return;
            }

            if (state == LoadingState.None && gameManager && gameManager.RavenNest.SessionStarted)
            {
                LoadVillageAsync();
            }
        }

        private async void LoadVillageAsync()
        {
            state = LoadingState.Loading;
            try
            {
                if (DateTime.UtcNow - lastVillageLoad >= TimeSpan.FromSeconds(5))
                {
                    lastVillageLoad = DateTime.UtcNow;
                    var data = await gameManager.RavenNest.Village.GetAsync();
                    if (data != null)
                    {
                        SetTierByLevel(data.Level);
                        if (!HousesAreUpdating)
                        {
                            SetHouses(data.Houses);
                        }
                        TownHall.SetExp(data.Experience);
                        await LoadPlacementsAsync();
                        await LoadTownHallPlacementAsync();
                        if (VillageBuildMode.Instance) VillageBuildMode.Instance.SettlePlots();
                        if (!Roads.Loaded) await Roads.LoadAsync();
                        if (!Decor.Loaded) await Decor.LoadAsync();
                        // plots past the scene's 40 find their spots once the trees and rocks are known
                        if (VillageBuildMode.Instance) VillageBuildMode.Instance.PlaceExtraPlots();
                    }
                    state = LoadingState.Loaded;
                }
                else
                {
                    // too soon after the last try: try again later. Left at Loading, a first load
                    // that failed and came back within five seconds was never tried again.
                    state = LoadingState.None;
                }
            }
            catch { state = LoadingState.None; }
            //gameManager.SetLoadingState("village", state);
        }

        /// <summary>
        /// Moves plots to where build mode placed them. Plots not in the server's list go back to
        /// their original positions, so a reset made elsewhere is picked up too.
        /// </summary>
        public async Task LoadPlacementsAsync()
        {
            try
            {
                var placements = await gameManager.RavenNest.Village.GetPlacementsAsync();
                PlacementSupported = placements != null;
                if (placements == null)
                {
                    return;
                }

                // a placed hut past the scene's plots needs its plot made first (huts past 40, 0.9.8.5)
                var highest = -1;
                foreach (var p in placements) if (p != null && p.Slot > highest) highest = p.Slot;
                townHouseManager.EnsureSlots(highest + 1);

                var slots = townHouseManager.Slots;
                if (slots == null)
                {
                    return;
                }

                var placed = new HashSet<int>();
                foreach (var p in placements)
                {
                    if (p == null || p.Slot < 0 || p.Slot >= slots.Length || !slots[p.Slot])
                    {
                        continue;
                    }

                    slots[p.Slot].ApplyPlacement((float)p.X, (float)p.Z, (float)p.Rotation);
                    placed.Add(p.Slot);
                }

                for (var i = 0; i < slots.Length; ++i)
                {
                    if (slots[i] && slots[i].IsMoved && !placed.Contains(i))
                    {
                        slots[i].ResetPlacement();
                    }
                }
            }
            catch (Exception exc)
            {
                PlacementSupported = false;
                Shinobytes.Debug.LogWarning("Could not load village placements: " + exc.Message);
            }
        }

        /// <summary>
        /// Moves the town hall to where build mode placed it, or back to the plaza when it has not been
        /// moved, so a reset made elsewhere is picked up too.
        /// </summary>
        public async Task LoadTownHallPlacementAsync()
        {
            try
            {
                var placement = await gameManager.RavenNest.Village.GetTownHallAsync();
                TownHallPlacementSupported = placement != null;
                if (placement == null || !townHallManager)
                {
                    return;
                }

                if (placement.X.HasValue && placement.Z.HasValue)
                {
                    townHallManager.ApplyPlacement((float)placement.X.Value, (float)placement.Z.Value, (float)placement.Rotation);
                }
                else if (townHallManager.IsMoved)
                {
                    townHallManager.ResetPlacement();
                }

                ApplyTownHallTier(placement);
            }
            catch (Exception exc)
            {
                TownHallPlacementSupported = false;
                Shinobytes.Debug.LogWarning("Could not load the town hall placement: " + exc.Message);
            }
        }

        /// <summary>The bought tier and the next tier's needs, when the server sells tiers.</summary>
        public void ApplyTownHallTier(RavenNest.SDK.Endpoints.TownHallPlacement state)
        {
            if (state == null || !state.Tier.HasValue || !townHallManager)
            {
                return;
            }

            townHallManager.SetBoughtTier(state.Tier.Value, state.MaxTier ?? 4, state.NextLevel, state.NextWood, state.NextOre, state.NextFish, state.NextWheat);
        }

        public void SetHouses(IReadOnlyList<VillageHouseInfo> houses)
        {
            // TODO: Check if this is the same data as before, if it is. (not changed) then ignore it.
            //              Even better; maybe dont even send the update from the server.

            if (!RequireUpdate(houses))
            {
                return;
            }

            townHouseManager.SetHouses(houses);
            townHallManager.SetSlotCount(GetUsedSlotCount(houses), houses.Count);

            gameManager.villageBoostLabel.Update();
        }

        public void SetSlotCount(int count)
        {
            townHouseManager.SetSlotCount(count);
            // a plot that just opened may stand where an older house already is
            if (VillageBuildMode.Instance) VillageBuildMode.Instance.SettlePlots();
            var usedSlots = 0;
            if (this.TownHouses?.TownHouses != null && this.TownHouses?.TownHouses.Length > 0)
            {
                usedSlots = this.TownHouses?.TownHouses.Count(x => x.Type != (int)TownHouseSlotType.Empty) ?? 0;
            }
            townHallManager.SetSlotCount(usedSlots, count);
            // flowers under a building that came or went
            if (decor && decor.Loaded) decor.RefreshCovered();
        }

        public void SetTierByLevel(int level)
        {
            townHallManager.SetTierByLevel(level);
        }

        public void SetTier(int tier)
        {
            townHallManager.SetTier(tier);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBonusWithoutNotify(int slot, TownHouseSlotType slotType, float bonus)
        {
            expBonusBySlot[slot] = new TownHouseExpBonus(slotType, bonus);
            expBonusByType[slotType] = new TownHouseExpBonus(slotType, expBonusBySlot.Values.Where(x => slotType == x.SlotType).Sum(x => x.Bonus));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetBonus(int slot, TownHouseSlotType slotType, float bonus)
        {
            SetBonusWithoutNotify(slot, slotType, bonus);
            UpdateBoostPerType();
            UpdateExpBonusText();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UpdateExpBonusText()
        {
            if (info) info.UpdateExpBonusTexts();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UpdateBoostPerType()
        {
            foreach (var i in expBonusByType.Keys)
            {
                expBonusByType[i] = new TownHouseExpBonus(i, expBonusBySlot.Values.Where(x => i == x.SlotType).Sum(x => x.Bonus));
            }
        }

        internal async void AssignBestPlayers()
        {
            //throw new NotImplementedException();
            if (TownHouses.SlotCount > 0)
            {
                var th = TownHouses.Slots.Where(x => x.SlotType != TownHouseSlotType.Empty).ToList();
                var firstHut = th.FirstOrDefault();
                // check if all huts are the same type
                if (firstHut != null && th.All(x => x.SlotType == firstHut.SlotType))
                {
                    Shinobytes.Debug.Log("All huts are the same type, assigning players to huts.");
                    await SetVillageBoostTarget(firstHut.SlotType, false);
                }
                else
                {
                    Shinobytes.Debug.Log("Not all huts were the same type, skipping auto-assign players.");
                }
            }
            else
            {
                Shinobytes.Debug.Log("No huts available, skipping auto-assigning players.");
            }
        }

        internal async Task SetVillageBoostTarget(TownHouseSlotType slotType, bool announceInChat = true)
        {
            try
            {
                HousesAreUpdating = true;
                var failedToUpdate = "Failed to update the huts right now. Please try again later.";

                if (slotType == TownHouseSlotType.Empty || slotType == TownHouseSlotType.Undefined)
                {
                    await ClearAllHousesAsync();
                    return;
                }

                var houses = new VillageHouseInfo[TownHouses.SlotCount];
                var players = this.gameManager.Players.GetAllPlayers().Where(x => !x.IsBot).ToList();
                var assignablePlayers = new List<PlayerController>();
                if (players.Count > 0)
                {
                    assignablePlayers = players.OrderByDescending(x => GameMath.GetSkillByHouseType(x.Stats, slotType).Level).Take(houses.Length).ToList();
                }

                var toAssign = new List<Guid>();

                for (var i = 0; i < houses.Length; ++i)
                {
                    var plr = i < assignablePlayers.Count ? assignablePlayers[i] : null;
                    var ownerUserId = plr?.PlatformId;
                    houses[i] = new VillageHouseInfo()
                    {
                        Slot = i,
                        Type = (int)slotType,
                        OwnerUserId = plr?.UserId,
                        Owner = ownerUserId
                    };

                    if (!string.IsNullOrEmpty(ownerUserId))
                    {
                        toAssign.Add(assignablePlayers[i].Id);
                    }
                }

                if (await gameManager.RavenNest.Village.AssignVillageAsync((int)slotType, toAssign.ToArray()))
                {
                    SetHouses(houses);
                    Shinobytes.Debug.Log("All " + houses.Length + " houses has been set to " + slotType + " with the most suitable players!");
                }
                else
                {
                    if (announceInChat)
                    {
                        gameManager.RavenBot.Announce(failedToUpdate);
                    }
                }
            }
            catch (Exception exc)
            {
                Shinobytes.Debug.LogError($"Failed to assign the town to {slotType}. " + exc);
            }
            finally
            {
                HousesAreUpdating = false;
            }
        }

        internal async Task ClearAllHousesAsync()
        {
            var failedToUpdate = "Failed to update the huts right now. Please try again later.";
            var houses = new VillageHouseInfo[TownHouses.TownHouses.Length];
            for (var i = 0; i < houses.Length; ++i)
            {
                if (!await gameManager.RavenNest.Village.RemoveHouseAsync(i))
                {
                    gameManager.RavenBot.Announce(failedToUpdate);
                    return;
                }

                houses[i] = new VillageHouseInfo()
                {
                    Slot = i,
                    Type = (int)TownHouseSlotType.Empty,
                    Owner = null,
                };
            }

            SetHouses(houses);
        }

        internal float GetTotalExpBonus()
        {
            var values = expBonusBySlot.Values;
            if (values.Count == 0)
                return 0;

            return values.Sum(x => x.Bonus) / 100f;
        }

        public ICollection<TownHouseExpBonus> GetGroupedExpBonuses()
        {
            return expBonusByType.Values;
        }

        public ICollection<TownHouseExpBonus> GetExpBonuses()
        {
            return expBonusBySlot.Values;
        }

        public float GetExpBonusBySkill(Skill skill)
        {
            // a break is out (BreakRun, docs/tower-worlds-proposal.md 17): the village's bonus is gone while it stands
            if (BreakRun.VillageBonusLost) return 0;
            if (expBonusByType.TryGetValue(GameMath.GetHouseTypeBySkill(skill), out var bonus))
            {
                return bonus.Bonus / 100f;
            }
            return 0;
        }

        private int GetUsedSlotCount(IReadOnlyList<VillageHouseInfo> houses)
        {
            var count = 0;
            for (var i = 0; i < houses.Count; i++)
            {
                var x = houses[i];
                if (x.Type != (int)TownHouseSlotType.Empty && x.Type != -1)
                {
                    ++count;
                }
            }
            return count;
            // houses.Count(x => x.Type != (int)TownHouseSlotType.Empty && x.Type != -1)
        }

        private bool RequireUpdate(IReadOnlyList<VillageHouseInfo> newHouses)
        {
            var slots = townHouseManager.Slots;
            if (newHouses.Count != slots.Length)
            {
                return true;
            }

            for (var i = 0; i < newHouses.Count; ++i)
            {
                var house = newHouses[i];
                var slot = slots[i];
                if (slot.OwnerUserId != house.OwnerUserId || slot.SlotType != (TownHouseSlotType)house.Type)
                {
                    return true;
                }
            }

            return false;
        }

        internal IReadOnlyDictionary<TownHouseSlotType, List<PlayerController>> GetAssignedPlayersGroupedByType()
        {
            var realPlayers = gameManager.Players.GetAllRealPlayers();
            var dict = new Dictionary<TownHouseSlotType, List<PlayerController>>();
            foreach (var s in townHouseManager.Slots)
            {
                dict.TryGetValue(s.SlotType, out var players);
                if (players == null)
                {
                    players = new List<PlayerController>();
                }
                var availablePlayer = realPlayers.FirstOrDefault(x => x.UserId == s.OwnerUserId);
                if (availablePlayer != null)
                {
                    players.Add(availablePlayer);
                    dict[s.SlotType] = players;
                }
            }
            return dict;
        }
    }
}