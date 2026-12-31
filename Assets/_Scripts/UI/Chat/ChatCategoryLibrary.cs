using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Every chat category's definition, in the order the tab editor lists them.</summary>
[CreateAssetMenu(fileName = "ChatCategoryLibrary", menuName = "Scriptable Objects/UI/Chat/Chat Category Library")]
public class ChatCategoryLibrary : ScriptableObject
{
    [SerializeField] private ChatCategoryDefinition[] categories = new ChatCategoryDefinition[0];

    public IReadOnlyList<ChatCategoryDefinition> Categories => categories;

    /// <summary>The definition for a category, or null (with a warning) if the library has none.</summary>
    public ChatCategoryDefinition Find(ChatCategory category)
    {
        for (int i = 0; i < categories.Length; i++)
        {
            if (categories[i] != null && categories[i].Category == category) return categories[i];
        }
        Debug.LogWarning($"{name}: no chat category definition for {category}, so its messages use a plain look.", this);
        return null;
    }

    /// <summary>Which player chat channel each command talks in ("s" to Say), for ChatCommandParser.</summary>
    public Dictionary<string, ChatCategory> BuildChannelCommands()
    {
        Dictionary<string, ChatCategory> commands = new Dictionary<string, ChatCategory>(StringComparer.OrdinalIgnoreCase);
        foreach (ChatCategoryDefinition definition in categories)
        {
            if (definition == null || !definition.IsPlayerChat) continue;
            foreach (string command in definition.Commands)
            {
                AddCommand(commands, command, definition);
            }
        }
        return commands;
    }

    private void AddCommand(Dictionary<string, ChatCategory> commands, string command, ChatCategoryDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        string key = command.Trim().TrimStart(ChatCommandParser.CommandPrefix);
        if (commands.TryGetValue(key, out ChatCategory existing))
        {
            Debug.LogWarning($"{name}: /{key} is listed for both {existing} and {definition.Category}; it stays with {existing}.", this);
            return;
        }
        commands.Add(key, definition.Category);
    }
}
