using NUnit.Framework;

public class SkillCooldownsTests
{
    private const ActiveSkillData.SkillType Offensive = ActiveSkillData.SkillType.Offensive;
    private const ActiveSkillData.SkillType Ultimate = ActiveSkillData.SkillType.Ultimate;

    [Test]
    public void NewSkills_AreReady()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        Assert.IsTrue(cooldowns.IsReady(Offensive));
        Assert.AreEqual(0f, cooldowns.FractionLeft(Offensive));
    }

    [Test]
    public void AtNormalRate_CountsPlainSeconds()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        cooldowns.Start(Offensive, 10f);
        cooldowns.Tick(4f, 1f);
        Assert.IsFalse(cooldowns.IsReady(Offensive));
        Assert.AreEqual(6f, cooldowns.SecondsLeft(Offensive, 1f), 0.0001f);
        Assert.AreEqual(0.6f, cooldowns.FractionLeft(Offensive), 0.0001f);
        Assert.AreEqual(10f, cooldowns.DurationOf(Offensive));
    }

    [Test]
    public void AlacrityGainedMidway_ShortensTheRest()
    {
        // 40 s skill: 20 s at the normal rate, then 25% faster, finishes 4 s early.
        SkillCooldowns cooldowns = new SkillCooldowns();
        cooldowns.Start(Ultimate, 40f);
        cooldowns.Tick(20f, 1f);
        Assert.AreEqual(16f, cooldowns.SecondsLeft(Ultimate, 1.25f), 0.0001f);

        cooldowns.Tick(15.9f, 1.25f);
        Assert.IsFalse(cooldowns.IsReady(Ultimate));
        cooldowns.Tick(0.2f, 1.25f);
        Assert.IsTrue(cooldowns.IsReady(Ultimate));
    }

    [Test]
    public void Impede_SlowsItDown()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        cooldowns.Start(Offensive, 10f);
        cooldowns.Tick(10f, 0.8f);
        Assert.IsFalse(cooldowns.IsReady(Offensive));
        Assert.AreEqual(2.5f, cooldowns.SecondsLeft(Offensive, 0.8f), 0.0001f);
    }

    [Test]
    public void SameAsTheOldFormula_WhenTheRateNeverChanges()
    {
        // The old coroutine waited cooldown / TotalCDR seconds.
        SkillCooldowns cooldowns = new SkillCooldowns();
        cooldowns.Start(Offensive, 12f);
        Assert.AreEqual(12f / 1.5f, cooldowns.SecondsLeft(Offensive, 1.5f), 0.0001f);
    }

    [Test]
    public void ZeroOrNegativeRate_StillProgresses()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        cooldowns.Start(Offensive, 1f);
        cooldowns.Tick(1f, -3f);
        Assert.AreEqual(1f - SkillCooldowns.MinimumRate, cooldowns.FractionLeft(Offensive), 0.0001f);
    }

    [Test]
    public void Finished_RaisedOnceWhenItRunsOut()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        int finished = 0;
        cooldowns.Finished += type => { if (type == Offensive) finished++; };
        cooldowns.Start(Offensive, 1f);
        cooldowns.Tick(0.5f, 1f);
        Assert.AreEqual(0, finished);
        cooldowns.Tick(0.6f, 1f);
        cooldowns.Tick(1f, 1f);
        Assert.AreEqual(1, finished);
    }

    [Test]
    public void Started_RaisedForRealCooldownsOnly()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        int started = 0;
        cooldowns.Started += type => started++;
        cooldowns.Start(Offensive, 0f);
        Assert.AreEqual(0, started);
        Assert.IsTrue(cooldowns.IsReady(Offensive));
        cooldowns.Start(Offensive, 3f);
        Assert.AreEqual(1, started);
    }

    [Test]
    public void SlotsAreIndependent_AndClearReadiesAll()
    {
        SkillCooldowns cooldowns = new SkillCooldowns();
        cooldowns.Start(Offensive, 5f);
        Assert.IsTrue(cooldowns.IsReady(Ultimate));
        cooldowns.Clear();
        Assert.IsTrue(cooldowns.IsReady(Offensive));
    }
}
