/// <summary>What ChatCommandParser read from a typed line.</summary>
public readonly struct ChatCommand
{
    public ChatCommand(ChatCommandKind kind, ChatCategory channel, string target, string text)
    {
        Kind = kind;
        Channel = channel;
        Target = target ?? string.Empty;
        Text = text ?? string.Empty;
    }

    public ChatCommandKind Kind { get; }
    public ChatCategory Channel { get; }

    /// <summary>The player a whisper goes to. Empty for other channels.</summary>
    public string Target { get; }

    /// <summary>The message to send, or for Error the reason the line couldn't be used.</summary>
    public string Text { get; }
}
