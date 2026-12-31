using System;
using NUnit.Framework;

public class ChatLogTests
{
    private readonly DateTime start = new DateTime(2026, 1, 1, 12, 0, 0);

    [Test]
    public void Add_CountsAQuickRepeatOnTheNewestLine()
    {
        ChatLog log = new ChatLog(10);
        ChatMessage first = log.Add(Error("Your bags are full.", 0));
        ChatMessage second = log.Add(Error("Your bags are full.", 5));

        Assert.AreSame(first, second, "The repeat is counted on the first line.");
        Assert.AreEqual(1, log.Count);
        Assert.AreEqual(2, first.RepeatCount);
        Assert.AreEqual(start.AddSeconds(5), first.ReceivedAt, "The line shows when the latest repeat arrived.");
    }

    [Test]
    public void Add_StartsANewLineWhenTheRepeatIsLateDifferentOrTurnedOff()
    {
        ChatLog log = new ChatLog(10);
        log.Add(Error("Your bags are full.", 0));
        log.Add(Error("Your bags are full.", 31));
        Assert.AreEqual(2, log.Count, "Later than the repeat window.");

        log.Add(new ChatMessage(ChatCategory.Say, "Mira", "Your bags are full.", start.AddSeconds(32)));
        Assert.AreEqual(3, log.Count, "Different category and sender.");

        log.CombinesRepeats = false;
        log.Add(new ChatMessage(ChatCategory.Say, "Mira", "Your bags are full.", start.AddSeconds(33)));
        Assert.AreEqual(4, log.Count, "Combining is off.");
    }

    [Test]
    public void Add_OnlyComparesWithTheNewestLine()
    {
        ChatLog log = new ChatLog(10);
        log.Add(Error("A", 0));
        log.Add(Error("B", 1));
        log.Add(Error("A", 2));

        Assert.AreEqual(3, log.Count);
    }

    [Test]
    public void Add_DropsTheOldestWhenFullAndKeepsOrder()
    {
        ChatLog log = new ChatLog(3);
        ChatMessage dropped = null;
        log.MessageDropped += message => dropped = message;

        ChatMessage oldest = log.Add(Error("1", 0));
        log.Add(Error("2", 1));
        log.Add(Error("3", 2));
        log.Add(Error("4", 3));
        log.Add(Error("5", 4));

        Assert.AreEqual(3, log.Count);
        Assert.AreEqual("3", log[0].Text);
        Assert.AreEqual("5", log[2].Text);
        Assert.AreEqual("5", log.Newest.Text);
        Assert.AreEqual("2", dropped.Text);
        Assert.AreNotSame(oldest, log[0]);
    }

    [Test]
    public void Add_RaisesAddedOrRepeated()
    {
        ChatLog log = new ChatLog(5);
        int added = 0;
        int repeated = 0;
        log.MessageAdded += _ => added++;
        log.MessageRepeated += _ => repeated++;

        log.Add(Error("A", 0));
        log.Add(Error("A", 1));
        log.Add(null);

        Assert.AreEqual(1, added);
        Assert.AreEqual(1, repeated);
    }

    [Test]
    public void Clear_EmptiesTheLog()
    {
        ChatLog log = new ChatLog(2);
        bool wasCleared = false;
        log.Cleared += () => wasCleared = true;
        log.Add(Error("A", 0));
        log.Add(Error("B", 1));
        log.Add(Error("C", 2));

        log.Clear();

        Assert.IsTrue(wasCleared);
        Assert.AreEqual(0, log.Count);
        Assert.IsNull(log.Newest);
        Assert.Throws<ArgumentOutOfRangeException>(() => { ChatMessage _ = log[0]; });
        log.Add(Error("D", 3));
        Assert.AreEqual("D", log[0].Text, "The log works normally after clearing.");
    }

    private ChatMessage Error(string text, int seconds) => new ChatMessage(ChatCategory.Error, string.Empty, text, start.AddSeconds(seconds));
}
