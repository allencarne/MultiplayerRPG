using NUnit.Framework;

public class AttributeAllocationTests
{
    AttributeAllocation allocation;

    [SetUp]
    public void SetUp() => allocation = new AttributeAllocation();

    [Test]
    public void TryAdd_StopsAtAvailablePoints()
    {
        Assert.IsTrue(allocation.TryAdd(StatType.Power, 2));
        Assert.IsTrue(allocation.TryAdd(StatType.Health, 2));
        Assert.IsFalse(allocation.TryAdd(StatType.Power, 2));

        Assert.AreEqual(1, allocation.GetPending(StatType.Power));
        Assert.AreEqual(1, allocation.GetPending(StatType.Health));
        Assert.AreEqual(2, allocation.TotalPending);
        Assert.AreEqual(0, allocation.GetRemaining(2));
    }

    [Test]
    public void TryRemove_RefusesBelowZero()
    {
        Assert.IsFalse(allocation.TryRemove(StatType.Power));

        allocation.TryAdd(StatType.Power, 3);
        Assert.IsTrue(allocation.TryRemove(StatType.Power));
        Assert.AreEqual(0, allocation.TotalPending);
    }

    [Test]
    public void ClearIfOver_ClearsOnlyWhenPointsDropBelowThePlan()
    {
        allocation.TryAdd(StatType.Power, 3);
        allocation.TryAdd(StatType.Power, 3);

        Assert.IsFalse(allocation.ClearIfOver(2));
        Assert.AreEqual(2, allocation.TotalPending);

        Assert.IsTrue(allocation.ClearIfOver(1));
        Assert.AreEqual(0, allocation.TotalPending);
        Assert.AreEqual(0, allocation.GetPending(StatType.Power));
    }

    [Test]
    public void GetRemaining_NeverGoesNegative()
    {
        allocation.TryAdd(StatType.Power, 3);
        allocation.TryAdd(StatType.Power, 3);

        Assert.AreEqual(0, allocation.GetRemaining(1));
    }
}
