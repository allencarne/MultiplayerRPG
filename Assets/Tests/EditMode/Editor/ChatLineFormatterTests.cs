using System;
using NUnit.Framework;
using UnityEngine;

public class ChatLineFormatterTests
{
    private readonly ChatLineFormatter formatter = new ChatLineFormatter(new ChatTextRules());
    private readonly DateTime afternoon = new DateTime(2026, 1, 1, 14, 5, 0);
    private readonly ChatCategoryStyle world = new ChatCategoryStyle("World", new Color(1f, 0f, 0f), true);
    private readonly ChatCategoryStyle error = new ChatCategoryStyle("Error", new Color(0f, 1f, 0f), false);
    private readonly ChatLineOptions plain = new ChatLineOptions(false, true, true, Color.gray);

    [Test]
    public void Format_ColoursTheLineAndNamesTheChannel()
    {
        string line = formatter.Format(new ChatMessage(ChatCategory.Error, "", "Your bags are full.", afternoon), error, plain);
        Assert.AreEqual("<color=#00FF00>[Error] Your bags are full.</color>", line);

        ChatLineOptions noChannel = new ChatLineOptions(false, true, false, Color.gray);
        Assert.AreEqual("<color=#00FF00>Your bags are full.</color>", formatter.Format(new ChatMessage(ChatCategory.Error, "", "Your bags are full.", afternoon), error, noChannel));
    }

    [Test]
    public void Format_LinksThePlayerName()
    {
        string line = formatter.Format(new ChatMessage(ChatCategory.World, "Doran", "selling ore", afternoon), world, plain);
        Assert.AreEqual("<color=#FF0000>[World] <link=\"player:Doran\">Doran</link>: selling ore</color>", line);

        string sent = formatter.Format(new ChatMessage(ChatCategory.Whisper, "Mira", "hi", afternoon, true), world, plain);
        StringAssert.Contains("To <link=\"player:Mira\">Mira</link>: hi", sent);
    }

    [Test]
    public void Format_EscapesPlayerTextButNotGameText()
    {
        string player = formatter.Format(new ChatMessage(ChatCategory.World, "Doran", "<size=99>big</size>", afternoon), world, plain);
        Assert.IsFalse(player.Contains("<size"), "Players can't style their text.");

        string game = formatter.Format(new ChatMessage(ChatCategory.Error, "", "Need <color=#FFFFFF>Ore</color>", afternoon), error, plain);
        StringAssert.Contains("<color=#FFFFFF>Ore</color>", game, "The game can colour item names.");
    }

    [Test]
    public void Format_MakesHostileNamesHarmless()
    {
        string line = formatter.Format(new ChatMessage(ChatCategory.Say, "x\"><size=99>", "hi", afternoon), world, plain);
        Assert.IsFalse(line.Contains("<size"));
        StringAssert.Contains("<link=\"player:xsize=99\">", line);
    }

    [Test]
    public void Format_AddsTimestampAndRepeatCount()
    {
        ChatMessage message = new ChatMessage(ChatCategory.Error, "", "Not enough mana.", afternoon);
        message.CountRepeat(afternoon);
        message.CountRepeat(afternoon);
        ChatLineOptions timed = new ChatLineOptions(true, true, true, Color.white);

        Assert.AreEqual("<color=#00FF00><color=#FFFFFF>[14:05]</color> [Error] Not enough mana. (x3)</color>", formatter.Format(message, error, timed));
    }

    [Test]
    public void FormatTime_UsesTheChosenClock()
    {
        Assert.AreEqual("14:05", formatter.FormatTime(afternoon, true));
        Assert.AreEqual("2:05 PM", formatter.FormatTime(afternoon, false));
        Assert.AreEqual("09:30", formatter.FormatTime(new DateTime(2026, 1, 1, 9, 30, 0), true));
    }

    [Test]
    public void ReadPlayerLink_ReadsOnlyPlayerLinks()
    {
        Assert.AreEqual("Mira", formatter.ReadPlayerLink("player:Mira"));
        Assert.AreEqual(string.Empty, formatter.ReadPlayerLink("item:42"));
        Assert.AreEqual(string.Empty, formatter.ReadPlayerLink(null));
    }
}
