using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ONE-TIME TOOL PART. Creates the two quest tracker settings (fade the background, and after how
/// long) and adds them to the Settings panel's Interface tab as a Quest Tracker section, at the end.
/// Existing assets are kept (the first run made them in the Chat folder; their keys don't depend on it).
/// </summary>
public class TrackerFadeSettingsFactory
{
    private const string SettingsFolder = "Assets/ScriptableObjects/UI/Settings";
    private const string ChatFolder = SettingsFolder + "/Chat";
    private const string CategoryPath = SettingsFolder + "/Category_Interface.asset";
    private const string SectionTitle = "Quest Tracker";
    private const string AfterSectionTitle = "Minimap";

    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public TrackerFadeSettingsFactory(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    public SettingDefinition BackgroundFade { get; private set; }
    public SettingDefinition BackgroundFadeDelay { get; private set; }

    public bool Build(float defaultDelay)
    {
        SettingsCategory category = AssetDatabase.LoadAssetAtPath<SettingsCategory>(CategoryPath);
        if (category == null)
        {
            report.Add("FAILED: " + CategoryPath + " wasn't found, so there's no Interface tab to add the tracker settings to.");
            return false;
        }
        BackgroundFade = LoadOrCreate("TrackerBackgroundFade", "Tracker.BackgroundFade", "Fade tracker background",
            "Fade the quest tracker's dark background a few seconds after it last changed. Off: always show it.", SettingKind.Toggle,
            fields => writer.SetBool(fields, "defaultOn", true));
        BackgroundFadeDelay = LoadOrCreate("TrackerBackgroundFadeDelay", "Tracker.BackgroundFadeDelay", "Tracker fade delay",
            "How long the quest tracker's background stays after a change, or after the pointer leaves it.", SettingKind.Slider,
            fields => WriteSlider(fields, 2f, 30f, 1f, defaultDelay, "{0:0}s"));
        AddSection(category);
        AssetDatabase.SaveAssets();
        return true;
    }

    private void WriteSlider(SerializedObject fields, float min, float max, float step, float value, string format)
    {
        writer.SetFloat(fields, "minValue", min);
        writer.SetFloat(fields, "maxValue", max);
        writer.SetFloat(fields, "step", step);
        writer.SetFloat(fields, "defaultValue", value);
        writer.SetString(fields, "valueFormat", format);
    }

    // Keys start "Tracker.", so the saved value doesn't depend on which folder or tab the asset is in.
    private SettingDefinition LoadOrCreate(string name, string key, string label, string description, SettingKind kind, System.Action<SerializedObject> setValues)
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
        writer.SetString(fields, "key", key);
        writer.SetString(fields, "label", label);
        writer.SetString(fields, "description", description);
        writer.SetEnum(fields, "kind", (int)kind);
        setValues(fields);
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(setting);
        report.Add("Created " + path);
        return setting;
    }

    private void AddSection(SettingsCategory category)
    {
        SerializedObject fields = new SerializedObject(category);
        SerializedProperty sections = fields.FindProperty("sections");
        int insertAt = sections.arraySize;
        for (int i = 0; i < sections.arraySize; i++)
        {
            string title = sections.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue;
            if (title == SectionTitle)
            {
                report.Add($"Skipped: the Interface tab already has a {SectionTitle} section.");
                return;
            }
            if (title == AfterSectionTitle) insertAt = i + 1;
        }
        sections.InsertArrayElementAtIndex(insertAt);
        SerializedProperty section = sections.GetArrayElementAtIndex(insertAt);
        section.FindPropertyRelative("title").stringValue = SectionTitle;
        SerializedProperty list = section.FindPropertyRelative("settings");
        list.arraySize = 2;
        list.GetArrayElementAtIndex(0).objectReferenceValue = BackgroundFade;
        list.GetArrayElementAtIndex(1).objectReferenceValue = BackgroundFadeDelay;
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(category);
        report.Add($"Added a {SectionTitle} section to the Interface tab, after {AfterSectionTitle}.");
    }
}
