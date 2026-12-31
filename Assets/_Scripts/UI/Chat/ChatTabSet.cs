using System.Collections.Generic;

/// <summary>
/// The player's chat tabs and which one is open. There is always at least one tab, and at most MaxTabs.
/// </summary>
public class ChatTabSet
{
    public const int MaxTabs = 6;

    private readonly List<ChatTab> tabs = new List<ChatTab>(MaxTabs);

    public IReadOnlyList<ChatTab> Tabs => tabs;
    public int ActiveIndex { get; private set; }
    public ChatTab Active => tabs.Count > 0 ? tabs[ActiveIndex] : null;
    public bool CanAdd => tabs.Count < MaxTabs;
    public bool CanRemove => tabs.Count > 1;

    /// <summary>Puts these tabs in place of the current ones, keeping the first MaxTabs, and opens the first.</summary>
    /// <returns>False, changing nothing, if no tab was given; the caller then falls back to the default tabs.</returns>
    public bool ReplaceAll(IReadOnlyList<ChatTab> newTabs)
    {
        if (newTabs == null) return false;
        List<ChatTab> kept = new List<ChatTab>(MaxTabs);
        for (int i = 0; i < newTabs.Count && kept.Count < MaxTabs; i++)
        {
            if (newTabs[i] != null) kept.Add(newTabs[i]);
        }
        if (kept.Count == 0) return false;

        tabs.Clear();
        tabs.AddRange(kept);
        Select(0);
        return true;
    }

    /// <returns>False if the tab is null or there are already MaxTabs.</returns>
    public bool Add(ChatTab tab)
    {
        if (tab == null || !CanAdd) return false;
        tabs.Add(tab);
        return true;
    }

    /// <returns>False if the index is out of range or it's the last tab.</returns>
    public bool Remove(int index)
    {
        if (!CanRemove || index < 0 || index >= tabs.Count) return false;
        tabs.RemoveAt(index);
        if (index < ActiveIndex) ActiveIndex--;
        // Removing the open tab opens the one that took its place, or the new last tab.
        Select(ActiveIndex);
        return true;
    }

    public void Select(int index)
    {
        if (tabs.Count == 0) return;
        ActiveIndex = index < 0 ? 0 : index >= tabs.Count ? tabs.Count - 1 : index;
        tabs[ActiveIndex].ClearUnread();
    }

    /// <summary>Counts a new message as unread on every tab that shows it, except the open one.</summary>
    /// <remarks>Call it for new messages only, not repeats counted on an earlier line.</remarks>
    public void CountUnread(ChatMessage message)
    {
        if (message == null || message.IsOutgoing) return;
        for (int i = 0; i < tabs.Count; i++)
        {
            if (i != ActiveIndex && tabs[i].Shows(message.Category)) tabs[i].CountUnread();
        }
    }
}
