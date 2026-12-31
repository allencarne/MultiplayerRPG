using NUnit.Framework;

public class ChatBubbleRulesTests
{
    [Test]
    public void ShowsBubble_OnlyForSay()
    {
        ChatBubbleRules rules = new ChatBubbleRules();

        Assert.IsTrue(rules.ShowsBubble(ChatCategory.Say));
        Assert.IsFalse(rules.ShowsBubble(ChatCategory.World));
        Assert.IsFalse(rules.ShowsBubble(ChatCategory.Whisper));
        Assert.IsFalse(rules.ShowsBubble(ChatCategory.System));
    }

    [Test]
    public void DisplaySeconds_GrowsWithLength_UpToTheCap()
    {
        ChatBubbleRules rules = new ChatBubbleRules(baseSeconds: 3f, secondsPerCharacter: 0.1f, maxSeconds: 8f);

        Assert.AreEqual(3f, rules.DisplaySeconds(string.Empty), 0.0001f);
        Assert.AreEqual(3f, rules.DisplaySeconds(null), 0.0001f);
        Assert.AreEqual(4f, rules.DisplaySeconds(new string('a', 10)), 0.0001f);
        Assert.AreEqual(8f, rules.DisplaySeconds(new string('a', 500)), 0.0001f, "Long messages stop at the cap.");
    }

    [Test]
    public void DisplaySeconds_CapNeverBelowTheBase()
    {
        ChatBubbleRules rules = new ChatBubbleRules(baseSeconds: 5f, maxSeconds: 2f);
        Assert.AreEqual(5f, rules.DisplaySeconds("hi"), 0.0001f, "A cap set below the base is raised to the base.");
    }

    [Test]
    public void Shorten_KeepsTextThatFits()
    {
        ChatBubbleRules rules = new ChatBubbleRules(maxCharacters: 20);
        string text = "Hello there";

        Assert.AreSame(text, rules.Shorten(text));
        Assert.AreEqual(string.Empty, rules.Shorten(null));
    }

    [Test]
    public void Shorten_CutsAtAWordBreak_WithAnEllipsis()
    {
        ChatBubbleRules rules = new ChatBubbleRules(maxCharacters: 20);
        string shortened = rules.Shorten("Anyone up for the swarm event at the beach?");

        Assert.AreEqual("Anyone up for the" + ChatBubbleRules.Ellipsis, shortened);
        Assert.LessOrEqual(shortened.Length, 20);
    }

    [Test]
    public void Shorten_CutsMidWord_WhenTheOnlyBreakIsTooEarly()
    {
        ChatBubbleRules rules = new ChatBubbleRules(maxCharacters: 10);
        string shortened = rules.Shorten("Hi supercalifragilistic");

        Assert.AreEqual("Hi superc" + ChatBubbleRules.Ellipsis, shortened, "Cutting after \"Hi\" would lose too much.");
    }

    [Test]
    public void Shorten_NeverSplitsAnEmoji()
    {
        ChatBubbleRules rules = new ChatBubbleRules(maxCharacters: 6);
        // Four letters, then an emoji (two chars) that the cut would land inside.
        string shortened = rules.Shorten("abcd\U0001F600efgh");

        Assert.AreEqual("abcd" + ChatBubbleRules.Ellipsis, shortened);
    }

    [Test]
    public void BubbleWidth_AddsPadding_WithinTheLimits()
    {
        ChatBubbleRules rules = new ChatBubbleRules(minWidth: 16f, maxWidth: 80f, padding: 3f);

        Assert.AreEqual(16f, rules.BubbleWidth(2f), 0.0001f, "Short text still gets the narrowest bubble.");
        Assert.AreEqual(46f, rules.BubbleWidth(40f), 0.0001f);
        Assert.AreEqual(80f, rules.BubbleWidth(300f), 0.0001f, "Long text wraps instead of widening.");
        Assert.AreEqual(16f, rules.BubbleWidth(-5f), 0.0001f);
    }
}
