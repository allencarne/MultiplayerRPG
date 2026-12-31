using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME TOOL PART. Creates the chat's data assets: a definition per category with the mockup's
/// colours and commands, the library listing them, and the default tabs. Existing assets are kept.
/// </summary>
public class ChatAssetFactory
{
    public const string ChatFolder = "Assets/ScriptableObjects/UI/Chat";
    public const string LibraryPath = ChatFolder + "/ChatCategoryLibrary.asset";
    public const string PresetPath = ChatFolder + "/ChatTabPreset_Default.asset";
    private const string CategoryFolder = ChatFolder + "/Categories";

    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public ChatAssetFactory(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    public void Build(out ChatCategoryLibrary library, out ChatTabPreset preset)
    {
        CreateFolder("Assets/ScriptableObjects/UI", "Chat");
        CreateFolder(ChatFolder, "Categories");

        List<ChatCategoryDefinition> definitions = new List<ChatCategoryDefinition>
        {
            Category(ChatCategory.Say, ChatCategoryGroup.PlayerChat, "Say", "", "#FFFFFF", false, "Players in the same area.", "s", "say"),
            Category(ChatCategory.World, ChatCategoryGroup.PlayerChat, "World", "", "#F2B27A", false, "Everyone on the server.", "1", "world", "all"),
            Category(ChatCategory.Whisper, ChatCategoryGroup.PlayerChat, "Whisper", "", "#E79BF2", false, "Private messages between two players: /w Name message."),
            Category(ChatCategory.Party, ChatCategoryGroup.PlayerChat, "Party", "", "#7CC0FF", true, "Your party.", "p", "party"),
            Category(ChatCategory.Guild, ChatCategoryGroup.PlayerChat, "Guild", "", "#72DB7E", true, "Your guild.", "g", "guild"),
            Category(ChatCategory.Trade, ChatCategoryGroup.PlayerChat, "Trade", "", "#D9B08C", true, "Buying and selling.", "t", "trade"),
            Category(ChatCategory.System, ChatCategoryGroup.GameMessage, "System", "", "#FFC247", false, "Server notices and help."),
            Category(ChatCategory.Error, ChatCategoryGroup.GameMessage, "Errors", "Error", "#F06464", false, "Things you can't do right now, such as with a full bag."),
            Category(ChatCategory.Loot, ChatCategoryGroup.GameMessage, "Loot", "", "#9FD3FF", false, "Items and coins you receive."),
            Category(ChatCategory.Combat, ChatCategoryGroup.GameMessage, "Combat", "", "#F09A73", false, "Damage dealt and taken, and kills."),
            Category(ChatCategory.Event, ChatCategoryGroup.GameMessage, "Events", "Event", "#7FE3D4", false, "World events, quests and level-ups."),
            Category(ChatCategory.Social, ChatCategoryGroup.GameMessage, "Logins", "Login", "#C8B89A", false, "Players joining and leaving."),
        };

        library = LoadOrCreate<ChatCategoryLibrary>(LibraryPath, fields => writer.SetObjectArray(fields, "categories", definitions.ToArray()));
        preset = LoadOrCreate<ChatTabPreset>(PresetPath, WriteDefaultTabs);
    }

    private ChatCategoryDefinition Category(ChatCategory category, ChatCategoryGroup group, string displayName, string shortName,
        string colorHex, bool isComingSoon, string description, params string[] commands)
    {
        string path = $"{CategoryFolder}/ChatCategory_{category}.asset";
        return LoadOrCreate<ChatCategoryDefinition>(path, fields =>
        {
            // Set by value, not list position: the category numbers have gaps.
            writer.SetInt(fields, "category", (int)category);
            writer.SetEnum(fields, "group", (int)group);
            writer.SetString(fields, "displayName", displayName);
            writer.SetString(fields, "shortName", shortName);
            writer.SetColor(fields, "color", ColorUtility.TryParseHtmlString(colorHex, out Color color) ? color : Color.white);
            writer.SetString(fields, "description", description);
            writer.SetBool(fields, "isComingSoon", isComingSoon);
            SetStrings(fields.FindProperty("commands"), commands);
        });
    }

    private void WriteDefaultTabs(SerializedObject fields)
    {
        SerializedProperty tabs = fields.FindProperty("tabs");
        tabs.arraySize = 3;
        WriteTab(tabs.GetArrayElementAtIndex(0), "General", ChatCategory.Say, ChatCategory.World, ChatCategory.Whisper, ChatCategory.Party,
            ChatCategory.Guild, ChatCategory.Trade, ChatCategory.System, ChatCategory.Error, ChatCategory.Loot, ChatCategory.Event, ChatCategory.Social);
        WriteTab(tabs.GetArrayElementAtIndex(1), "Combat", ChatCategory.Combat, ChatCategory.Loot, ChatCategory.Error);
        WriteTab(tabs.GetArrayElementAtIndex(2), "Social", ChatCategory.Whisper, ChatCategory.Party, ChatCategory.Guild, ChatCategory.Social);
    }

    private void WriteTab(SerializedProperty tab, string tabName, params ChatCategory[] categories)
    {
        tab.FindPropertyRelative("name").stringValue = tabName;
        SerializedProperty list = tab.FindPropertyRelative("categories");
        list.arraySize = categories.Length;
        for (int i = 0; i < categories.Length; i++) list.GetArrayElementAtIndex(i).intValue = (int)categories[i];
    }

    private void SetStrings(SerializedProperty property, string[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    // An existing asset is kept as it is; a new one is filled in by write before it's saved.
    private T LoadOrCreate<T>(string path, System.Action<SerializedObject> write) where T : ScriptableObject
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            report.Add("Kept existing " + path);
            return existing;
        }
        T created = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(created, path);
        SerializedObject fields = new SerializedObject(created);
        write?.Invoke(fields);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(created);
        report.Add("Created " + path);
        return created;
    }

    private void CreateFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + folderName)) AssetDatabase.CreateFolder(parent, folderName);
    }
}
