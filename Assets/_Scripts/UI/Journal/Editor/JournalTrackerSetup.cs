using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time setup for the Journal and the HUD tracker. Fills quest givers, builds the tracker prefab
/// and its mobile variant, then in the player prefab: turns the Quest Log into the Journal, puts a
/// tracker in each HUD, adds QuestTracking and NearbyEvents, and removes the old QuestUI,
/// QusetTracker and EventTracker components. Commit first; delete this folder once it's checked.
/// </summary>
[CreateAssetMenu(menuName = "Scriptable Objects/UI/Journal And Tracker Setup")]
public class JournalTrackerSetup : ScriptableObject
{
    private const string DefaultPlayerPrefabPath = "Assets/Prefabs/Prefab_Player.prefab";
    private const string TrackerHolderName = "Tracker";
    private const string TrackerName = "HUD Tracker";
    private const string OldMenuLabel = "Quest Log";
    private const string NewMenuLabel = "Journal";
    // Matches the PC menu bar's gap from the top-left corner, so both top corners look alike.
    private const float ScreenMargin = 5f;

    [SerializeField] private GameObject playerPrefab;
    [SerializeField, TextArea(3, 20)] private string lastReport;

    public void Run()
    {
        StringBuilder report = new StringBuilder();
        if (!TryLoadTheme(out UIThemeSettings settings, out UITheme theme, report) || !TryFindPrefab(out string path, report))
        {
            Finish(report, false);
            return;
        }

        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements kit = new UIKitElements(settings, theme, writer);
        string missingKit = kit.FindMissingKitPrefab(UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextName, UIKitPrefabFactory.TextSmallName,
            UIKitPrefabFactory.TextHeaderName, UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.PanelInsetName, UIKitPrefabFactory.DividerName,
            UIKitPrefabFactory.ListRowName, UIKitPrefabFactory.GroupHeaderName, UIKitPrefabFactory.TabName);
        if (missingKit != null)
        {
            report.AppendLine($"FAILED: the kit prefab '{missingKit}' is missing from {UIKitElements.KitFolder}. Press Build UI Kit on the UI Kit Builder asset first; it adds the missing pieces and keeps the rest.");
            Finish(report, false);
            return;
        }

        UIPolishFactory polish = new UIPolishFactory(settings, theme, writer);
        PanelWindowShell shell = new PanelWindowShell(theme, writer, kit, polish);
        new QuestGiverFiller().Fill(report);
        (GameObject pcTracker, GameObject mobileTracker) = new HudTrackerPrefabBuilder(settings, writer, kit, shell, polish).Build(report);
        if (pcTracker == null || mobileTracker == null)
        {
            Finish(report, false);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            bool isDone = SetUpPlayer(root, pcTracker, mobileTracker, settings, writer, kit, shell, polish, report);
            if (isDone)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) report.AppendLine($"FAILED to save {path}.");
                isDone = saved;
            }
            Finish(report, isDone);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool SetUpPlayer(GameObject root, GameObject pcTracker, GameObject mobileTracker, UIThemeSettings settings,
        SerializedFieldWriter writer, UIKitElements kit, PanelWindowShell shell, UIPolishFactory polish, StringBuilder report)
    {
        PlayerUI playerUI = root.GetComponentInChildren<PlayerUI>(true);
        QuestInfoPanel questInfo = root.GetComponentInChildren<QuestInfoPanel>(true);
        if (playerUI == null || questInfo == null)
        {
            report.AppendLine($"FAILED: couldn't find {(playerUI == null ? "PlayerUI" : "the QuestInfoPanel")} in {root.name}.");
            return false;
        }
        SerializedObject uiFields = new SerializedObject(playerUI);
        GameObject journalPanel = uiFields.FindProperty("questLogPanel").objectReferenceValue as GameObject;
        GameObject hud = uiFields.FindProperty("HUD").objectReferenceValue as GameObject;
        GameObject mobileHud = uiFields.FindProperty("MobileHUD").objectReferenceValue as GameObject;
        if (journalPanel == null || hud == null || mobileHud == null)
        {
            report.AppendLine("FAILED: PlayerUI is missing its Quest Log Panel, HUD or Mobile HUD.");
            return false;
        }

        JournalSources sources = GatherSources(root, playerUI, questInfo, writer, report);
        (JournalPanelUI journal, GameObject firstSelected) = new JournalPanelBuilder(settings, writer, kit, shell, polish).Build((RectTransform)journalPanel.transform, sources, report);
        PlaceTracker(hud, pcTracker, HudTrackerPrefabBuilder.PcWidth, true, sources, journal, writer, kit, shell, report);
        PlaceTracker(mobileHud, mobileTracker, HudTrackerPrefabBuilder.MobileWidth, false, sources, journal, writer, kit, shell, report);
        RemoveOldComponents(playerUI.gameObject, report);
        RenameMenuLabels(root, writer, report);

        uiFields.Update();
        writer.SetObject(uiFields, "questLogFirstSelected", firstSelected);
        uiFields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Pointed PlayerUI's Quest Log First Selected at the Journal's Quests tab (for controllers).");
        return true;
    }

    // Read before the old components are removed: they hold the quest list and rich text theme.
    private JournalSources GatherSources(GameObject root, PlayerUI playerUI, QuestInfoPanel questInfo, SerializedFieldWriter writer, StringBuilder report)
    {
        JournalSources sources = new JournalSources
        {
            Player = root.GetComponentInChildren<Player>(true),
            PlayerUI = playerUI,
            PlayerQuest = root.GetComponentInChildren<PlayerQuest>(true),
            PlayerStats = root.GetComponentInChildren<PlayerStats>(true),
            QuestInfo = questInfo,
            RichText = ReadObject(questInfo, "theme") as RichTextTheme,
        };
        sources.QuestList = ReadObject(playerUI.GetComponent<QuestUI>(), "questList") as QuestList;
        if (sources.QuestList == null) sources.QuestList = ReadObject(root.GetComponentInChildren<PlayerSave>(true), "questList") as QuestList;

        if (!playerUI.TryGetComponent(out QuestTracking tracking))
        {
            tracking = playerUI.gameObject.AddComponent<QuestTracking>();
            report.AppendLine($"Added QuestTracking to {playerUI.name}.");
        }
        SerializedObject trackingFields = new SerializedObject(tracking);
        writer.SetObject(trackingFields, "playerQuest", sources.PlayerQuest);
        trackingFields.ApplyModifiedPropertiesWithoutUndo();
        sources.Tracking = tracking;

        GameObject playerObject = sources.Player != null ? sources.Player.gameObject : root;
        if (!playerObject.TryGetComponent(out NearbyEvents nearby))
        {
            nearby = playerObject.AddComponent<NearbyEvents>();
            report.AppendLine($"Added NearbyEvents to {playerObject.name}.");
        }
        sources.NearbyEvents = nearby;
        return sources;
    }

    private void PlaceTracker(GameObject hud, GameObject prefab, float width, bool pinsTopRight, JournalSources sources, JournalPanelUI journal,
        SerializedFieldWriter writer, UIKitElements kit, PanelWindowShell shell, StringBuilder report)
    {
        Transform holder = hud.transform.Find(TrackerHolderName);
        if (holder == null)
        {
            report.AppendLine($"WARNING: {hud.name} has no '{TrackerHolderName}' object: add the tracker prefab to it by hand.");
            return;
        }

        Transform existing = holder.Find(TrackerName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);
        else PrepareHolder(holder, shell, report);
        RectTransform holderRect = (RectTransform)holder;
        holderRect.sizeDelta = new Vector2(width, holderRect.sizeDelta.y);
        if (pinsTopRight) PinTopRight(holderRect, report);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
        instance.name = TrackerName;
        RectTransform rect = (RectTransform)instance.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        kit.Record(rect);

        HudTrackerUI tracker = instance.GetComponent<HudTrackerUI>();
        SerializedObject fields = new SerializedObject(tracker);
        writer.SetObject(fields, "playerQuest", sources.PlayerQuest);
        writer.SetObject(fields, "tracking", sources.Tracking);
        writer.SetObject(fields, "nearbyEvents", sources.NearbyEvents);
        writer.SetObject(fields, "journal", journal);
        writer.SetObject(fields, "richText", sources.RichText);
        fields.ApplyModifiedPropertiesWithoutUndo();
        kit.Record(tracker);
        report.AppendLine($"{hud.name}: placed {prefab.name} in '{TrackerHolderName}' ({width}px wide; move that object to move the tracker).");
    }

    // Its own top-right corner pinned to the screen's, so the tracker grows down and left and never off screen.
    private void PinTopRight(RectTransform holder, StringBuilder report)
    {
        holder.anchorMin = Vector2.one;
        holder.anchorMax = Vector2.one;
        holder.pivot = Vector2.one;
        holder.anchoredPosition = new Vector2(-ScreenMargin, -ScreenMargin);
        report.AppendLine($"Pinned the PC tracker {ScreenMargin}px in from the top and right edges (the menu bar's margin).");
    }

    // The holder's layout group would fight the tracker's own layout, and its old children are replaced.
    private void PrepareHolder(Transform holder, PanelWindowShell shell, StringBuilder report)
    {
        shell.MoveChildrenToLegacy(holder, report);
        if (holder.TryGetComponent(out UnityEngine.UI.ContentSizeFitter fitter)) Object.DestroyImmediate(fitter, true);
        if (holder.TryGetComponent(out UnityEngine.UI.HorizontalOrVerticalLayoutGroup layout)) Object.DestroyImmediate(layout, true);
    }

    private void RemoveOldComponents(GameObject playerUI, StringBuilder report)
    {
        RemoveComponent(playerUI.GetComponent<QuestUI>(), report);
        RemoveComponent(playerUI.GetComponent<QusetTracker>(), report);
        RemoveComponent(playerUI.GetComponent<EventTracker>(), report);
    }

    private void RemoveComponent(Component component, StringBuilder report)
    {
        if (component == null) return;
        string componentName = component.GetType().Name;
        Object.DestroyImmediate(component, true);
        report.AppendLine($"Removed the old {componentName} component (replaced by the Journal and HUD tracker).");
    }

    private void RenameMenuLabels(GameObject root, SerializedFieldWriter writer, StringBuilder report)
    {
        int renamed = 0;
        foreach (InputLabel label in root.GetComponentsInChildren<InputLabel>(true))
        {
            SerializedObject fields = new SerializedObject(label);
            SerializedProperty labelName = fields.FindProperty("labelName");
            if (labelName == null || labelName.stringValue != OldMenuLabel) continue;
            writer.SetString(fields, "labelName", NewMenuLabel);
            fields.ApplyModifiedPropertiesWithoutUndo();
            renamed++;
        }
        report.AppendLine($"Renamed {renamed} menu button label(s) from '{OldMenuLabel}' to '{NewMenuLabel}'.");
    }

    private Object ReadObject(Object source, string fieldName)
    {
        if (source == null) return null;
        SerializedProperty property = new SerializedObject(source).FindProperty(fieldName);
        return property != null ? property.objectReferenceValue : null;
    }

    private bool TryLoadTheme(out UIThemeSettings settings, out UITheme theme, StringBuilder report)
    {
        settings = AssetDatabase.LoadAssetAtPath<UIThemeSettings>(UIKitThemeAssetFactory.SettingsPath);
        theme = settings != null ? settings.DefaultTheme : null;
        if (theme != null) return true;
        report.AppendLine($"FAILED: no UI theme at {UIKitThemeAssetFactory.SettingsPath}.");
        return false;
    }

    private bool TryFindPrefab(out string path, StringBuilder report)
    {
        if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultPlayerPrefabPath);
        path = playerPrefab != null ? AssetDatabase.GetAssetPath(playerPrefab) : null;
        if (!string.IsNullOrEmpty(path)) return true;
        report.AppendLine($"FAILED: set the player prefab (expected at {DefaultPlayerPrefabPath}).");
        return false;
    }

    private void Finish(StringBuilder report, bool isDone)
    {
        if (isDone)
        {
            report.AppendLine();
            report.AppendLine("Next: open Prefab_Player and check the Journal and both trackers, then in Play Mode accept a quest, open the Journal, click a tracked quest, and stand by a totem event.");
            report.AppendLine("Quests not listed by any NPC have no Giver: set it on the Quest asset if you want \"Return to...\" lines.");
        }
        lastReport = report.ToString();
        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog(isDone ? "Journal and HUD tracker built" : "Journal and HUD tracker setup stopped", lastReport, "OK");
    }
}
