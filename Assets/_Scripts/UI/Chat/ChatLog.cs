using System;

/// <summary>
/// The messages this player has received, oldest first, up to a fixed number. A message that repeats
/// the newest one soon after is counted on it, shown as (x3), instead of filling the chat.
/// </summary>
/// <remarks>Kept in a ring so a full log drops its oldest message without moving the rest or allocating.</remarks>
public class ChatLog
{
    private readonly ChatMessage[] messages;
    private int start;

    public ChatLog(int capacity)
    {
        messages = new ChatMessage[Math.Max(1, capacity)];
    }

    public event Action<ChatMessage> MessageAdded;
    public event Action<ChatMessage> MessageRepeated;

    /// <summary>The oldest message, pushed out because the log was full.</summary>
    public event Action<ChatMessage> MessageDropped;
    public event Action Cleared;

    public int Count { get; private set; }
    public int Capacity => messages.Length;
    public bool CombinesRepeats { get; set; } = true;

    /// <summary>A repeat that arrives later than this after the last one starts a new line.</summary>
    public TimeSpan RepeatWindow { get; set; } = TimeSpan.FromSeconds(30);

    public ChatMessage Newest => Count > 0 ? this[Count - 1] : null;

    /// <summary>The message at a position, 0 being the oldest.</summary>
    public ChatMessage this[int index]
    {
        get
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index), index, $"The chat log has {Count} messages.");
            return messages[(start + index) % messages.Length];
        }
    }

    /// <summary>Adds a message, or counts it on the newest one if it repeats it.</summary>
    /// <returns>The message now in the log: the one given, or the earlier one it was counted on.</returns>
    public ChatMessage Add(ChatMessage message)
    {
        if (message == null) return null;

        ChatMessage newest = Newest;
        if (IsRepeat(newest, message))
        {
            newest.CountRepeat(message.ReceivedAt);
            MessageRepeated?.Invoke(newest);
            return newest;
        }

        if (Count == messages.Length) DropOldest();
        messages[(start + Count) % messages.Length] = message;
        Count++;
        MessageAdded?.Invoke(message);
        return message;
    }

    public void Clear()
    {
        Array.Clear(messages, 0, messages.Length);
        start = 0;
        Count = 0;
        Cleared?.Invoke();
    }

    private bool IsRepeat(ChatMessage newest, ChatMessage message)
    {
        return CombinesRepeats && message.IsRepeatOf(newest) && message.ReceivedAt - newest.ReceivedAt <= RepeatWindow;
    }

    private void DropOldest()
    {
        ChatMessage dropped = messages[start];
        messages[start] = null;
        start = (start + 1) % messages.Length;
        Count--;
        MessageDropped?.Invoke(dropped);
    }
}
