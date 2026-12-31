using System;
using System.Collections.Generic;

/// <summary>
/// Reads a line typed into the chat box: plain text goes to the current channel; a line starting with
/// / is a command such as /w Name message, /r message, /s message or /clear.
/// </summary>
/// <remarks>
/// It only reads the line. Whether the player may use the channel (a party channel with no party, a
/// channel that's coming soon) is checked by whoever sends, and again by the server.
/// </remarks>
public class ChatCommandParser
{
    public const char CommandPrefix = '/';

    private const char Quote = '"';

    private readonly IReadOnlyDictionary<string, ChatCategory> channelCommands;

    /// <param name="channelCommands">Which channel each command talks in, such as "s" to Say; see ChatCategoryLibrary.BuildChannelCommands.</param>
    public ChatCommandParser(IReadOnlyDictionary<string, ChatCategory> channelCommands)
    {
        this.channelCommands = channelCommands ?? new Dictionary<string, ChatCategory>();
    }

    /// <param name="channel">The channel the chat box talks in now.</param>
    /// <param name="whisperTarget">Who the chat box whispers when its channel is Whisper.</param>
    /// <param name="lastWhisperFrom">The last player who whispered this one, for /r. Empty if none.</param>
    public ChatCommand Parse(string line, ChatCategory channel, string whisperTarget, string lastWhisperFrom)
    {
        string text = line != null ? line.Trim() : string.Empty;
        if (text.Length == 0) return new ChatCommand(ChatCommandKind.None, channel, string.Empty, string.Empty);
        if (text[0] != CommandPrefix) return SendOn(channel, whisperTarget, text);

        SplitFirstWord(text.Substring(1), out string command, out string rest);
        string lowered = command.ToLowerInvariant();
        switch (lowered)
        {
            case "":
                return Error("Type a command after /. Type /help for a list.");
            case "w":
            case "whisper":
            case "tell":
            case "msg":
                return ParseWhisper(rest);
            case "r":
            case "reply":
                return ParseReply(rest, lastWhisperFrom);
            case "clear":
                return new ChatCommand(ChatCommandKind.Clear, channel, string.Empty, string.Empty);
            case "help":
            case "?":
                return new ChatCommand(ChatCommandKind.Help, channel, string.Empty, string.Empty);
        }

        if (!channelCommands.TryGetValue(lowered, out ChatCategory named)) return Error($"Unknown command /{command}. Type /help for a list.");
        if (named == ChatCategory.Whisper) return ParseWhisper(rest);
        return rest.Length == 0
            ? new ChatCommand(ChatCommandKind.SwitchChannel, named, string.Empty, string.Empty)
            : new ChatCommand(ChatCommandKind.Send, named, string.Empty, rest);
    }

    private ChatCommand SendOn(ChatCategory channel, string whisperTarget, string text)
    {
        if (channel != ChatCategory.Whisper) return new ChatCommand(ChatCommandKind.Send, channel, string.Empty, text);
        if (string.IsNullOrWhiteSpace(whisperTarget)) return Error("Choose who to whisper: /w Name message");
        return new ChatCommand(ChatCommandKind.Send, ChatCategory.Whisper, whisperTarget.Trim(), text);
    }

    private ChatCommand ParseWhisper(string rest)
    {
        SplitName(rest, out string name, out string message);
        if (name.Length == 0) return Error("Choose who to whisper: /w Name message");
        return WhisperTo(name, message);
    }

    private ChatCommand ParseReply(string message, string lastWhisperFrom)
    {
        if (string.IsNullOrWhiteSpace(lastWhisperFrom)) return Error("No one has whispered you yet.");
        return WhisperTo(lastWhisperFrom.Trim(), message);
    }

    private ChatCommand WhisperTo(string name, string message)
    {
        ChatCommandKind kind = message.Length == 0 ? ChatCommandKind.SwitchChannel : ChatCommandKind.Send;
        return new ChatCommand(kind, ChatCategory.Whisper, name, message);
    }

    private ChatCommand Error(string reason) => new ChatCommand(ChatCommandKind.Error, ChatCategory.System, string.Empty, reason);

    private void SplitFirstWord(string text, out string word, out string rest)
    {
        int space = text.IndexOf(' ');
        word = space < 0 ? text : text.Substring(0, space);
        rest = space < 0 ? string.Empty : text.Substring(space + 1).Trim();
    }

    // A name with spaces is typed in quotes: /w "Big Bob" hello.
    private void SplitName(string text, out string name, out string rest)
    {
        if (text.Length == 0 || text[0] != Quote)
        {
            SplitFirstWord(text, out name, out rest);
            return;
        }
        int close = text.IndexOf(Quote, 1);
        if (close < 0) close = text.Length;
        name = text.Substring(1, close - 1).Trim();
        rest = close + 1 < text.Length ? text.Substring(close + 1).Trim() : string.Empty;
    }
}
