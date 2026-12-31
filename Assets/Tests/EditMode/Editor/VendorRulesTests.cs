using NUnit.Framework;
using UnityEngine;

public class VendorRulesTests
{
    private readonly VendorRules rules = new VendorRules();

    [Test]
    public void CheckBuy_RefusesWithoutCoinsOrRoom()
    {
        Assert.AreEqual(VendorRefusal.None, rules.CheckBuy(100, 100f, 1), "Exactly enough coins is enough.");
        Assert.AreEqual(VendorRefusal.NotEnoughCoins, rules.CheckBuy(100, 99f, 5));
        Assert.AreEqual(VendorRefusal.BagsFull, rules.CheckBuy(100, 500f, 0));
        Assert.AreEqual(VendorRefusal.NotEnoughCoins, rules.CheckBuy(100, 50f, 0), "Coins are the first thing to fix.");
    }

    [Test]
    public void CheckSell_RefusesWhenTheStackMovedOrShrank()
    {
        Item potion = ScriptableObject.CreateInstance<Item>();
        Item other = ScriptableObject.CreateInstance<Item>();

        Assert.AreEqual(VendorRefusal.None, rules.CheckSell(Stack(potion, 5), potion, 5));
        Assert.AreEqual(VendorRefusal.None, rules.CheckSell(Stack(potion, 8), potion, 5), "A stack that grew still has what was offered.");
        Assert.AreEqual(VendorRefusal.ItemGone, rules.CheckSell(Stack(potion, 3), potion, 5));
        Assert.AreEqual(VendorRefusal.ItemGone, rules.CheckSell(Stack(other, 5), potion, 5));
        Assert.AreEqual(VendorRefusal.ItemGone, rules.CheckSell(null, potion, 5));

        Object.DestroyImmediate(potion);
        Object.DestroyImmediate(other);
    }

    [Test]
    public void GetSaleValue_PaysPerItemAndNeverNegative()
    {
        Assert.AreEqual(50, rules.GetSaleValue(10, 5));
        Assert.AreEqual(0, rules.GetSaleValue(-10, 5));
        Assert.AreEqual(0, rules.GetSaleValue(10, 0));
    }

    [Test]
    public void GetRequirement_NamesLevelThenClass()
    {
        Equipment sword = ScriptableObject.CreateInstance<Equipment>();
        sword.LevelRequirement = 12;
        sword.ClassRequirement = ClassRequirement.Warrior;

        Assert.AreEqual("Requires Lv 12", rules.GetRequirement(sword, 5, "Warrior"));
        Assert.AreEqual("Warrior only", rules.GetRequirement(sword, 12, "Archer"));
        Assert.IsNull(rules.GetRequirement(sword, 12, "Warrior"));

        Item potion = ScriptableObject.CreateInstance<Item>();
        Assert.IsNull(rules.GetRequirement(potion, 1, "Archer"), "Only equipment has requirements.");

        Object.DestroyImmediate(sword);
        Object.DestroyImmediate(potion);
    }

    [Test]
    public void GetKind_ShowsSlotAndLevelForEquipment()
    {
        Equipment helm = ScriptableObject.CreateInstance<Equipment>();
        helm.equipmentType = EquipmentType.Head;
        helm.LevelRequirement = 6;
        Item potion = ScriptableObject.CreateInstance<Item>();
        potion.ItemCategory = ItemCategory.Consumable;

        Assert.AreEqual("Head - Lv 6", rules.GetKind(helm));
        Assert.AreEqual("Consumable", rules.GetKind(potion));

        Object.DestroyImmediate(helm);
        Object.DestroyImmediate(potion);
    }

    private InventorySlotData Stack(Item item, int quantity) => new InventorySlotData(item, quantity, ItemRarity.Common, ItemQuality.Normal, null);
}
