using NUnit.Framework;
using UnityEngine;

public class ItemHintRulesTests
{
    private readonly ItemHintRules rules = new ItemHintRules();

    [Test]
    public void ForBagItem_NoItemHasNoHints()
    {
        Assert.IsTrue(rules.ForBagItem(null, true, true).Get(0).IsEmpty);
    }

    [Test]
    public void ForBagItem_WeaponEquipsMovesAndListsItsMenu()
    {
        Weapon sword = ScriptableObject.CreateInstance<Weapon>();
        sword.ItemCategory = ItemCategory.Weapon;

        TooltipActionSet hints = rules.ForBagItem(sword, false, false);

        AssertHint(hints.Get(0), TooltipControl.LeftClick, ItemHintRules.Equip);
        AssertHint(hints.Get(1), TooltipControl.Drag, ItemHintRules.Move);
        AssertHint(hints.Get(2), TooltipControl.RightClick, ItemHintRules.Drop);

        Object.DestroyImmediate(sword);
    }

    [Test]
    public void ForBagItem_MenuPutsTheShopAndRefinerFirst()
    {
        Weapon sword = ScriptableObject.CreateInstance<Weapon>();
        sword.ItemCategory = ItemCategory.Weapon;

        AssertHint(rules.ForBagItem(sword, true, true).Get(2), TooltipControl.RightClick, "Upgrade, Sell, Drop");

        Object.DestroyImmediate(sword);
    }

    [Test]
    public void ForBagItem_CollectableHasNoClickButCanBeSplit()
    {
        Collectable shell = ScriptableObject.CreateInstance<Collectable>();
        shell.ItemCategory = ItemCategory.Collectable;
        shell.IsStackable = true;

        TooltipActionSet hints = rules.ForBagItem(shell, true, false);

        Assert.IsTrue(hints.Get(0).IsEmpty);
        AssertHint(hints.Get(2), TooltipControl.RightClick, "Sell, Split, Drop");

        Object.DestroyImmediate(shell);
    }

    [Test]
    public void ForEquippedItem_ClickUnequips()
    {
        Weapon sword = ScriptableObject.CreateInstance<Weapon>();

        TooltipActionSet hints = rules.ForEquippedItem(sword);

        AssertHint(hints.Get(0), TooltipControl.LeftClick, ItemHintRules.Unequip);
        Assert.IsTrue(hints.Get(1).IsEmpty);

        Object.DestroyImmediate(sword);
    }

    private void AssertHint(TooltipAction hint, TooltipControl control, string action)
    {
        Assert.AreEqual(control, hint.Control);
        Assert.AreEqual(action, hint.Action);
    }
}
