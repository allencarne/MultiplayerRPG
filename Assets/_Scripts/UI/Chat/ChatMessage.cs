using System;

/// <summary>One line of chat as this player received it. The same message is shown by every tab that shows its category.</summary>
public class ChatMessage
{
    public ChatMessage(ChatCategory category, string playerName, string text, DateTime receivedAt, bool isOutgoing = false)
    {
        Category = category;
        PlayerName = playerName ?? string.Empty;
        Text = text ?? string.Empty;
        ReceivedAt = receivedAt;
        IsOutgoing = isOutgoing;
    }

    public ChatCategory Category { get; }

    /// <summary>The player who sent it; for a whisper this player sent, the player it went to. Empty for game messages.</summary>
    public string PlayerName { get; }
    public string Text { get; }

    /// <summary>When it arrived, or when its latest repeat arrived.</summary>
    public DateTime ReceivedAt { get; private set; }

    /// <summary>This player sent it (a whisper shown as "To Name").</summary>
    public bool IsOutgoing { get; }

    /// <summary>How many times it arrived in a row, shown as (x3).</summary>
    public int RepeatCount { get; private set; } = 1;

    public bool HasPlayer => PlayerName.Length > 0;

    public bool IsRepeatOf(ChatMessage other)
    {
        return other != null
            && other.Category == Category
            && other.IsOutgoing == IsOutgoing
            && string.Equals(other.PlayerName, PlayerName, StringComparison.Ordinal)
            && string.Equals(other.Text, Text, StringComparison.Ordinal);
    }

    public void CountRepeat(DateTime receivedAt)
    {
        RepeatCount++;
        ReceivedAt = receivedAt;
    }
}
