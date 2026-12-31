using NUnit.Framework;

public class ChatTextRulesTests
{
    private readonly ChatTextRules rules = new ChatTextRules();

    [Test]
    public void CleanPlayerText_TrimsDropsControlsAndCuts()
    {
        Assert.AreEqual("hello world", rules.CleanPlayerText("  hello\n world\t "));
        Assert.AreEqual(string.Empty, rules.CleanPlayerText(null));
        Assert.AreEqual(string.Empty, rules.CleanPlayerText(" \n "));
        Assert.AreEqual("abcde", rules.CleanPlayerText("abcdefgh", 5));
        Assert.AreEqual(ChatTextRules.MaxMessageLength, rules.CleanPlayerText(new string('x', 500)).Length);
    }

    [Test]
    public void CleanPlayerText_NeverCutsAnEmojiInHalf()
    {
        string smile = "\uD83D\uDE00";
        Assert.AreEqual("ab", rules.CleanPlayerText("ab" + smile, 3));
        Assert.AreEqual("ab" + smile, rules.CleanPlayerText("ab" + smile, 4));
    }

    [Test]
    public void EscapeRichText_StopsTagsFromWorking()
    {
        string escaped = rules.EscapeRichText("<color=red>hi</color>");
        Assert.IsFalse(escaped.Contains("<color"), "The tag no longer starts with <color.");
        Assert.AreEqual("<color=red>hi</color>", escaped.Replace("\u200B", string.Empty), "It still reads the same.");
        Assert.AreEqual("no tags", rules.EscapeRichText("no tags"));
        Assert.AreEqual(string.Empty, rules.EscapeRichText(null));
    }

    [Test]
    public void ToLinkId_RemovesWhatWouldEndTheLinkTag()
    {
        Assert.AreEqual("Mira", rules.ToLinkId("Mira"));
        Assert.AreEqual("Big Bob", rules.ToLinkId("Big Bob"));
        Assert.AreEqual("xcolor=red", rules.ToLinkId("x\"><color=red>"));
    }
}
