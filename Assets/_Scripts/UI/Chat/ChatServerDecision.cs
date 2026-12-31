/// <summary>What the server makes of a message a player sent: passed on (cleaned), or refused and why.</summary>
public readonly struct ChatServerDecision
{
    /// <summary>A refusal. An empty reason means drop it without telling the player, such as a blank message.</summary>
    public ChatServerDecision(string refusal)
    {
        IsAllowed = false;
        Refusal = refusal ?? string.Empty;
        Channel = ChatCategory.System;
        Target = string.Empty;
        Text = string.Empty;
    }

    public ChatServerDecision(ChatCategory channel, string target, string text)
    {
        IsAllowed = true;
        Refusal = string.Empty;
        Channel = channel;
        Target = target ?? string.Empty;
        Text = text ?? string.Empty;
    }

    public bool IsAllowed { get; }
    public string Refusal { get; }
    public ChatCategory Channel { get; }

    /// <summary>Who a whisper is for, cleaned. Empty for other channels.</summary>
    public string Target { get; }

    /// <summary>The cleaned message.</summary>
    public string Text { get; }
}
