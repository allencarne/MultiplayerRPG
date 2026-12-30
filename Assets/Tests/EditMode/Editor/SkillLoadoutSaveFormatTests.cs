using NUnit.Framework;

public class SkillLoadoutSaveFormatTests
{
    SkillLoadoutSaveFormat format;

    [SetUp]
    public void SetUp() => format = new SkillLoadoutSaveFormat();

    [Test]
    public void FormatAndParse_RoundTrip()
    {
        int[] choices = { 0, -1, 2, 1 };
        CollectionAssert.AreEqual(choices, format.Parse(format.Format(choices)));
        Assert.AreEqual("0,-1,2,1", format.Format(choices));
    }

    [Test]
    public void Parse_ReadsBadEntriesAsNone()
    {
        CollectionAssert.AreEqual(new[] { 1, SkillLoadout.None, SkillLoadout.None, 3 }, format.Parse("1,x,-7,3"));
    }

    [Test]
    public void Parse_EmptyTextGivesNoChoices()
    {
        Assert.AreEqual(0, format.Parse("").Length);
        Assert.AreEqual(0, format.Parse(null).Length);
        Assert.AreEqual("", format.Format(new int[0]));
    }
}
