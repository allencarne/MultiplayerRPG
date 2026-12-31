using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME TOOL PART. Creates the Settings panel's Chat tab: the new chat settings, the Chat
/// category with Display, Messages and Window sections, and moves the three chat settings that
/// already existed (timestamps, profanity filter, text size) out of Social and Interface into it.
/// Their keys don't change, so players keep what they picked. Existing assets are kept.
/// </summary>
public class ChatSettingsAssetFactory
{
    public const string SettingsFolder = "Assets/ScriptableObjects/UI/Settings";
    public const string ChatFolder = SettingsFolder + "/Chat";
    public const string CategoryPath = SettingsFolder + "/Category_Chat.asset";
    private const string TimestampsPath = SettingsFolder + "/Social/Setting_Social_ChatTimestamps.asset";
    private const string ProfanityPath = SettingsFolder + "/Social/Setting_Social_ProfanityFilter.asset";
    private const string TextSizePath = SettingsFolder + "/Interface/Setting_Interface_ChatTextSize.asset";
    private const string SocialPath = SettingsFolder + "/Category_Social.asset";
    private const string InterfacePath = SettingsFolder + "/Category_Interface.asset";

    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public ChatSettingsAssetFactory(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    public SettingDefinition Timestamps { get; private set; }
    public SettingDefinition TwentyFourHourClock { get; private set; }
    public SettingDefinition ChannelNames { get; private set; }
    public SettingDefinition TextSize { get; private set; }
    public SettingDefinition Opacity { get; private set; }
    public SettingDefinition CombineRepeats { get; private set; }
    public SettingDefinition ProfanityFilter { get; private set; }
    public SettingDefinition IdleFade { get; private set; }
    public SettingDefinition IdleFadeDelay { get; private set; }
    public SettingDefinition ResetSize { get; private set; }
    public SettingsCategory Category { get; private set; }

    public bool Build()
    {
        Timestamps = AssetDatabase.LoadAssetAtPath<SettingDefinition>(TimestampsPath);
        ProfanityFilter = AssetDatabase.LoadAssetAtPath<SettingDefinition>(ProfanityPath);
        TextSize = AssetDatabase.LoadAssetAtPath<SettingDefinition>(TextSizePath);
        if (Timestamps == null || ProfanityFilter == null || TextSize == null)
        {
            report.Add("FAILED: one of the existing chat settings is missing (Social timestamps or profanity filter, Interface chat text size).");
            return false;
        }
        EnsureFolder(SettingsFolder, "Chat");
        BuildNewSettings();
        Category = LoadOrBuildCategory();
        RemoveFromCategory(SocialPath, Timestamps, ProfanityFilter);
        RemoveFromCategory(InterfacePath, TextSize);
        AssetDatabase.SaveAssets();
        return Category != null;
    }

    private void BuildNewSettings()
    {
        TwentyFourHourClock = Toggle("TwentyFourHourClock", "24-hour clock", "Show timestamps as 14:05 instead of 2:05 PM.", true);
        ChannelNames = Toggle("ChannelNames", "Channel names", "Show [Say], [Party] and other channel names before each message.", true);
        Opacity = Slider("BackgroundOpacity", "Background opacity", "How see-through the chat's background is.", 0.2f, 1f, 0.05f, 0.75f, "{0:0%}");
        CombineRepeats = Toggle("CombineRepeats", "Combine repeats", "Show the same game message again as one line with a count, such as (x3).", true);
        IdleFade = Toggle("IdleFade", "Fade when idle", "Fade the chat's background and buttons when nothing has happened for a while.", true);
        IdleFadeDelay = Slider("IdleFadeDelay", "Fade delay", "How long the chat waits before fading.", 5f, 60f, 5f, 15f, "{0:0}s");
        ResetSize = Action("ResetSize", "Chat size", "Put the chat window back to its first size.", "Reset");
    }

    private SettingDefinition Toggle(string name, string label, string description, bool defaultOn)
    {
        return LoadOrCreate(name, label, description, SettingKind.Toggle, fields => writer.SetBool(fields, "defaultOn", defaultOn));
    }

    private SettingDefinition Slider(string name, string label, string description, float min, float max, float step, float value, string format)
    {
        return LoadOrCreate(name, label, description, SettingKind.Slider, fields =>
        {
            writer.SetFloat(fields, "minValue", min);
            writer.SetFloat(fields, "maxValue", max);
            writer.SetFloat(fields, "step", step);
            writer.SetFloat(fields, "defaultValue", value);
            writer.SetString(fields, "valueFormat", format);
        });
    }

    private SettingDefinition Action(string name, string label, string description, string buttonText)
    {
        return LoadOrCreate(name, label, description, SettingKind.Action, fields => writer.SetString(fields, "actionText", buttonText));
    }

    private SettingDefinition LoadOrCreate(string name, string label, string description, SettingKind kind, System.Action<SerializedObject> setValues)
    {
        string path = $"{ChatFolder}/Setting_Chat_{name}.asset";
        SettingDefinition existing = AssetDatabase.LoadAssetAtPath<SettingDefinition>(path);
        if (existing != null)
        {
            report.Add("Kept existing " + path);
            return existing;
        }
        SettingDefinition setting = ScriptableObject.CreateInstance<SettingDefinition>();
        AssetDatabase.CreateAsset(setting, path);
        SerializedObject fields = new SerializedObject(setting);
        writer.SetString(fields, "key", "Chat." + name);
        writer.SetString(fields, "label", label);
        writer.SetString(fields, "description", description);
        writer.SetEnum(fields, "kind", (int)kind);
        setValues(fields);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(setting);
        report.Add("Created " + path);
        return setting;
    }

    private SettingsCategory LoadOrBuildCategory()
    {
        SettingsCategory existing = AssetDatabase.LoadAssetAtPath<SettingsCategory>(CategoryPath);
        if (existing != null)
        {
            report.Add("Kept existing " + CategoryPath);
            return existing;
        }
        SettingsCategory category = ScriptableObject.CreateInstance<SettingsCategory>();
        AssetDatabase.CreateAsset(category, CategoryPath);
        SerializedObject fields = new SerializedObject(category);
        writer.SetString(fields, "displayName", "Chat");
        SerializedProperty sections = fields.FindProperty("sections");
        sections.arraySize = 3;
        WriteSection(sections.GetArrayElementAtIndex(0), "Display", Timestamps, TwentyFourHourClock, ChannelNames, TextSize, Opacity);
        WriteSection(sections.GetArrayElementAtIndex(1), "Messages", CombineRepeats, ProfanityFilter, IdleFade, IdleFadeDelay);
        WriteSection(sections.GetArrayElementAtIndex(2), "Window", ResetSize);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(category);
        report.Add("Created " + CategoryPath + " with Display, Messages and Window sections.");
        return category;
    }

    private void WriteSection(SerializedProperty section, string title, params SettingDefinition[] settings)
    {
        section.FindPropertyRelative("title").stringValue = title;
        SerializedProperty list = section.FindPropertyRelative("settings");
        list.arraySize = settings.Length;
        for (int i = 0; i < settings.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = settings[i];
    }

    // Takes the moved settings out of their old tab, and drops a section that ends up empty.
    private void RemoveFromCategory(string categoryPath, params SettingDefinition[] moved)
    {
        SettingsCategory category = AssetDatabase.LoadAssetAtPath<SettingsCategory>(categoryPath);
        if (category == null)
        {
            report.Add("Skipped: " + categoryPath + " wasn't found.");
            return;
        }
        SerializedObject fields = new SerializedObject(category);
        SerializedProperty sections = fields.FindProperty("sections");
        int removed = 0;
        for (int s = sections.arraySize - 1; s >= 0; s--)
        {
            SerializedProperty list = sections.GetArrayElementAtIndex(s).FindPropertyRelative("settings");
            removed += RemoveMoved(list, moved);
            if (list.arraySize == 0) sections.DeleteArrayElementAtIndex(s);
        }
        if (removed == 0) return;
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(category);
        report.Add($"Moved {removed} chat setting(s) out of {category.name} into the Chat tab.");
    }

    private int RemoveMoved(SerializedProperty list, SettingDefinition[] moved)
    {
        int removed = 0;
        for (int i = list.arraySize - 1; i >= 0; i--)
        {
            Object setting = list.GetArrayElementAtIndex(i).objectReferenceValue;
            if (System.Array.IndexOf(moved, setting) < 0) continue;
            list.GetArrayElementAtIndex(i).objectReferenceValue = null; // Object entries need clearing before they delete.
            list.DeleteArrayElementAtIndex(i);
            removed++;
        }
        return removed;
    }

    private void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
