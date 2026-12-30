using NUnit.Framework;

public class StatValueFormatterTests
{
    const string Gear = "<color=" + StatValueFormatter.GearColor + ">";
    const string Buff = "<color=" + StatValueFormatter.BuffColor + ">";
    const string Base = "<color=" + StatValueFormatter.BaseColor + ">";

    readonly StatValueFormatter formatter = new StatValueFormatter();

    StatBreakdown Breakdown(float total, float baseValue, float gearFlat = 0f, float gearPercent = 0f, float buffFlat = 0f) =>
        new StatBreakdown(total, baseValue, gearFlat, gearPercent, buffFlat, 0f, 0f, 0f);

    [Test]
    public void FormatValue_NoModifiers_IsJustTheTotal()
    {
        Assert.AreEqual("4", formatter.FormatValue(Breakdown(4f, 4f), true));
    }

    [Test]
    public void FormatValue_ShowsBaseAndColouredModifiers()
    {
        string text = formatter.FormatValue(Breakdown(6f, 3f, gearFlat: 1f, buffFlat: 2f), true);

        Assert.AreEqual($"6 ({Base}3</color> {Gear}+1</color> {Buff}+2</color>)", text);
    }

    [Test]
    public void FormatValue_PercentModifiers_ShownOnlyWhenAsked()
    {
        StatBreakdown breakdown = Breakdown(110f, 100f, gearPercent: 0.1f);

        Assert.AreEqual($"110 ({Base}100</color> {Gear}+10%</color>)", formatter.FormatValue(breakdown, true));
        Assert.AreEqual("110", formatter.FormatValue(breakdown, false));
    }

    [Test]
    public void FormatBreakdown_SkipsSourcesThatAreZero()
    {
        string text = formatter.FormatBreakdown(Breakdown(4f, 3f, gearFlat: 1f), true);

        StringAssert.Contains("Gear", text);
        StringAssert.DoesNotContain("Buffs", text);
        StringAssert.DoesNotContain("Debuffs", text);
        StringAssert.Contains("Total", text);
    }

    [Test]
    public void FormatPerPoint_ShowsTheSignedAmount()
    {
        Assert.AreEqual("+1 per point", formatter.FormatPerPoint(1f));
    }

    [Test]
    public void FormatPerPoint_AddsWhatIsWaitingToApply()
    {
        string text = formatter.FormatPerPoint(5f, 2);

        StringAssert.StartsWith("+5 per point\n", text);
        StringAssert.Contains("+10 waiting to apply", text);
    }
}
