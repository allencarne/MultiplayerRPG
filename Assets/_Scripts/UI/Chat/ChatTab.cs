using System.Text;

/// <summary>A chat tab: its name, which categories it shows, and how many of those arrived while it wasn't open.</summary>
public class ChatTab
{
    public const int MaxNameLength = 16;
    public const string DefaultName = "Tab";

    // One bit per ChatCategory number, which is why those numbers stay below 32.
    private uint shownCategories;

    public ChatTab(string name)
    {
        Rename(name);
    }

    public string Name { get; private set; }
    public int UnreadCount { get; private set; }
    public bool ShowsAnything => shownCategories != 0;

    public bool Shows(ChatCategory category) => (shownCategories & BitFor(category)) != 0;

    public void SetShown(ChatCategory category, bool isShown)
    {
        if (isShown) shownCategories |= BitFor(category);
        else shownCategories &= ~BitFor(category);
    }

    /// <summary>Keeps letters, digits, spaces and - _ ' ! &amp;, up to MaxNameLength. A name with none of those becomes DefaultName.</summary>
    /// <remarks>The limited set keeps names readable in a tab and free of the characters the tab save uses.</remarks>
    public void Rename(string name)
    {
        StringBuilder builder = new StringBuilder(MaxNameLength);
        string trimmed = name != null ? name.Trim() : string.Empty;
        foreach (char c in trimmed)
        {
            if (builder.Length == MaxNameLength) break;
            if (IsNameCharacter(c)) builder.Append(c);
        }
        string cleaned = builder.ToString().Trim();
        Name = cleaned.Length > 0 ? cleaned : DefaultName;
    }

    public void CountUnread() => UnreadCount++;
    public void ClearUnread() => UnreadCount = 0;

    private uint BitFor(ChatCategory category) => 1u << ((int)category & 31);

    private bool IsNameCharacter(char c) => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '\'' || c == '!' || c == '&';
}
