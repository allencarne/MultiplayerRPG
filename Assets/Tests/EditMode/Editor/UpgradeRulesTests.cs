using NUnit.Framework;

public class UpgradeRulesTests
{
    private readonly UpgradeRules rules = new UpgradeRules(new UpgradeCostTable(5, 3, new[] { 1, 5, 10, 15, 20 }, 2));

    [Test]
    public void GetCost_MatchesTheOldPricesOnTierSteps()
    {
        // Level 5 is tier 1: each step costs base + 1 x 4 qualities + the quality it starts from.
        UpgradeCost cost = rules.GetCost(5, ItemQuality.Normal, 2, 3);
        Assert.AreEqual((5 + 4 + 0) + (5 + 4 + 1), cost.Coins);
        Assert.AreEqual((3 + 4 + 0) + (3 + 4 + 1), cost.Materials);
        Assert.AreEqual(0, cost.MaterialIndex, "Tiers 0 and 1 share the first material.");
    }

    [Test]
    public void GetTier_UsesTheLowerStepBetweenBreakpoints()
    {
        Assert.AreEqual(1, rules.GetTier(6), "Level 6 was priced as if it had no tier before.");
        Assert.AreEqual(2, rules.GetTier(10));
        Assert.AreEqual(0, rules.GetTier(0), "Below the first breakpoint is the first tier.");
        Assert.AreEqual(4, rules.GetTier(99), "Above the last breakpoint is the last tier.");
    }

    [Test]
    public void GetMaterialIndex_NeverRunsPastTheList()
    {
        Assert.AreEqual(1, rules.GetMaterialIndex(2, 3));
        Assert.AreEqual(2, rules.GetMaterialIndex(16, 3), "A high tier used to throw IndexOutOfRange.");
        Assert.AreEqual(-1, rules.GetMaterialIndex(0, 0));
    }

    [Test]
    public void GetCost_StopsAtMaxQuality()
    {
        UpgradeCost oneStep = rules.GetCost(1, ItemQuality.Great, 1, 1);
        UpgradeCost tooMany = rules.GetCost(1, ItemQuality.Great, 3, 1);
        Assert.AreEqual(oneStep.Coins, tooMany.Coins, "Great can only go one more step, to Excellent.");
        Assert.AreEqual(0, rules.GetStepsLeft(ItemQuality.Excellent));
    }

    [Test]
    public void Check_NamesWhatIsMissing()
    {
        UpgradeCost cost = new UpgradeCost(10, 5, 0);
        Assert.AreEqual(UpgradeRefusal.None, rules.Check(ItemQuality.Normal, 1, cost, 10f, 5));
        Assert.AreEqual(UpgradeRefusal.NothingStaged, rules.Check(ItemQuality.Normal, 0, cost, 10f, 5));
        Assert.AreEqual(UpgradeRefusal.MaxQuality, rules.Check(ItemQuality.Excellent, 0, cost, 10f, 5));
        Assert.AreEqual(UpgradeRefusal.NotEnoughCoins, rules.Check(ItemQuality.Normal, 1, cost, 9f, 5));
        Assert.AreEqual(UpgradeRefusal.NotEnoughMaterials, rules.Check(ItemQuality.Normal, 1, cost, 10f, 4));
    }

    [Test]
    public void FormatValue_ShowsPercentagesAsPercent()
    {
        Assert.AreEqual("12.5%", rules.FormatValue(ModType.Percent, 0.125f));
        Assert.AreEqual("12", rules.FormatValue(ModType.Flat, 12f));
    }
}
