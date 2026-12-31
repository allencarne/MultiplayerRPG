using System;
using System.Collections.Generic;
using NUnit.Framework;

public class ChatCommandParserTests
{
    private readonly ChatCommandParser parser = new ChatCommandParser(new Dictionary<string, ChatCategory>(StringComparer.OrdinalIgnoreCase)
    {
        { "s", ChatCategory.Say },
        { "say", ChatCategory.Say },
        { "1", ChatCategory.World },
        { "p", ChatCategory.Party },
    });

    [Test]
    public void PlainText_GoesToTheCurrentChannel()
    {
        Expect(Parse("  hello there "), ChatCommandKind.Send, ChatCategory.World, "", "hello there");
        Expect(Parse("   "), ChatCommandKind.None, ChatCategory.World, "", "");
        Expect(Parse(null), ChatCommandKind.None, ChatCategory.World, "", "");
    }

    [Test]
    public void PlainText_OnWhisperNeedsSomeoneToWhisper()
    {
        Expect(parser.Parse("hi", ChatCategory.Whisper, "Mira", ""), ChatCommandKind.Send, ChatCategory.Whisper, "Mira", "hi");
        Assert.AreEqual(ChatCommandKind.Error, parser.Parse("hi", ChatCategory.Whisper, "", "").Kind);
    }

    [Test]
    public void ChannelCommand_SendsOrSwitches()
    {
        Expect(Parse("/s hello"), ChatCommandKind.Send, ChatCategory.Say, "", "hello");
        Expect(Parse("/SAY hello"), ChatCommandKind.Send, ChatCategory.Say, "", "hello");
        Expect(Parse("/1"), ChatCommandKind.SwitchChannel, ChatCategory.World, "", "");
        Expect(Parse("/p ready?"), ChatCommandKind.Send, ChatCategory.Party, "", "ready?");
    }

    [Test]
    public void Whisper_ReadsTheNameAndMessage()
    {
        Expect(Parse("/w Mira see you there"), ChatCommandKind.Send, ChatCategory.Whisper, "Mira", "see you there");
        Expect(Parse("/tell Doran hi"), ChatCommandKind.Send, ChatCategory.Whisper, "Doran", "hi");
        Expect(Parse("/w Mira"), ChatCommandKind.SwitchChannel, ChatCategory.Whisper, "Mira", "");
        Expect(Parse("/w \"Big Bob\" hey"), ChatCommandKind.Send, ChatCategory.Whisper, "Big Bob", "hey");
        Expect(Parse("/w \"Big Bob"), ChatCommandKind.SwitchChannel, ChatCategory.Whisper, "Big Bob", "");
        Assert.AreEqual(ChatCommandKind.Error, Parse("/w").Kind);
        Assert.AreEqual(ChatCommandKind.Error, Parse("/w \"\" hi").Kind);
    }

    [Test]
    public void Reply_WhispersTheLastPlayerWhoWhispered()
    {
        Expect(parser.Parse("/r on my way", ChatCategory.Say, "", "Lyra"), ChatCommandKind.Send, ChatCategory.Whisper, "Lyra", "on my way");
        Expect(parser.Parse("/r", ChatCategory.Say, "", "Lyra"), ChatCommandKind.SwitchChannel, ChatCategory.Whisper, "Lyra", "");
        Assert.AreEqual(ChatCommandKind.Error, parser.Parse("/r hi", ChatCategory.Say, "", "").Kind);
    }

    [Test]
    public void OtherCommands_AreRecognisedOrRefused()
    {
        Assert.AreEqual(ChatCommandKind.Clear, Parse("/clear").Kind);
        Assert.AreEqual(ChatCommandKind.Help, Parse("/help").Kind);
        Assert.AreEqual(ChatCommandKind.Help, Parse("/?").Kind);

        ChatCommand unknown = Parse("/dance now");
        Assert.AreEqual(ChatCommandKind.Error, unknown.Kind);
        StringAssert.Contains("/dance", unknown.Text);
        Assert.AreEqual(ChatCommandKind.Error, Parse("/").Kind);
        Assert.AreEqual(ChatCommandKind.Error, Parse("/ hi").Kind);
    }

    [Test]
    public void MissingCommandList_StillReadsBuiltInCommands()
    {
        ChatCommandParser bare = new ChatCommandParser(null);
        Assert.AreEqual(ChatCommandKind.Send, bare.Parse("/w Mira hi", ChatCategory.Say, "", "").Kind);
        Assert.AreEqual(ChatCommandKind.Error, bare.Parse("/s hi", ChatCategory.Say, "", "").Kind);
    }

    private ChatCommand Parse(string line) => parser.Parse(line, ChatCategory.World, "", "");

    private void Expect(ChatCommand command, ChatCommandKind kind, ChatCategory channel, string target, string text)
    {
        Assert.AreEqual(kind, command.Kind, "Kind");
        if (kind == ChatCommandKind.None) return;
        Assert.AreEqual(channel, command.Channel, "Channel");
        Assert.AreEqual(target, command.Target, "Target");
        Assert.AreEqual(text, command.Text, "Text");
    }
}
