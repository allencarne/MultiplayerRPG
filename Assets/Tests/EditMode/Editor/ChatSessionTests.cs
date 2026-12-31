using System;
using System.Collections.Generic;
using NUnit.Framework;

public class ChatSessionTests
{
    private readonly DateTime now = new DateTime(2026, 1, 1, 12, 0, 0);

    [Test]
    public void SetChannel_KeepsTheWhisperTargetForOtherChannels()
    {
        ChatSession session = Create();
        int changes = 0;
        session.ChannelChanged += () => changes++;

        session.SetChannel(ChatCategory.Whisper, " Mira ");
        Assert.AreEqual(ChatCategory.Whisper, session.Channel);
        Assert.AreEqual("Mira", session.WhisperTarget);

        session.SetChannel(ChatCategory.World, "Doran");
        Assert.AreEqual(ChatCategory.World, session.Channel);
        Assert.AreEqual("Mira", session.WhisperTarget, "Only a whisper channel sets who to whisper.");

        session.SetChannel(ChatCategory.World);
        Assert.AreEqual(2, changes, "Setting the same channel again changes nothing.");
    }

    [Test]
    public void Parse_UsesTheCurrentChannelAndReplyTarget()
    {
        ChatSession session = Create();
        session.SetChannel(ChatCategory.Whisper, "Mira");
        Assert.AreEqual("Mira", session.Parse("hi").Target);

        session.Receive(new ChatMessage(ChatCategory.Whisper, "Lyra", "psst", now));
        ChatCommand reply = session.Parse("/r hey");
        Assert.AreEqual(ChatCategory.Whisper, reply.Channel);
        Assert.AreEqual("Lyra", reply.Target);
    }

    [Test]
    public void Receive_RemembersOnlyWhispersFromOthers()
    {
        ChatSession session = Create();
        session.Receive(new ChatMessage(ChatCategory.Whisper, "Lyra", "psst", now));
        session.Receive(new ChatMessage(ChatCategory.Whisper, "Mira", "sent by me", now, true));
        session.Receive(new ChatMessage(ChatCategory.Say, "Doran", "hello", now));

        Assert.AreEqual("Lyra", session.LastWhisperFrom);
    }

    [Test]
    public void Receive_CountsUnreadOnceForRepeats()
    {
        ChatSession session = Create();
        ChatTab general = new ChatTab("General");
        ChatTab errors = new ChatTab("Errors");
        errors.SetShown(ChatCategory.Error, true);
        session.Tabs.ReplaceAll(new List<ChatTab> { general, errors });

        ChatMessage first = session.Receive(new ChatMessage(ChatCategory.Error, "", "Bags full.", now));
        ChatMessage second = session.Receive(new ChatMessage(ChatCategory.Error, "", "Bags full.", now.AddSeconds(1)));

        Assert.AreSame(first, second);
        Assert.AreEqual(1, errors.UnreadCount, "A repeat adds (x2) to the line, not another unread.");
        Assert.AreEqual(1, session.Log.Count);
    }

    private ChatSession Create()
    {
        ChatSession session = new ChatSession(new ChatCommandParser(null), 50);
        session.Tabs.ReplaceAll(new List<ChatTab> { new ChatTab("General") });
        return session;
    }
}
