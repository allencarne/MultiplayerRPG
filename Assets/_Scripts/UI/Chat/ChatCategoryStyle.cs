using UnityEngine;

/// <summary>How a category's messages look in chat. Kept apart from the asset so the formatter can be tested without one.</summary>
public readonly struct ChatCategoryStyle
{
    public ChatCategoryStyle(string shortName, Color color, bool isPlayerChat)
    {
        ShortName = shortName ?? string.Empty;
        Color = color;
        IsPlayerChat = isPlayerChat;
    }

    /// <summary>Shown in brackets before each message, such as [World].</summary>
    public string ShortName { get; }
    public Color Color { get; }

    /// <summary>Players wrote it, so its text is shown exactly as typed and never styled.</summary>
    public bool IsPlayerChat { get; }
}
