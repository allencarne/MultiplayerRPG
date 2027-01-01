using NUnit.Framework;

public class NotificationCalloutQueueTests
{
    private const string Points = "points";
    private const string Talents = "talents";
    private const string Gear = "gear";

    private NotificationCalloutQueue<string> CreateQueue()
    {
        return new NotificationCalloutQueue<string>(showSeconds: 4f, hurriedSeconds: 2f, gapSeconds: 0.5f);
    }

    [Test]
    public void FirstCallout_ShowsOnTheNextAdvance()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);

        Assert.IsTrue(queue.Advance(0.01f));
        Assert.AreEqual(Points, queue.Current);
    }

    [Test]
    public void Callout_EndsAfterItsTime_ThenWaitsTheGap()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Advance(0.01f);
        queue.Add(Talents);
        queue.Advance(0f);

        Assert.IsTrue(queue.Advance(2.1f), "Hurried to 2 seconds, since another waits.");
        Assert.IsNull(queue.Current);
        Assert.IsFalse(queue.Advance(0.3f), "Still in the gap.");
        Assert.IsTrue(queue.Advance(0.3f));
        Assert.AreEqual(Talents, queue.Current);
    }

    [Test]
    public void AloneInTheQueue_ShowsForTheFullTime()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Advance(0.01f);

        Assert.IsFalse(queue.Advance(3.5f));
        Assert.AreEqual(Points, queue.Current);
        Assert.IsTrue(queue.Advance(0.6f));
    }

    [Test]
    public void SameItemTwice_IsQueuedOnce()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Add(Points);

        Assert.AreEqual(1, queue.WaitingCount);
    }

    [Test]
    public void AddingTheOneShowing_KeepsItUpLonger()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Advance(0.01f);
        queue.Advance(3f);
        queue.Add(Points);

        Assert.AreEqual(0, queue.WaitingCount);
        Assert.IsFalse(queue.Advance(3f), "The timer started again.");
        Assert.AreEqual(Points, queue.Current);
    }

    [Test]
    public void RemovingTheOneShowing_EndsIt_AndReportsTheChange()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Advance(0.01f);
        queue.Remove(Points);

        Assert.IsNull(queue.Current);
        Assert.IsTrue(queue.Advance(0.01f));
    }

    [Test]
    public void RemovingOneWaiting_DropsIt()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Add(Gear);
        queue.Remove(Gear);

        Assert.AreEqual(1, queue.WaitingCount);
    }

    [Test]
    public void LevelUp_ShowsEachInTurn()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Add(Talents);
        queue.Add(Gear);

        int shown = 0;
        string last = null;
        for (int frame = 0; frame < 1200; frame++)
        {
            queue.Advance(1f / 60f);
            if (queue.Current != null && queue.Current != last) shown++;
            last = queue.Current;
        }

        Assert.AreEqual(3, shown);
        Assert.IsNull(queue.Current, "All done within twenty seconds.");
    }

    [Test]
    public void Clear_EndsEverything()
    {
        NotificationCalloutQueue<string> queue = CreateQueue();
        queue.Add(Points);
        queue.Add(Gear);
        queue.Advance(0.01f);
        queue.Clear();

        Assert.IsNull(queue.Current);
        Assert.AreEqual(0, queue.WaitingCount);
        Assert.IsTrue(queue.Advance(0.01f));
    }
}
