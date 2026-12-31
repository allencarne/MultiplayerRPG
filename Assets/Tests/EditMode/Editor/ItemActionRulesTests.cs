using NUnit.Framework;
using UnityEngine;

public class ItemActionRulesTests
{
    private readonly ItemActionRules rules = new ItemActionRules();

    [Test]
    public void GetActions_NoItemOffersNothing()
    {
        Assert.AreEqual(ItemActions.None, rules.GetActions(null, true, true));
    }

    [Test]
    public void GetActions_StackedConsumableCanBeUsedSplitAndDropped()
    {
        Consumable potion = ScriptableObject.CreateInstance<Consumable>();
        potion.IsStackable = true;

        Assert.AreEqual(ItemActions.Use | ItemActions.Split | ItemActions.Drop, rules.GetActions(potion, false, false));

        Object.DestroyImmediate(potion);
    }

    [Test]
    public void GetActions_EquipmentNeverSplitsAndUpgradesOnlyAtARefiner()
    {
        Weapon sword = ScriptableObject.CreateInstance<Weapon>();
        sword.IsStackable = true;
        sword.ItemCategory = ItemCategory.Weapon;

        Assert.AreEqual(ItemActions.Use | ItemActions.Drop, rules.GetActions(sword, false, false));
        Assert.AreEqual(ItemActions.Use | ItemActions.Drop | ItemActions.Sell | ItemActions.Upgrade, rules.GetActions(sword, true, true));

        Object.DestroyImmediate(sword);
    }

    [Test]
    public void GetActions_CollectableCanBeSoldButNotUsedOrUpgraded()
    {
        Collectable shell = ScriptableObject.CreateInstance<Collectable>();
        shell.ItemCategory = ItemCategory.Collectable;

        Assert.AreEqual(ItemActions.Drop | ItemActions.Sell, rules.GetActions(shell, true, true));

        Object.DestroyImmediate(shell);
    }

    [Test]
    public void Has_ChecksOneAction()
    {
        ItemActions actions = ItemActions.Use | ItemActions.Drop;
        Assert.IsTrue(rules.Has(actions, ItemActions.Use));
        Assert.IsFalse(rules.Has(actions, ItemActions.Sell));
    }
}
