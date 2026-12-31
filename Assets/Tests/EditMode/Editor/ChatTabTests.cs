using System;
using System.Collections.Generic;
using NUnit.Framework;

public class ChatTabTests
{
    [Test]
    public void SetShown_TurnsCategoriesOnAndOff()
    {
        ChatTab tab = new ChatTab("Combat");
        Assert.IsFalse(tab.ShowsAnything);

        tab.SetShown(ChatCategory.Combat, true);
        tab.SetShown(ChatCategory.Social, true);
        tab.SetShown(ChatCategory.Social, false);

        Assert.IsTrue(tab.Shows(ChatCategory.Combat));
        Assert.IsFalse(tab.Shows(ChatCategory.Social));
        Assert.IsFalse(tab.Shows(ChatCategory.Say));
    }

    [Test]
    public void EveryCategoryFitsInTheTabsBits()
    {
        foreach (ChatCategory category in Enum.GetValues(typeof(ChatCategory)))
        {
            Assert.Less((int)category, 32, $"{category} must stay below 32.");
        }
    }

    [Test]
    public void Rename_KeepsReadableNamesOnly()
    {
        Assert.AreEqual("Guild & Party", new ChatTab("  Guild & Party ").Name);
        Assert.AreEqual("Trade", new ChatTab("Tr|ade;=,<>").Name, "Save separators and tag brackets are dropped.");
        Assert.AreEqual(ChatTab.DefaultName, new ChatTab("").Name);
        Assert.AreEqual(ChatTab.DefaultName, new ChatTab(null).Name);
        Assert.AreEqual(ChatTab.DefaultName, new ChatTab("|||").Name);
        Assert.AreEqual(ChatTab.MaxNameLength, new ChatTab("Averyveryverylongtabname").Name.Length);
    }

    [Test]
    public void TabSet_LimitsHowManyTabsThereAre()
    {
        ChatTabSet set = new ChatTabSet();
        Assert.IsFalse(set.ReplaceAll(new List<ChatTab>()), "An empty list is refused so chat never has no tabs.");
        set.ReplaceAll(new List<ChatTab> { new ChatTab("General") });

        for (int i = 1; i < ChatTabSet.MaxTabs; i++) Assert.IsTrue(set.Add(new ChatTab("Tab")));
        Assert.IsFalse(set.CanAdd);
        Assert.IsFalse(set.Add(new ChatTab("One too many")));
        Assert.AreEqual(ChatTabSet.MaxTabs, set.Tabs.Count);
    }

    [Test]
    public void TabSet_NeverRemovesTheLastTab()
    {
        ChatTabSet set = new ChatTabSet();
        set.ReplaceAll(new List<ChatTab> { new ChatTab("General") });

        Assert.IsFalse(set.CanRemove);
        Assert.IsFalse(set.Remove(0));
        Assert.AreEqual(1, set.Tabs.Count);
    }

    [Test]
    public void TabSet_RemoveKeepsTheRightTabOpen()
    {
        ChatTabSet set = Three();
        set.Select(2);
        set.Remove(0);
        Assert.AreEqual("C", set.Active.Name, "Removing a tab before the open one keeps it open.");

        set.Remove(1);
        Assert.AreEqual("B", set.Active.Name, "Removing the open last tab opens the new last tab.");

        set = Three();
        set.Select(1);
        set.Remove(1);
        Assert.AreEqual("C", set.Active.Name, "Removing the open tab opens the one that took its place.");
    }

    [Test]
    public void TabSet_CountsUnreadOnClosedTabsThatShowTheMessage()
    {
        ChatTabSet set = Three();
        set.Tabs[0].SetShown(ChatCategory.Whisper, true);
        set.Tabs[1].SetShown(ChatCategory.Whisper, true);
        set.Select(0);

        set.CountUnread(new ChatMessage(ChatCategory.Whisper, "Mira", "hi", DateTime.Now));
        set.CountUnread(new ChatMessage(ChatCategory.Whisper, "Mira", "sent by me", DateTime.Now, true));

        Assert.AreEqual(0, set.Tabs[0].UnreadCount, "The open tab has nothing unread.");
        Assert.AreEqual(1, set.Tabs[1].UnreadCount, "Whispers this player sent aren't unread.");
        Assert.AreEqual(0, set.Tabs[2].UnreadCount, "This tab doesn't show whispers.");

        set.Select(1);
        Assert.AreEqual(0, set.Tabs[1].UnreadCount, "Opening a tab reads it.");
    }

    private ChatTabSet Three()
    {
        ChatTabSet set = new ChatTabSet();
        set.ReplaceAll(new List<ChatTab> { new ChatTab("A"), new ChatTab("B"), new ChatTab("C") });
        return set;
    }
}
