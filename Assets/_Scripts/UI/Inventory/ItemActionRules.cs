/// <summary>
/// Which actions an item in the bags offers. The right-click menu and the tooltip's action hints both
/// read this, so they can never disagree.
/// </summary>
/// <remarks>
/// Only decides what to offer in the UI. The server still checks every request, such as a sale.
/// </remarks>
public class ItemActionRules
{
    /// <param name="isVendorOpen">True while the player is at a shop.</param>
    /// <param name="isUpgradeOpen">True while the player is at a refiner.</param>
    public ItemActions GetActions(Item item, bool isVendorOpen, bool isUpgradeOpen)
    {
        if (item == null) return ItemActions.None;

        ItemActions actions = ItemActions.Drop;
        if (item is Consumable || item is Equipment) actions |= ItemActions.Use;
        if (item.IsStackable && !(item is Equipment)) actions |= ItemActions.Split;
        if (isVendorOpen) actions |= ItemActions.Sell;
        if (isUpgradeOpen && IsUpgradeable(item)) actions |= ItemActions.Upgrade;
        return actions;
    }

    public bool Has(ItemActions actions, ItemActions action) => (actions & action) != 0;

    private bool IsUpgradeable(Item item)
    {
        return item.ItemCategory == ItemCategory.Equipment || item.ItemCategory == ItemCategory.Weapon;
    }
}
