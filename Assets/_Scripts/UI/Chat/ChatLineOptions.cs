using UnityEngine;

/// <summary>The chat settings that change how each line reads.</summary>
public readonly struct ChatLineOptions
{
    public ChatLineOptions(bool showTimestamp, bool use24HourClock, bool showChannelName, Color timestampColor)
    {
        ShowTimestamp = showTimestamp;
        Use24HourClock = use24HourClock;
        ShowChannelName = showChannelName;
        TimestampColor = timestampColor;
    }

    public bool ShowTimestamp { get; }
    public bool Use24HourClock { get; }

    /// <summary>Show the [World] style name before each message.</summary>
    public bool ShowChannelName { get; }
    public Color TimestampColor { get; }
}
