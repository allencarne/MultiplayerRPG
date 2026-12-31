using UnityEngine;

/// <summary>
/// The shop's rules, apart from any UI or network code so they can be tested: whether a purchase can
/// go ahead, what a sale pays, and the short texts a shop row shows.
/// </summary>
public class VendorRules
{
    public VendorRefusal CheckBuy(int cost, float coins, int freeSlots)
    {
        if (!CanAfford(cost, coins)) return VendorRefusal.NotEnoughCoins;
        if (freeSlots <= 0) return VendorRefusal.BagsFull;
        return VendorRefusal.None;
    }

    public bool CanAfford(int cost, float coins) => coins >= cost;

    /// <summary>
    /// Checks the stack offered for sale is still in its slot when the sale is confirmed: the player may
    /// have moved, used or split it while the confirm card was open.
    /// </summary>
    public VendorRefusal CheckSell(InventorySlotData current, Item offered, int offeredQuantity)
    {
        bool isStillThere = current != null && offered != null && current.item == offered && current.quantity >= offeredQuantity;
        return isStillThere ? VendorRefusal.None : VendorRefusal.ItemGone;
    }

    public int GetSaleValue(int sellValue, int quantity) => Mathf.Max(0, sellValue) * Mathf.Max(0, quantity);

    public string GetMessage(VendorRefusal refusal)
    {
        return refusal switch
        {
            VendorRefusal.NotEnoughCoins => "Not enough coins.",
            VendorRefusal.BagsFull => "Your bags are full.",
            VendorRefusal.ItemGone => "That item is no longer in your bags.",
            _ => string.Empty,
        };
    }

    /// <returns>Why the player can't use this item yet, or null if they can (or it isn't equipment).</returns>
    public string GetRequirement(Item item, int playerLevel, string playerClass)
    {
        if (!(item is Equipment equipment)) return null;
        if (playerLevel < equipment.LevelRequirement) return $"Requires Lv {equipment.LevelRequirement}";
        bool isWrongClass = equipment.ClassRequirement != ClassRequirement.None && equipment.ClassRequirement.ToString() != playerClass;
        return isWrongClass ? $"{equipment.ClassRequirement} only" : null;
    }

    /// <summary>What kind of item it is, with its level for equipment, such as "Chest - Lv 6".</summary>
    public string GetKind(Item item)
    {
        if (item == null) return string.Empty;
        if (!(item is Equipment equipment)) return item.ItemCategory.ToString();
        string kind = equipment.equipmentType.ToString();
        return equipment.LevelRequirement > 0 ? $"{kind} - Lv {equipment.LevelRequirement}" : kind;
    }
}
