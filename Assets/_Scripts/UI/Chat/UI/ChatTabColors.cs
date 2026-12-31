using UnityEngine;

/// <summary>The colours a tab bar draws its tabs in, and which tab is open.</summary>
public readonly struct ChatTabColors
{
    public ChatTabColors(int openIndex, Color open, Color closed, Color unread)
    {
        OpenIndex = openIndex;
        Open = open;
        Closed = closed;
        Unread = unread;
    }

    public int OpenIndex { get; }
    public Color Open { get; }
    public Color Closed { get; }
    public Color Unread { get; }
}
