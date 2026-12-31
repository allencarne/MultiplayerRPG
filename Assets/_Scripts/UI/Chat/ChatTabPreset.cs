using System.Collections.Generic;
using UnityEngine;

/// <summary>The tabs a player starts with, and gets back from "Reset tabs" (General, Combat, Social).</summary>
[CreateAssetMenu(fileName = "ChatTabPreset", menuName = "Scriptable Objects/UI/Chat/Chat Tab Preset")]
public class ChatTabPreset : ScriptableObject
{
    [SerializeField] private ChatTabPresetEntry[] tabs = new ChatTabPresetEntry[0];

    public IReadOnlyList<ChatTabPresetEntry> Tabs => tabs;

    /// <summary>New tabs from the preset, or a single tab that shows everything if the preset is empty.</summary>
    public List<ChatTab> CreateTabs(IReadOnlyList<ChatCategoryDefinition> allCategories)
    {
        List<ChatTab> created = new List<ChatTab>(tabs.Length);
        foreach (ChatTabPresetEntry entry in tabs)
        {
            if (entry != null) created.Add(entry.CreateTab());
        }
        if (created.Count > 0) return created;

        Debug.LogWarning($"{name}: the chat tab preset has no tabs, so chat starts with one tab showing everything.", this);
        created.Add(CreateShowAllTab(allCategories));
        return created;
    }

    private ChatTab CreateShowAllTab(IReadOnlyList<ChatCategoryDefinition> allCategories)
    {
        ChatTab tab = new ChatTab("General");
        if (allCategories == null) return tab;
        foreach (ChatCategoryDefinition definition in allCategories)
        {
            if (definition != null) tab.SetShown(definition.Category, true);
        }
        return tab;
    }
}
