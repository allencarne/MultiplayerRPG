using NUnit.Framework;

public class CooldownTextTests
{
    [Test]
    public void NothingLeft_IsEmpty()
    {
        CooldownText text = new CooldownText();
        Assert.AreEqual(string.Empty, text.Format(0f));
        Assert.AreEqual(string.Empty, text.Format(-1f));
    }

    [Test]
    public void UnderTenSeconds_ShowsTenths_RoundedUp()
    {
        CooldownText text = new CooldownText();
        Assert.AreEqual("4.2", text.Format(4.2f));
        Assert.AreEqual("4.2", text.Format(4.15f));
        Assert.AreEqual("0.1", text.Format(0.01f));
    }

    [Test]
    public void TenSecondsAndUp_ShowsWholeSeconds_RoundedUp()
    {
        CooldownText text = new CooldownText();
        Assert.AreEqual("10", text.Format(9.96f));
        Assert.AreEqual("12", text.Format(11.2f));
        Assert.AreEqual("59", text.Format(58.5f));
    }

    [Test]
    public void AMinuteAndUp_ShowsMinutesAndSeconds()
    {
        CooldownText text = new CooldownText();
        Assert.AreEqual("1:00", text.Format(59.5f));
        Assert.AreEqual("1:05", text.Format(64.2f));
        Assert.AreEqual("10:00", text.Format(600f));
    }

    [Test]
    public void ZeroThreshold_NeverShowsTenths()
    {
        CooldownText text = new CooldownText(tenthsBelowSeconds: 0f);
        Assert.AreEqual("5", text.Format(4.2f));
    }

    [Test]
    public void SameNumberOnScreen_ReturnsTheSameString()
    {
        CooldownText text = new CooldownText();
        string first = text.Format(12.9f);
        Assert.AreSame(first, text.Format(12.1f));
        Assert.AreNotSame(first, text.Format(11.9f));
    }
}
