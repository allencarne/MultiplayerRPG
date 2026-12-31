using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One tab in a ChatTabPreset: its name and the categories it shows.</summary>
[Serializable]
public class ChatTabPresetEntry
{
    [SerializeField] private string name = ChatTab.DefaultName;
    [SerializeField] private ChatCategory[] categories = new ChatCategory[0];

    public string Name => name;
    public IReadOnlyList<ChatCategory> Categories => categories;

    public ChatTab CreateTab()
    {
        ChatTab tab = new ChatTab(name);
        foreach (ChatCategory category in categories)
        {
            tab.SetShown(category, true);
        }
        return tab;
    }
}
