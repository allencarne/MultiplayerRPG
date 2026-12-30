using NUnit.Framework;

public class UntrackedQuestSetTests
{
    [Test]
    public void SerializeThenLoad_KeepsTheSameIds()
    {
        UntrackedQuestSet saved = new UntrackedQuestSet();
        saved.Add("Q_Crabs");
        saved.Add("Q_Net");

        UntrackedQuestSet loaded = new UntrackedQuestSet();
        loaded.Load(saved.Serialize());

        Assert.AreEqual(2, loaded.Count);
        Assert.IsTrue(loaded.Contains("Q_Crabs"));
        Assert.IsTrue(loaded.Contains("Q_Net"));
    }

    [Test]
    public void Load_EmptyOrMissing_MeansEverythingIsTracked()
    {
        UntrackedQuestSet set = new UntrackedQuestSet();
        set.Add("Q_Old");

        set.Load(null);
        Assert.AreEqual(0, set.Count);
        set.Load(string.Empty);
        Assert.AreEqual(0, set.Count);
    }

    [Test]
    public void AddAndRemove_ReportWhetherTheSetChanged()
    {
        UntrackedQuestSet set = new UntrackedQuestSet();

        Assert.IsTrue(set.Add("Q"));
        Assert.IsFalse(set.Add("Q"));
        Assert.IsTrue(set.Remove("Q"));
        Assert.IsFalse(set.Remove("Q"));
        Assert.IsFalse(set.Add(string.Empty));
    }
}
