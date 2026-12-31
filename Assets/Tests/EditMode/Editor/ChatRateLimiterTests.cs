using NUnit.Framework;

public class ChatRateLimiterTests
{
    [Test]
    public void TrySend_AllowsABurstThenWaits()
    {
        ChatRateLimiter limiter = new ChatRateLimiter(3, 1d);

        Assert.IsTrue(limiter.TrySend(10d));
        Assert.IsTrue(limiter.TrySend(10d));
        Assert.IsTrue(limiter.TrySend(10d));
        Assert.IsFalse(limiter.TrySend(10d), "The burst is used up.");
        Assert.AreEqual(1d, limiter.SecondsUntilNext(10d), 0.0001d);

        Assert.IsFalse(limiter.TrySend(10.5d));
        Assert.IsTrue(limiter.TrySend(11d), "One message refilled after a second.");
        Assert.IsFalse(limiter.TrySend(11d));
    }

    [Test]
    public void Refill_NeverGoesAboveTheBurst()
    {
        ChatRateLimiter limiter = new ChatRateLimiter(2, 1d);
        limiter.TrySend(0d);

        Assert.AreEqual(0d, limiter.SecondsUntilNext(100d));
        Assert.IsTrue(limiter.TrySend(100d));
        Assert.IsTrue(limiter.TrySend(100d));
        Assert.IsFalse(limiter.TrySend(100d), "A long quiet spell still only allows the burst.");
    }

    [Test]
    public void ClockGoingBackwards_RefillsNothing()
    {
        ChatRateLimiter limiter = new ChatRateLimiter(1, 1d);
        Assert.IsTrue(limiter.TrySend(50d));
        Assert.IsFalse(limiter.TrySend(10d));
        Assert.IsTrue(limiter.TrySend(11.5d), "Counting goes on from the earlier time.");
    }

    [Test]
    public void ZeroRefill_MeansNoLimit()
    {
        ChatRateLimiter limiter = new ChatRateLimiter(1, 0d);
        for (int i = 0; i < 20; i++) Assert.IsTrue(limiter.TrySend(0d));
    }
}
