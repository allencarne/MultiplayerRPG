using NUnit.Framework;

public class NotificationStateTests
{
    [Test]
    public void StaysUntilDone_ShowsWhileAnythingWaits_EvenAfterViewing()
    {
        NotificationState points = new NotificationState(clearsWhenViewed: false);
        points.SetCount(2, isViewing: false);
        points.MarkViewed();

        Assert.IsTrue(points.IsShown, "Unspent points still need spending.");
        points.SetCount(0, isViewing: false);
        Assert.IsFalse(points.IsShown);
    }

    [Test]
    public void ClearsWhenViewed_HidesOnceViewed_UntilMoreArrives()
    {
        NotificationState mail = new NotificationState(clearsWhenViewed: true);
        mail.SetCount(2, isViewing: false);
        Assert.IsTrue(mail.IsShown);

        mail.MarkViewed();
        Assert.IsFalse(mail.IsShown);

        Assert.IsTrue(mail.SetCount(3, isViewing: false), "A third letter is news.");
        Assert.IsTrue(mail.IsShown);
    }

    [Test]
    public void ClearsWhenViewed_AfterSomeAreDealtWith_OneMoreIsStillNews()
    {
        NotificationState upgrades = new NotificationState(clearsWhenViewed: true);
        upgrades.SetCount(2, isViewing: false);
        upgrades.MarkViewed();
        upgrades.SetCount(1, isViewing: false);

        Assert.IsFalse(upgrades.IsShown);
        Assert.IsTrue(upgrades.SetCount(2, isViewing: false));
        Assert.IsTrue(upgrades.IsShown);
    }

    [Test]
    public void SetCount_IsNewsOnlyWhenItGoesUp()
    {
        NotificationState points = new NotificationState(clearsWhenViewed: false);

        Assert.IsTrue(points.SetCount(1, isViewing: false));
        Assert.IsFalse(points.SetCount(1, isViewing: false), "The same count again isn't news.");
        Assert.IsTrue(points.SetCount(3, isViewing: false));
        Assert.IsFalse(points.SetCount(2, isViewing: false), "Spending a point isn't news.");
    }

    [Test]
    public void WhileViewing_ChangesAreNeverNews_AndCountAsSeen()
    {
        NotificationState upgrades = new NotificationState(clearsWhenViewed: true);

        Assert.IsFalse(upgrades.SetCount(1, isViewing: true));
        Assert.IsFalse(upgrades.IsShown, "The player saw it arrive with the panel open.");
    }

    [Test]
    public void StaysUntilDone_ViewingStopsTheNews_ButKeepsTheBadge()
    {
        NotificationState points = new NotificationState(clearsWhenViewed: false);

        Assert.IsFalse(points.SetCount(2, isViewing: true));
        Assert.IsTrue(points.IsShown);
    }

    [Test]
    public void NegativeCounts_CountAsNone()
    {
        NotificationState points = new NotificationState(clearsWhenViewed: false);
        points.SetCount(-3, isViewing: false);

        Assert.AreEqual(0, points.Count);
        Assert.IsFalse(points.IsShown);
    }
}
