using System;

/// <summary>
/// The local player's chat: the message log, the tabs, and who the chat box talks to (its channel,
/// the player it whispers, and the last player who whispered, for /r). The desktop and mobile chat
/// windows both show the same session.
/// </summary>
public class ChatSession
{
    private readonly ChatCommandParser parser;

    public ChatSession(ChatCommandParser parser, int logCapacity)
    {
        this.parser = parser ?? new ChatCommandParser(null);
        Log = new ChatLog(logCapacity);
    }

    /// <summary>Raised when the chat box's channel or whisper target changes.</summary>
    public event Action ChannelChanged;

    public ChatLog Log { get; }
    public ChatTabSet Tabs { get; } = new ChatTabSet();
    public ChatCategory Channel { get; private set; } = ChatCategory.Say;
    public string WhisperTarget { get; private set; } = string.Empty;
    public string LastWhisperFrom { get; private set; } = string.Empty;

    /// <summary>Reads a typed line against the current channel. Acting on it is up to the caller.</summary>
    public ChatCommand Parse(string line) => parser.Parse(line, Channel, WhisperTarget, LastWhisperFrom);

    /// <summary>Sets what the chat box talks in. The whisper target only changes when the channel is Whisper.</summary>
    public void SetChannel(ChatCategory channel, string whisperTarget = null)
    {
        string target = channel == ChatCategory.Whisper && whisperTarget != null ? whisperTarget.Trim() : WhisperTarget;
        if (channel == Channel && target == WhisperTarget) return;
        Channel = channel;
        WhisperTarget = target;
        ChannelChanged?.Invoke();
    }

    /// <summary>Adds a message to the log, counts it unread on closed tabs, and remembers who whispered for /r.</summary>
    /// <returns>The message now in the log: this one, or the earlier line it was counted on as a repeat.</returns>
    public ChatMessage Receive(ChatMessage message)
    {
        if (message == null) return null;
        ChatMessage kept = Log.Add(message);
        if (kept == message) Tabs.CountUnread(message);
        if (message.Category == ChatCategory.Whisper && !message.IsOutgoing && message.HasPlayer) LastWhisperFrom = message.PlayerName;
        return kept;
    }
}
