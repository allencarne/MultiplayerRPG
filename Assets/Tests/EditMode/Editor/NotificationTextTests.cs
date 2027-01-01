using NUnit.Framework;

public class NotificationTextTests
{
    private readonly NotificationText text = new NotificationText(maxBadgeCount: 9);

    [Test]
    public void BadgeLabel_ShowsTheCount()
    {
        Assert.AreEqual("3", text.BadgeLabel(3, showsCount: true));
    }

    [Test]
    public void BadgeLabel_CapsBigCounts()
    {
        Assert.AreEqual("9", text.BadgeLabel(9, showsCount: true));
        Assert.AreEqual("9+", text.BadgeLabel(12, showsCount: true));
    }

    [Test]
    public void BadgeLabel_WithoutCounts_ShowsTheAttentionMark()
    {
        Assert.AreEqual(NotificationText.AttentionMark, text.BadgeLabel(5, showsCount: false));
    }

    [Test]
    public void Message_PicksSingularOrPlural()
    {
        Assert.AreEqual("1 attribute point to spend", text.Message("{0} attribute point to spend", "{0} attribute points to spend", 1));
        Assert.AreEqual("3 attribute points to spend", text.Message("{0} attribute point to spend", "{0} attribute points to spend", 3));
    }

    [Test]
    public void Message_NoPlural_UsesTheSingular()
    {
        Assert.AreEqual("Gear upgrade in your bags", text.Message("Gear upgrade in your bags", null, 4));
    }

    [Test]
    public void Message_ColoursTheCount()
    {
        Assert.AreEqual("<color=#FFD84D>2</color> new letters", text.Message("{0} new letter", "{0} new letters", 2, "FFD84D"));
    }

    [Test]
    public void Message_NothingWritten_IsEmpty()
    {
        Assert.AreEqual(string.Empty, text.Message(null, null, 2));
    }
}
