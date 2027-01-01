using System.Globalization;
using NUnit.Framework;

public class ExperienceProgressRulesTests
{
    private readonly ExperienceProgressRules rules = new ExperienceProgressRules();

    [Test]
    public void ToProgress_IsLevelPlusFraction()
    {
        Assert.AreEqual(4.25f, rules.ToProgress(4, 25f, 100f), 0.0001f);
        Assert.AreEqual(1f, rules.ToProgress(1, 0f, 100f), 0.0001f);
    }

    [Test]
    public void ToProgress_FullAtOrPastTheRequirement_NeverIntoTheNextLevel()
    {
        // The server levels up in the same update, so 120 / 100 is only ever a passing state.
        Assert.AreEqual(5f, rules.ToProgress(4, 100f, 100f), 0.0001f);
        Assert.AreEqual(5f, rules.ToProgress(4, 120f, 100f), 0.0001f);
    }

    [Test]
    public void ToProgress_RequirementNotSetYet_ShowsAnEmptyBar()
    {
        Assert.AreEqual(3f, rules.ToProgress(3, 50f, 0f), 0.0001f);
    }

    [Test]
    public void ToProgress_NegativeExperience_ShowsEmpty()
    {
        Assert.AreEqual(3f, rules.ToProgress(3, -10f, 100f), 0.0001f);
    }

    [Test]
    public void FormatAmount_ShowsCurrentRequiredAndPercent()
    {
        Assert.AreEqual("340 / 1,000 EXP (34%)", rules.FormatAmount(340f, 1000f, CultureInfo.InvariantCulture));
    }

    [Test]
    public void FormatAmount_NeverRoundsUpTo100BeforeTheLevel()
    {
        Assert.AreEqual("999 / 1,000 EXP (99%)", rules.FormatAmount(999f, 1000f, CultureInfo.InvariantCulture));
    }

    [Test]
    public void FormatAmount_RequirementNotSetYet_ShowsJustTheAmount()
    {
        Assert.AreEqual("50 EXP", rules.FormatAmount(50f, 0f, CultureInfo.InvariantCulture));
    }
}
