using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class ItemTooltipBuilderTests
{
    private readonly Color warning = new Color(0.9f, 0.3f, 0.3f);

    private RichTextTheme palette;
    private ItemRarityInfo rarityInfo;
    private ItemQualityInfo qualityInfo;
    private ItemTooltipBuilder builder;
    private TooltipContent content;
    private readonly List<Object> created = new List<Object>();

    private string WarningHex => ColorUtility.ToHtmlStringRGB(warning);

    [SetUp]
    public void SetUp()
    {
        palette = Create<RichTextTheme>();
        rarityInfo = Create<ItemRarityInfo>();
        rarityInfo.RareColor = Color.blue;
        qualityInfo = Create<ItemQualityInfo>();
        qualityInfo.ExcellentColor = Color.magenta;
        builder = new ItemTooltipBuilder(palette, warning);
        content = new TooltipContent();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object asset in created) Object.DestroyImmediate(asset);
        created.Clear();
    }

    [Test]
    public void Fill_TitleAndIconBackgroundUseTheRarityColour()
    {
        builder.Fill(content, Slot(Sword(10, ClassRequirement.None)), Viewer(10, "Warrior"));

        Assert.AreEqual("Iron Sword", content.Title);
        Assert.AreEqual(Color.blue, content.TitleColor);
        Assert.AreEqual(Color.blue, content.IconBackground);
        Assert.AreEqual(Color.magenta, content.IconBorder, "The border shows quality.");
    }

    [Test]
    public void Fill_EquipmentSubtitleNamesRarityQualityAndKind()
    {
        Weapon sword = Sword(1, ClassRequirement.None);
        builder.Fill(content, Slot(sword), Viewer(1, "Warrior"));

        StringAssert.Contains("Rare", content.Subtitle);
        StringAssert.Contains("Excellent", content.Subtitle);
        StringAssert.EndsWith(sword.weaponType.ToString(), content.Subtitle);
    }

    [Test]
    public void Fill_UnmetLevelShowsInTheWarningColourAndTintsTheIcon()
    {
        builder.Fill(content, Slot(Sword(10, ClassRequirement.None)), Viewer(5, "Warrior"));

        StringAssert.Contains($"<color=#{WarningHex}>Required Level: 10</color>", content.Body);
        Assert.AreEqual(warning, content.IconTint);
    }

    [Test]
    public void Fill_MetRequirementsStayPlain()
    {
        builder.Fill(content, Slot(Sword(10, ClassRequirement.Warrior)), Viewer(10, "Warrior"));

        StringAssert.Contains("Required Level: 10", content.Body);
        StringAssert.Contains("Required Class: Warrior", content.Body);
        StringAssert.DoesNotContain(WarningHex, content.Body);
        Assert.AreEqual(Color.white, content.IconTint);
    }

    [Test]
    public void Fill_WrongClassShowsInTheWarningColour()
    {
        builder.Fill(content, Slot(Sword(1, ClassRequirement.Warrior)), Viewer(20, "Archer"));

        StringAssert.Contains($"<color=#{WarningHex}>Required Class: Warrior</color>", content.Body);
    }

    [Test]
    public void Fill_NoClassRequirementIsLeftOut()
    {
        builder.Fill(content, Slot(Sword(1, ClassRequirement.None)), Viewer(1, "Warrior"));

        StringAssert.DoesNotContain("Required Class", content.Body);
    }

    [Test]
    public void Fill_WithoutStatsShowsRequirementsAsMet()
    {
        builder.Fill(content, Slot(Sword(50, ClassRequirement.Warrior)), default);

        StringAssert.DoesNotContain(WarningHex, content.Body, "Stats still loading shouldn't flash everything red.");
    }

    [Test]
    public void Fill_ListsEachModifier()
    {
        List<StatModifier> modifiers = new List<StatModifier>
        {
            new StatModifier { statType = StatType.Power, value = 12f, modType = ModType.Flat },
            new StatModifier { statType = StatType.Armor, value = 0.05f, modType = ModType.Percent },
        };
        builder.Fill(content, Slot(Sword(1, ClassRequirement.None), modifiers), Viewer(1, "Warrior"));

        StringAssert.Contains("+12", content.Body);
        StringAssert.Contains("+5%", content.Body);
    }

    [Test]
    public void Fill_ConsumableShowsItsDescriptionKindAndSellValue()
    {
        Consumable potion = Create<Consumable>();
        Setup(potion, "Potion");
        potion.ItemCategory = ItemCategory.Consumable;
        potion.Description = "  Heals a little.  ";
        potion.SellValue = 5;

        builder.Fill(content, Slot(potion), Viewer(1, "Warrior"));

        Assert.AreEqual("Heals a little.", content.Body);
        Assert.AreEqual("Consumable", content.Subtitle);
        Assert.AreEqual("5<sprite index=0>", content.Footer);
    }

    [Test]
    public void Fill_CurrencyHasNoSellValue()
    {
        Currency coins = Create<Currency>();
        Setup(coins, "Coins");
        coins.SellValue = 1;

        builder.Fill(content, Slot(coins), Viewer(1, "Warrior"));

        Assert.IsNull(content.Footer);
    }

    [Test]
    public void Fill_ClearsWhatWasShownBefore()
    {
        content.AddHint("Right Click", "Options");
        content.IconBorder = Color.red;
        Consumable potion = Create<Consumable>();
        Setup(potion, "Potion");

        builder.Fill(content, Slot(potion), Viewer(1, "Warrior"));

        Assert.AreEqual(0, content.Hints.Count);
        Assert.IsNull(content.IconBorder, "A potion has no quality border.");
    }

    private Weapon Sword(int level, ClassRequirement classRequirement)
    {
        Weapon sword = Create<Weapon>();
        Setup(sword, "Iron Sword");
        sword.ItemCategory = ItemCategory.Weapon;
        sword.LevelRequirement = level;
        sword.ClassRequirement = classRequirement;
        return sword;
    }

    private void Setup(Item item, string itemName)
    {
        item.ITEM_NAME = itemName;
        item.rarityInfo = rarityInfo;
        item.qualityInfo = qualityInfo;
    }

    private InventorySlotData Slot(Item item, List<StatModifier> modifiers = null)
    {
        return new InventorySlotData(item, 1, ItemRarity.Rare, ItemQuality.Excellent, modifiers);
    }

    private TooltipViewer Viewer(int level, string className) => new TooltipViewer(level, className, 0f);

    private T Create<T>() where T : ScriptableObject
    {
        T asset = ScriptableObject.CreateInstance<T>();
        created.Add(asset);
        return asset;
    }
}
