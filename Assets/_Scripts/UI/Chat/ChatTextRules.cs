using System.Text;

/// <summary>
/// Cleans text players write, and makes text safe to put inside a TextMeshPro line.
/// </summary>
/// <remarks>
/// The server will clean every message too: a modified client can skip anything the client does.
/// </remarks>
public class ChatTextRules
{
    public const int MaxMessageLength = 200;

    // TextMeshPro draws nothing for it, and a '<' followed by it no longer starts a tag.
    private const char ZeroWidthSpace = '\u200B';

    private readonly StringBuilder builder = new StringBuilder(MaxMessageLength * 2);

    /// <summary>Trims the text, drops control characters (new lines, tabs) and cuts it to maxLength characters.</summary>
    public string CleanPlayerText(string text, int maxLength = MaxMessageLength)
    {
        if (string.IsNullOrEmpty(text) || maxLength <= 0) return string.Empty;

        builder.Clear();
        string trimmed = text.Trim();
        for (int i = 0; i < trimmed.Length && builder.Length < maxLength; i++)
        {
            if (!char.IsControl(trimmed[i])) builder.Append(trimmed[i]);
        }
        // Cutting between the two halves of an emoji would leave half a character.
        if (builder.Length > 0 && char.IsHighSurrogate(builder[builder.Length - 1])) builder.Length--;
        return builder.ToString().Trim();
    }

    /// <summary>Makes rich text tags in the text show as typed, so a player can't colour, resize or link their message.</summary>
    public string EscapeRichText(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) return text ?? string.Empty;

        builder.Clear();
        foreach (char c in text)
        {
            builder.Append(c);
            if (c == '<') builder.Append(ZeroWidthSpace);
        }
        return builder.ToString();
    }

    /// <summary>A player name made safe for a TMP link id: no quotes or angle brackets, which would end the tag.</summary>
    public string ToLinkId(string playerName)
    {
        if (string.IsNullOrEmpty(playerName)) return string.Empty;

        builder.Clear();
        foreach (char c in playerName)
        {
            if (c != '"' && c != '<' && c != '>' && !char.IsControl(c)) builder.Append(c);
        }
        return builder.ToString();
    }
}
