using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Turns the player's chat tabs into the text kept on this computer and back:
/// "1|General=Say,World,Whisper;Combat=Combat,Loot". Categories are saved by name, so their numbers can
/// change without breaking saves. Unknown names are skipped, so a damaged save loses a category, not the tab.
/// </summary>
/// <remarks>Tab names can't hold | = ; or , because ChatTab.Rename doesn't allow them.</remarks>
public class ChatTabSaveFormat
{
    /// <summary>Raise when the format changes, and teach Parse to read the old one.</summary>
    public const int CurrentVersion = 1;

    private const char VersionSeparator = '|';
    private const char TabSeparator = ';';
    private const char NameSeparator = '=';
    private const char CategorySeparator = ',';

    public string Format(IReadOnlyList<ChatTab> tabs)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append(CurrentVersion.ToString(CultureInfo.InvariantCulture)).Append(VersionSeparator);
        if (tabs == null) return builder.ToString();

        Array categories = Enum.GetValues(typeof(ChatCategory));
        for (int i = 0; i < tabs.Count; i++)
        {
            if (i > 0) builder.Append(TabSeparator);
            AppendTab(builder, tabs[i], categories);
        }
        return builder.ToString();
    }

    /// <returns>The saved tabs, or an empty list if there's no save, it's damaged, or it's from a newer version.</returns>
    public List<ChatTab> Parse(string text)
    {
        List<ChatTab> tabs = new List<ChatTab>();
        if (!TryReadVersion(text, out int version, out string body) || version != CurrentVersion) return tabs;

        foreach (string entry in body.Split(new[] { TabSeparator }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (tabs.Count == ChatTabSet.MaxTabs) break;
            ChatTab tab = ParseTab(entry);
            if (tab != null) tabs.Add(tab);
        }
        return tabs;
    }

    private void AppendTab(StringBuilder builder, ChatTab tab, Array categories)
    {
        builder.Append(tab != null ? tab.Name : ChatTab.DefaultName).Append(NameSeparator);
        if (tab == null) return;

        bool isFirst = true;
        foreach (ChatCategory category in categories)
        {
            if (!tab.Shows(category)) continue;
            if (!isFirst) builder.Append(CategorySeparator);
            builder.Append(category.ToString());
            isFirst = false;
        }
    }

    private bool TryReadVersion(string text, out int version, out string body)
    {
        version = 0;
        body = string.Empty;
        if (string.IsNullOrEmpty(text)) return false;
        int separator = text.IndexOf(VersionSeparator);
        if (separator < 0) return false;
        body = text.Substring(separator + 1);
        return int.TryParse(text.Substring(0, separator), NumberStyles.Integer, CultureInfo.InvariantCulture, out version);
    }

    private ChatTab ParseTab(string entry)
    {
        int separator = entry.IndexOf(NameSeparator);
        if (separator <= 0) return null;

        ChatTab tab = new ChatTab(entry.Substring(0, separator));
        foreach (string name in entry.Substring(separator + 1).Split(CategorySeparator))
        {
            if (TryReadCategory(name, out ChatCategory category)) tab.SetShown(category, true);
        }
        return tab;
    }

    // Enum.TryParse also accepts numbers, which this format never writes, so those are refused.
    private bool TryReadCategory(string name, out ChatCategory category)
    {
        category = default;
        string trimmed = name.Trim();
        if (trimmed.Length == 0 || !char.IsLetter(trimmed[0])) return false;
        return Enum.TryParse(trimmed, false, out category) && Enum.IsDefined(typeof(ChatCategory), category);
    }
}
