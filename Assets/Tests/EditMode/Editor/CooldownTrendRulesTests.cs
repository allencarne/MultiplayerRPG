using NUnit.Framework;

public class CooldownTrendRulesTests
{
    private const float BaseRecharge = 1f;
    private const float StackValue = 0.1f; // SO_Buff_Alacrity and SO_Debuff_Impede: 10% of base per stack.

    private readonly CooldownTrendRules rules = new CooldownTrendRules();

    [Test]
    public void Compare_FasterSlowerOrEqual()
    {
        Assert.AreEqual(CooldownTrend.Boosted, rules.Compare(1.1f, 1f));
        Assert.AreEqual(CooldownTrend.Slowed, rules.Compare(0.9f, 1f));
        Assert.AreEqual(CooldownTrend.Normal, rules.Compare(1f, 1f));
    }

    [Test]
    public void Compare_IgnoresFloatNoise()
    {
        Assert.AreEqual(CooldownTrend.Normal, rules.Compare(1.0000001f, 1f));
    }

    [Test]
    public void NoEffects_IsNormal()
    {
        Assert.AreEqual(CooldownTrend.Normal, TrendWith(alacrity: 0, impede: 0));
    }

    [Test]
    public void Alacrity_IsBoosted()
    {
        Assert.AreEqual(CooldownTrend.Boosted, TrendWith(alacrity: 1, impede: 0));
    }

    [Test]
    public void Impede_IsSlowed()
    {
        Assert.AreEqual(CooldownTrend.Slowed, TrendWith(alacrity: 0, impede: 1));
    }

    [Test]
    public void OneOfEach_CancelOut()
    {
        Assert.AreEqual(CooldownTrend.Normal, TrendWith(alacrity: 1, impede: 1));
        Assert.AreEqual(CooldownTrend.Normal, TrendWith(alacrity: 3, impede: 3));
    }

    [Test]
    public void MoreStacksWin()
    {
        Assert.AreEqual(CooldownTrend.Boosted, TrendWith(alacrity: 3, impede: 2));
        Assert.AreEqual(CooldownTrend.Slowed, TrendWith(alacrity: 1, impede: 2));
    }

    [Test]
    public void GearAlone_IsNormal()
    {
        StatBlock block = BlockWithGear();
        Assert.AreEqual(CooldownTrend.Normal, Trend(block));
    }

    [Test]
    public void GetTotalFrom_CountsOnlyThatSource()
    {
        StatBlock block = BlockWithGear();
        Add(block, ModSource.Buff, StackValue * BaseRecharge);
        Assert.AreEqual(1.2f, block.GetTotalFrom(StatType.Recharge, ModSource.Equipment), 0.0001f);
        Assert.AreEqual(1.32f, block.GetTotal(StatType.Recharge), 0.0001f);
    }

    // Alacrity and impede are Percent Of Base effects, which StatusStatModifier turns into flat
    // modifiers tagged Buff or Debuff, one per stack count.
    private CooldownTrend TrendWith(int alacrity, int impede)
    {
        StatBlock block = BlockWithGear();
        if (alacrity > 0) Add(block, ModSource.Buff, StackValue * alacrity * BaseRecharge);
        if (impede > 0) Add(block, ModSource.Debuff, -StackValue * impede * BaseRecharge);
        return Trend(block);
    }

    private CooldownTrend Trend(StatBlock block)
    {
        return rules.Compare(block.GetTotal(StatType.Recharge), block.GetTotalFrom(StatType.Recharge, ModSource.Equipment));
    }

    // Gear with a 20% Recharge roll, so the comparison isn't against the bare base.
    private StatBlock BlockWithGear()
    {
        StatBlock block = new StatBlock();
        block.SetBase(StatType.Recharge, BaseRecharge);
        block.AddModifier(new StatModifier { statType = StatType.Recharge, source = ModSource.Equipment, modType = ModType.Percent, value = 0.2f });
        return block;
    }

    private void Add(StatBlock block, ModSource source, float value)
    {
        block.AddModifier(new StatModifier { statType = StatType.Recharge, source = source, modType = ModType.Flat, value = value });
    }
}
