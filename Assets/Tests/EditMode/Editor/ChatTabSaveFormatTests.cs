using System.Collections.Generic;
using NUnit.Framework;

public class ChatTabSaveFormatTests
{
    private readonly ChatTabSaveFormat format = new ChatTabSaveFormat();

    [Test]
    public void FormatThenParse_GivesTheSameTabs()
    {
        ChatTab general = new ChatTab("General");
        general.SetShown(ChatCategory.Say, true);
        general.SetShown(ChatCategory.Whisper, true);
        general.SetShown(ChatCategory.Error, true);
        ChatTab empty = new ChatTab("Quiet");

        string saved = format.Format(new List<ChatTab> { general, empty });
        Assert.AreEqual("1|General=Say,Whisper,Error;Quiet=", saved);

        List<ChatTab> loaded = format.Parse(saved);
        Assert.AreEqual(2, loaded.Count);
        Assert.AreEqual("General", loaded[0].Name);
        Assert.IsTrue(loaded[0].Shows(ChatCategory.Whisper));
        Assert.IsTrue(loaded[0].Shows(ChatCategory.Error));
        Assert.IsFalse(loaded[0].Shows(ChatCategory.World));
        Assert.AreEqual("Quiet", loaded[1].Name);
        Assert.IsFalse(loaded[1].ShowsAnything);
    }

    [Test]
    public void Parse_SkipsUnknownCategoriesAndBrokenTabs()
    {
        List<ChatTab> loaded = format.Parse("1|Mine=Say,Dancing,3,Loot;=Say;NoEquals;Last=World");

        Assert.AreEqual(2, loaded.Count);
        Assert.AreEqual("Mine", loaded[0].Name);
        Assert.IsTrue(loaded[0].Shows(ChatCategory.Say));
        Assert.IsTrue(loaded[0].Shows(ChatCategory.Loot));
        Assert.IsFalse(loaded[0].Shows(ChatCategory.Party), "Numbers aren't read as categories.");
        Assert.AreEqual("Last", loaded[1].Name);
    }

    [Test]
    public void Parse_GivesNothingForNoSaveOrAnotherVersion()
    {
        Assert.AreEqual(0, format.Parse(null).Count);
        Assert.AreEqual(0, format.Parse("").Count);
        Assert.AreEqual(0, format.Parse("General=Say").Count, "No version.");
        Assert.AreEqual(0, format.Parse("2|General=Say").Count, "A newer version isn't guessed at.");
        Assert.AreEqual(0, format.Parse("x|General=Say").Count);
    }

    [Test]
    public void Parse_KeepsAtMostMaxTabs()
    {
        string saved = "1|A=Say;B=Say;C=Say;D=Say;E=Say;F=Say;G=Say;H=Say";
        Assert.AreEqual(ChatTabSet.MaxTabs, format.Parse(saved).Count);
    }
}
