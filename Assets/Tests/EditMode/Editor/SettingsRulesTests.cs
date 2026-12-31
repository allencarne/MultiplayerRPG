using NUnit.Framework;

public class SettingsRulesTests
{
    private readonly SettingsRules rules = new SettingsRules();

    [Test]
    public void SnapSlider_KeepsTheValueInRangeAndOnItsStep()
    {
        Assert.AreEqual(1.2f, rules.SnapSlider(1.23f, 0.8f, 1.6f, 0.1f), 0.0001f);
        Assert.AreEqual(0.8f, rules.SnapSlider(0.1f, 0.8f, 1.6f, 0.1f), 0.0001f);
        Assert.AreEqual(1.6f, rules.SnapSlider(3f, 0.8f, 1.6f, 0.1f), 0.0001f);
    }

    [Test]
    public void SnapSlider_WithNoStepOnlyClamps()
    {
        Assert.AreEqual(0.537f, rules.SnapSlider(0.537f, 0f, 1f, 0f), 0.0001f);
    }

    [Test]
    public void SnapSlider_NeverPassesMaxWhenTheRangeIsNotWholeSteps()
    {
        Assert.LessOrEqual(rules.SnapSlider(0.99f, 0f, 1f, 0.3f), 1f);
    }

    [Test]
    public void ClampChoice_HandlesOptionsThatWereRemoved()
    {
        Assert.AreEqual(2, rules.ClampChoice(5, 3), "A saved choice past the end falls back to the last option.");
        Assert.AreEqual(0, rules.ClampChoice(-1, 3));
        Assert.AreEqual(0, rules.ClampChoice(2, 0));
    }

    [Test]
    public void FormatValue_UsesTheFormatOrFallsBack()
    {
        Assert.AreEqual("1.2x", rules.FormatValue(1.2f, "{0:0.0}x"));
        Assert.AreEqual("0.5", rules.FormatValue(0.5f, "{1}"), "A broken format shows the plain number.");
        Assert.AreEqual("0.5", rules.FormatValue(0.5f, null));
    }
}
