using RavenNest.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class EquipmentSlot : MonoBehaviour
{
    private static readonly ConcurrentDictionary<Guid, Sprite> loadedItemImages
        = new ConcurrentDictionary<Guid, Sprite>();

    [SerializeField] private UnityEngine.UI.Image iconImage;
    [SerializeField] private UnityEngine.UI.Image itemImage;

    [SerializeField] private Tooltip tooltip;

    internal void Start()
    {
        ClearItem();
    }

    internal void SetItem(GameInventoryItem item)
    {
        if (item == null)
        {
            ClearItem();
            return;
        }

        tooltip.Enable();
        iconImage.gameObject.SetActive(false);

        var sprite = GetItemSprite(item);

        if (sprite)
        {
            itemImage.gameObject.SetActive(true);
        }

        itemImage.sprite = sprite;


        tooltip.Title = item.InventoryItem.Name ?? item.Item.Name;
        tooltip.Body = GenerateItemTooltipContent(item);
    }

    /// <summary>
    /// The icon for an equipped item, following any transmogrification, cached per item id. Shared
    /// with the UI Toolkit details window so both use the same lookup and the same cache.
    /// </summary>
    internal static Sprite GetItemSprite(GameInventoryItem item)
    {
        if (item == null || item.Item == null)
        {
            return null;
        }

        var itemId = item.Item.Id;
        var itemName = item.Item.Name;
        if (item.TransmogrificationId != null)
        {
            itemId = item.TransmogrificationId.Value;
            var transmogItem = GameManager.Instance.Items.Get(itemId);
            if (transmogItem != null)
            {
                itemName = transmogItem.Name;
            }
        }

        if (!loadedItemImages.TryGetValue(itemId, out var sprite))
        {
            if (!ExternalResources.TryGetSprite(itemId.ToString(), out sprite) &&
                !ExternalResources.TryGetSprite(itemName, out sprite))
            {
                sprite = UnityEngine.Resources.Load<Sprite>("Items/" + itemName.Replace(" ", "-").Replace("'", "").ToLower());
            }

            loadedItemImages[itemId] = sprite;

            // an item newer than this build (no icon shipped): the website's picture, once fetched, from then on
            if (!sprite)
            {
                var id = itemId;
                ItemIcons.Get(itemName, texture =>
                {
                    if (!texture) return;
                    loadedItemImages[id] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                });
            }
        }

        return sprite;
    }

    private string GenerateItemTooltipContent(GameInventoryItem item)
    {
        if (item.Item.Type == ItemType.Pet)
        {
            return "Aww! What a cute little pet!";
        }

        StringBuilder sb = new StringBuilder();
        var stats = item.GetItemStats();
        sb.Append("<mspace=20>");

        if (item.TransmogrificationId != null)
        {
            sb.AppendLine("<color=green><b>Transmogrified</b></color>");
        }

        foreach (var s in stats)
        {
            var bonus = "";
            if (s.Enchantment != null)
            {
                if (s.Bonus > 0)
                {
                    bonus = " <color=green>(+" + s.Bonus + ")</color>";
                }
                else if (s.Bonus < 0)
                {
                    bonus = " <color=red>(-" + s.Bonus + ")</color>";
                }
            }

            sb.AppendLine(s.Name.PadRight(14, ' ') + " <b>" + s.Value + bonus + "</b>");
        }

        foreach (var (label, value) in item.Item.GetExtraStatLines())
        {
            sb.AppendLine(label.PadRight(14, ' ') + " <b>" + value + "</b>");
        }

        foreach (var (label, value) in item.GetSocketLines())
        {
            sb.AppendLine(label.PadRight(14, ' ') + " <b>" + value + "</b>");
        }

        foreach (var (label, value) in item.GetLegendaryLines())
        {
            sb.AppendLine("<color=#ffc247>" + label.PadRight(14, ' ') + "</color> <b>" + value + "</b>");
        }

        // a bond (docs/bonds-design.md): the piece it wakes with, and what the two do together
        var bondLine = item.GetBondLine();
        if (bondLine.HasValue)
        {
            sb.AppendLine("<color=#ff7a2a>" + bondLine.Value.Label + "</color>");
            sb.AppendLine("<b>" + bondLine.Value.Value + "</b>");
        }

        // Substitution (docs/substitution-escape-idea.md): its attribute and Shadowstones, the best of them
        foreach (var (label, value) in item.GetSubstitutionLines())
        {
            sb.AppendLine("<color=#b9a8ff>" + label.PadRight(14, ' ') + "</color> <b>" + value + "</b>");
        }

        if (item.Enchantments != null && item.Enchantments.Any(x => !x.IsSubstitution()))
        {
            sb.AppendLine();
            sb.AppendLine("<color=green><b>Enchantments</b>");
            foreach (var e in item.Enchantments)
            {
                if (e.IsSubstitution()) continue;
                sb.AppendLine(e.Name.PadRight(14, ' ') + (" <b>+" + (e.ValueType == AttributeValueType.Percent ? ((int)(e.Value * 100)) + "%" : e.Value + "") + "</b>").PadLeft(11, ' '));

            }
        }
        sb.Append("</mspace>");
        return sb.ToString();
    }

    private void ClearItem()
    {
        iconImage.gameObject.SetActive(true);
        itemImage.gameObject.SetActive(false);
        tooltip.Disable();
    }
}
