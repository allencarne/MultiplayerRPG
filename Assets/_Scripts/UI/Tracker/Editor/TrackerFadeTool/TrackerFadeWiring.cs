using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Connects the pieces inside prefabs that are already open for editing: a
/// ChatIdleFade on the tracker that fades both section backgrounds, and a TrackerSettingsBinder on
/// the player, beside the ChatSettingsBinder, that applies the settings to both HUD trackers.
/// </summary>
public class TrackerFadeWiring
{
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    public TrackerFadeWiring(SerializedFieldWriter writer, List<string> report)
    {
        this.writer = writer;
        this.report = report;
    }

    /// <returns>True if the fade was added now; false if it was already there or couldn't be added.</returns>
    public bool AddFade(GameObject trackerRoot)
    {
        HudTrackerUI tracker = trackerRoot.GetComponent<HudTrackerUI>();
        if (tracker == null)
        {
            report.Add($"FAILED: {trackerRoot.name} has no HudTrackerUI on its root.");
            return false;
        }
        if (trackerRoot.TryGetComponent(out ChatIdleFade _))
        {
            report.Add($"Skipped: {trackerRoot.name} already has a background fade, so its layout wasn't mirrored again.");
            return false;
        }
        SerializedObject trackerFields = new SerializedObject(tracker);
        Graphic eventBackground = SectionBackground(trackerFields, "eventSection");
        Graphic questBackground = SectionBackground(trackerFields, "questSection");
        if (eventBackground == null || questBackground == null) return false;

        ChatIdleFade fade = trackerRoot.AddComponent<ChatIdleFade>();
        SerializedObject fadeFields = new SerializedObject(fade);
        writer.SetObject(fadeFields, "background", eventBackground);
        writer.SetObjectArray(fadeFields, "moreBackgrounds", new Object[] { questBackground });
        writer.SetBool(fadeFields, "canFade", true);
        fadeFields.ApplyModifiedPropertiesWithoutUndo();
        writer.SetObject(trackerFields, "backgroundFade", fade);
        trackerFields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Added a background fade to {trackerRoot.name} (both section backgrounds). The mobile variant gets it too.");
        return true;
    }

    public void AddSettingsBinder(GameObject playerRoot, TrackerFadeSettingsFactory settings)
    {
        ChatSettingsBinder chatBinder = playerRoot.GetComponentInChildren<ChatSettingsBinder>(true);
        if (chatBinder == null)
        {
            report.Add("FAILED: Prefab_Player has no ChatSettingsBinder to put the tracker settings beside.");
            return;
        }
        SettingsStore store = new SerializedObject(chatBinder).FindProperty("store").objectReferenceValue as SettingsStore;
        if (store == null) store = playerRoot.GetComponentInChildren<SettingsStore>(true);
        List<ChatIdleFade> fades = FindTrackerFades(playerRoot);

        if (!chatBinder.TryGetComponent(out TrackerSettingsBinder binder)) binder = chatBinder.gameObject.AddComponent<TrackerSettingsBinder>();
        SerializedObject fields = new SerializedObject(binder);
        writer.SetObject(fields, "store", store);
        writer.SetObjectArray(fields, "fades", fades.ToArray());
        writer.SetObject(fields, "backgroundFade", settings.BackgroundFade);
        writer.SetObject(fields, "backgroundFadeDelay", settings.BackgroundFadeDelay);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Connected TrackerSettingsBinder on {chatBinder.name}: {fades.Count} tracker fades (expect 2: desktop and mobile HUD)"
            + (store == null ? ". WARNING: no SettingsStore found." : "."));
    }

    private List<ChatIdleFade> FindTrackerFades(GameObject playerRoot)
    {
        List<ChatIdleFade> fades = new List<ChatIdleFade>();
        foreach (HudTrackerUI tracker in playerRoot.GetComponentsInChildren<HudTrackerUI>(true))
        {
            if (tracker.TryGetComponent(out ChatIdleFade fade)) fades.Add(fade);
            else report.Add($"WARNING: the tracker {tracker.name} in Prefab_Player has no background fade.");
        }
        return fades;
    }

    private Graphic SectionBackground(SerializedObject trackerFields, string sectionField)
    {
        TrackerSectionUI section = trackerFields.FindProperty(sectionField).objectReferenceValue as TrackerSectionUI;
        Graphic background = section != null ? section.GetComponent<Graphic>() : null;
        if (background == null) report.Add($"FAILED: the tracker's {sectionField} has no background image to fade.");
        return background;
    }
}
