using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

public class TownHouseManager : MonoBehaviour
{
    [SerializeField] private Camera gameCamera;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TownHouseSlot[] slots;
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material selectedMaterial;
    [SerializeField] private BuildSlotIconsManager buildSlotIcons;
    [SerializeField] private TownHouse[] buildableTownHouses;
    [SerializeField] private TownHallInfoManager info;

    private TownHouseSlot selectedHouseSlot;
    private int activeSlotCount;

    public TownHouse[] TownHouses => buildableTownHouses;
    public TownHouseSlot[] Slots => slots;
    public int SlotCount => activeSlotCount;
    public void EnsureAssignPlayerRows(int count)
    {
        buildSlotIcons.AssignPlayerDialog.EnsureAssingPlayerRows(count);
    }

    void Start()
    {
        if (!info) info = FindAnyObjectByType<TownHallInfoManager>();
        if (!gameManager) gameManager = FindAnyObjectByType<GameManager>();
        slots = GetComponentsInChildren<TownHouseSlot>();
        SetSlotCount(0);
    }

    void Update()
    {
        // Village build mode owns village clicks when it exists, and only acts while it is on. This
        // older handling selected plots on any click in free camera, which made it easy to start
        // building by accident while just looking around.
        if (VillageBuildMode.Instance)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (UIUtility.IsPointerOverUIElement())
                return;

            var ray = gameCamera.ScreenPointToRay(Input.mousePosition);
            var hits = Physics.RaycastAll(ray);
            if (hits.Length == 0)
                return;

            //if (!Physics.Raycast(ray, out var hit))
            //    return;

            foreach (var hit in hits)
            {
                if (HandleHouseButtonClick(hit))
                {
                    return;
                }
            }

            var hitSlot = false;
            foreach (var hit in hits)
            {
                hitSlot = hitSlot || HandleHouseSlotClick(hit);
            }

            if (!hitSlot)
            {
                if (selectedHouseSlot)
                    selectedHouseSlot.Deselect(defaultMaterial);

                buildSlotIcons.Hide();
            }
        }
    }

    private bool HandleHouseButtonClick(RaycastHit hit)
    {
        var button = hit.collider.GetComponent<UIButton>();
        if (button)
        {
            if (button.Click != null)
            {
                button.Click.Invoke();
            }

            return true;
        }
        return false;
    }

    internal bool IsHouseOwner(PlayerController player)
    {
        return slots.Any(x => x.OwnerUserId == player?.UserId);
    }

    internal void SetOwner(TownHouseSlot activeSlot, PlayerController owner)
    {
        if (slots == null || slots.Length == 0)
            return;

        if (!activeSlot || activeSlot == null)
            return;

        if (owner != null && owner)
        {
            var existingHouse = slots.FirstOrDefault(x => x.OwnerUserId == owner.UserId);
            if (existingHouse != null && existingHouse)
            {
                existingHouse.RemoveOwner();
            }

            activeSlot.SetOwner(owner.UserId);
            return;
        }

        activeSlot.RemoveOwner();
    }

    private bool HandleHouseSlotClick(RaycastHit hit)
    {
        var townHouseController = hit.collider.GetComponent<TownHouseController>();
        var townHouseSlot = hit.collider.GetComponent<TownHouseSlot>();

        if (townHouseController)
            townHouseSlot = townHouseController.GetComponentInParent<TownHouseSlot>();

        if (!townHouseSlot)
            return false;

        if (selectedHouseSlot)
            selectedHouseSlot.Deselect(defaultMaterial);

        selectedHouseSlot = townHouseSlot;
        selectedHouseSlot.Select(selectedMaterial);
        buildSlotIcons.Show(selectedHouseSlot);
        return true;
    }

    /// <summary>The plots the scene has (40); the server can give a village up to 99 since 0.9.8.5.</summary>
    private int sceneSlotCount = -1;

    /// <summary>
    /// Makes plots past the scene's own when the village has more huts than that (VillageGrowth on the server: one
    /// every ten levels to 99). A copy of the scene's last plot, emptied, on a ring round the plaza for now; build
    /// mode's PlaceExtraPlots gives it the free spot nearest the plaza once the trees and rocks are loaded.
    /// </summary>
    internal void EnsureSlots(int count)
    {
        if (slots == null || slots.Length == 0 || count <= slots.Length) return;
        if (sceneSlotCount < 0) sceneSlotCount = slots.Length;
        var template = slots[sceneSlotCount - 1];
        var list = new List<TownHouseSlot>(slots);
        for (var i = slots.Length; i < count; ++i)
        {
            var copy = Instantiate(template.gameObject, template.transform.parent);
            copy.name = "Extra Plot " + (i + 1);
            var slot = copy.GetComponent<TownHouseSlot>();
            var (spot, yaw) = SpotForExtraPlot(i);
            slot.PrepareAsExtraPlot(i, spot, yaw);
            SetActiveFast(copy, false);
            list.Add(slot);
        }
        slots = list.ToArray();
    }

    private (Vector3 spot, float yaw) SpotForExtraPlot(int index)
    {
        var hall = gameManager && gameManager.Village ? gameManager.Village.TownHall : null;
        var centre = hall ? hall.Plaza : slots[0].transform.parent.position;
        // a sunflower spiral: spread round the plaza without lining up, the first ones nearest
        var n = index - sceneSlotCount;
        var angle = n * 137.508f;
        var radius = 72f + n * 0.75f;
        var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        // facing the plaza, as the scene's plots do
        return (centre + direction * radius, angle + 180f);
    }

    internal void SetSlotCount(int count)
    {
        EnsureSlots(count);
        this.activeSlotCount = count;
        for (var i = 0; i < slots.Length; ++i)
        {
            SetActiveFast(slots[i].gameObject, i < count);
        }
    }

    internal TownHouseSlot FindSlotByOwner(PlayerController player)
    {
        return slots.FirstOrDefault(x => x.OwnerUserId == player.UserId);
    }

    internal void InvalidateOwnership(PlayerController player)
    {
        var wasInvalidated = false;
        foreach (var slot in slots)
        {
            if (slot.OwnerUserId == player.UserId)
            {
                slot.InvalidateOwner(PlayerSettings.Instance.AutoAssignVacantHouses.GetValueOrDefault());
                wasInvalidated = true;
            }
        }

        if (wasInvalidated)
        {
            gameManager.villageBoostLabel.Update();
        }
    }

    internal void InvalidateOwnershipOfHouses()
    {
        foreach (var slot in slots)
        {
            slot.InvalidateOwner(PlayerSettings.Instance.AutoAssignVacantHouses.GetValueOrDefault());
        }

        gameManager.villageBoostLabel.Update();
    }

    internal void SetHouses(IReadOnlyList<VillageHouseInfo> houses)
    {
        SetSlotCount(houses.Count);
        if (houses.Count > slots.Length) return; // could not make the plots: never index past them
        for (var i = 0; i < houses.Count; ++i)
        {
            var house = houses[i];
            var prefab = buildableTownHouses.FirstOrDefault(x => x.Type == (TownHouseSlotType)house.Type);
            slots[i].SetHouse(house, prefab, false);
        }

        if (slots != null && slots.Length > 0)
        {
            info.UsedSlots = slots.Count(x => x != null && x.SlotType != TownHouseSlotType.Empty && x.SlotType != TownHouseSlotType.Undefined);
        }
        var village = gameManager.Village;
        village.UpdateBoostPerType();
        village.UpdateExpBonusText();
    }

    internal void SetHouse(TownHouseSlot slot, TownHouseSlotType type)
    {
        if (slot == null || !slot)
            return;

        if (type == TownHouseSlotType.Empty)
        {
            SetHouseType(slot, TownHouseSlotType.Empty, null);
            return;
        }

        if (buildableTownHouses == null || buildableTownHouses.Length == 0)
            return;

        var house = buildableTownHouses.FirstOrDefault(x => x.Type == type);
        if (house == null || !house)
            return;

        SetHouseType(slot, type, house);
    }

    private void SetHouseType(TownHouseSlot slot, TownHouseSlotType type, TownHouse house)
    {
        try
        {
            slot.SetHouse(new VillageHouseInfo()
            {
                Slot = slot.Slot,
                Type = (int)type
            }, house);

            if (slots != null && slots.Length > 0)
            {
                info.UsedSlots = slots.Count(x => x != null && x.SlotType != TownHouseSlotType.Empty && x.SlotType != TownHouseSlotType.Undefined);
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("TownHouseManager.SetHouseType: " + exc);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SetActiveFast(GameObject gameObject, bool value)
    {
        if (gameObject.activeSelf != value)
        {
            gameObject.SetActive(value);
        }
    }
}
