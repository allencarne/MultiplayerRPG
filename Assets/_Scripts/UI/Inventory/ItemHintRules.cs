using System.Text;

/// <summary>
/// The action hints under an item's tooltip, matching what clicking it really does: a click equips gear
/// and puts consumables in their quick slot, a drag moves it, and a right click opens its menu.
/// </summary>
/// <remarks>
/// The menu hint lists the same actions as the menu, from ItemActionRules, with the shop's and
/// refiner's first, so it changes as those windows open and close.
/// </remarks>
public class ItemHintRules
{
    public const string Equip = "Equip";
    public const string Unequip = "Unequip";
    public const string Move = "Move";
    public const string Upgrade = "Upgrade";
    public const string Sell = "Sell";
    public const string Split = "Split";
    public const string Drop = "Drop";
    private const string ListSeparator = ", ";

    private readonly ItemActionRules actionRules = new ItemActionRules();
    private readonly StringBuilder menuText = new StringBuilder();

    /// <summary>An item in the bags.</summary>
    public TooltipActionSet ForBagItem(Item item, bool isVendorOpen, bool isUpgradeOpen)
    {
        if (item == null) return default;
        ItemActions actions = actionRules.GetActions(item, isVendorOpen, isUpgradeOpen);
        // InventorySlot.UseItem: Equipment equips, a Consumable goes to its quick slot.
        TooltipAction click = actionRules.Has(actions, ItemActions.Use) ? new TooltipAction(TooltipControl.LeftClick, Equip) : default;
        TooltipAction drag = new TooltipAction(TooltipControl.Drag, Move);
        TooltipAction menu = new TooltipAction(TooltipControl.RightClick, FormatMenu(actions));
        return new TooltipActionSet(click, drag, menu);
    }

    /// <summary>An item worn in an equipment slot, which a click takes off.</summary>
    public TooltipActionSet ForEquippedItem(Item item)
    {
        if (item == null) return default;
        return new TooltipActionSet(new TooltipAction(TooltipControl.LeftClick, Unequip));
    }

    /// <summary>The right-click menu's actions other than Use, which the click hint already shows.</summary>
    public string FormatMenu(ItemActions actions)
    {
        menuText.Clear();
        Append(actions, ItemActions.Upgrade, Upgrade);
        Append(actions, ItemActions.Sell, Sell);
        Append(actions, ItemActions.Split, Split);
        Append(actions, ItemActions.Drop, Drop);
        return menuText.ToString();
    }

    private void Append(ItemActions actions, ItemActions action, string label)
    {
        if (!actionRules.Has(actions, action)) return;
        if (menuText.Length > 0) menuText.Append(ListSeparator);
        menuText.Append(label);
    }
}
