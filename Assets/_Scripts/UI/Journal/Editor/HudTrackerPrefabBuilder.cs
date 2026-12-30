using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the HUD tracker prefab, and a mobile variant of it with taller rows, bigger text
/// and an always-visible ✕. Both HUDs then hold an instance, so a change to the prefab shows on both.
/// Built in a preview scene, so the open scene isn't touched.
/// </summary>
public class HudTrackerPrefabBuilder
{
    public const string Folder = "Assets/Prefabs/UI/Tracker";
    public const string PrefabPath = Folder + "/Prefab_UI_Tracker.prefab";
    public const string MobilePrefabPath = Folder + "/Prefab_UI_Tracker_Mobile.prefab";
    public const float PcWidth = 150f;
    public const float MobileWidth = 172f;

    private const string TemplatesName = "Templates (copied at runtime)";

    private readonly UIThemeSettings settings;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly PanelWindowShell shell;
    private readonly UIPolishFactory polish;

    // Things slide in from the nearest screen edge: the PC tracker sits top-right, mobile's on the left.
    private readonly Vector2 slideFrom = new Vector2(14f, 0f);
    private readonly Vector2 mobileSlideFrom = new Vector2(-14f, 0f);

    public HudTrackerPrefabBuilder(UIThemeSettings settings, SerializedFieldWriter writer, UIKitElements kit, PanelWindowShell shell, UIPolishFactory polish)
    {
        this.settings = settings;
        this.writer = writer;
        this.kit = kit;
        this.shell = shell;
        this.polish = polish;
    }

    /// <returns>The PC prefab and the mobile variant, or nulls if saving failed.</returns>
    public (GameObject pc, GameObject mobile) Build(StringBuilder report)
    {
        EnsureFolder();
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject root = BuildTracker(scene);
            GameObject pc = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool isPcSaved);
            Object.DestroyImmediate(root);
            if (!isPcSaved)
            {
                report.AppendLine($"FAILED to save {PrefabPath}.");
                return (null, null);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(pc, scene);
            MakeMobile(instance);
            GameObject mobile = PrefabUtility.SaveAsPrefabAsset(instance, MobilePrefabPath, out bool isMobileSaved);
            Object.DestroyImmediate(instance);
            if (!isMobileSaved) report.AppendLine($"FAILED to save {MobilePrefabPath}.");
            else report.AppendLine($"Built the tracker prefab ({PrefabPath}) and its mobile variant.");
            return (pc, isMobileSaved ? mobile : null);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(Folder)) return;
        AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Tracker");
    }

    private GameObject BuildTracker(Scene scene)
    {
        GameObject root = new GameObject("Prefab_UI_Tracker", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");
        SceneManager.MoveGameObjectToScene(root, scene);
        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, 0f);
        shell.AddColumn(root, 3f, null);
        root.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform templates = kit.Empty(TemplatesName, root.transform).transform;
        templates.gameObject.SetActive(false);
        Section events = BuildSection(root.transform, "Events Section", "Events");
        Section quests = BuildSection(root.transform, "Quests Section", "Quests");
        TrackerEventEntryUI eventTemplate = BuildEventTemplate(templates);
        TrackerQuestEntryUI questTemplate = BuildQuestTemplate(templates);

        HudTrackerUI view = root.AddComponent<HudTrackerUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "eventSection", events.View);
        writer.SetObject(fields, "eventArea", events.Body);
        writer.SetObject(fields, "eventTemplate", eventTemplate);
        writer.SetObject(fields, "questSection", quests.View);
        writer.SetObject(fields, "questArea", quests.Body);
        writer.SetObject(fields, "questTemplate", questTemplate);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    private struct Section
    {
        public TrackerSectionUI View;
        public Transform Body;
    }

    private Section BuildSection(Transform parent, string objectName, string title)
    {
        GameObject section = kit.Kit(UIKitPrefabFactory.PanelInsetName, parent, objectName);
        // The panel mustn't swallow clicks meant for the game around the tracker.
        if (section.TryGetComponent(out Image background)) background.raycastTarget = false;
        shell.AddColumn(section, 2f, new RectOffset(4, 4, 2, 4));

        GameObject header = kit.Empty("Header", section.transform);
        shell.SetLayout(header, 11f);
        Button button = shell.AddStripButton(header);
        TMP_Text chevron = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Chevron", "-", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Center);
        kit.Place(chevron, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(3.5f, 0f), new Vector2(7f, 9f));
        TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Title", title, UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Left);
        kit.Stretch(label, 9f, 20f, 0f, 0f);
        TMP_Text count = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Count", "0", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Right);
        kit.Place(count, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-1f, 0f), new Vector2(18f, 9f));

        GameObject body = kit.Empty("Entries", section.transform);
        shell.AddColumn(body, 4f, new RectOffset(0, 0, 1, 0));

        // Sections slide in one after the other when the HUD appears.
        UILayoutAppear appear = polish.AddLayoutAppear(section, slideFrom, 0.35f, 0.1f);
        UIPunch countPunch = polish.AddPunch(count.gameObject, null, 25f);
        UIPunch chevronPunch = polish.AddPunch(chevron.gameObject, null, 20f);

        TrackerSectionUI view = section.AddComponent<TrackerSectionUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "header", button);
        writer.SetObject(fields, "countText", count);
        writer.SetObject(fields, "chevronText", chevron);
        writer.SetObject(fields, "body", body);
        writer.SetObject(fields, "appear", appear);
        writer.SetObject(fields, "countPunch", countPunch);
        writer.SetObject(fields, "chevronPunch", chevronPunch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return new Section { View = view, Body = body.transform };
    }

    private TrackerQuestEntryUI BuildQuestTemplate(Transform parent)
    {
        GameObject entry = kit.Empty("Quest Template", parent);
        kit.PlaceTopLeft(entry.transform, 0f, 0f, PcWidth - 8f, 20f);
        shell.AddColumn(entry, 0f, null);
        // Invisible, so hovering anywhere on the quest shows its ✕.
        Image hoverArea = entry.AddComponent<Image>();
        hoverArea.color = Color.clear;

        GameObject titleRow = kit.Empty("Title Row", entry.transform);
        shell.SetLayout(titleRow, 10f);
        Button titleButton = shell.AddStripButton(titleRow);
        TMP_Text title = kit.Text(UIKitPrefabFactory.TextName, titleRow.transform, "Title", "Quest", UITextStyleRole.Body, UITextColorRole.Accent, TextAlignmentOptions.Left);
        title.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(title, 0f, 11f, 0f, 0f);

        GameObject untrack = kit.Empty("Untrack Button", titleRow.transform);
        kit.PlaceTopRight(untrack.transform, 0f, 0f, 10f, 10f);
        Button untrackButton = shell.AddStripButton(untrack);
        TMP_Text cross = kit.Text(UIKitPrefabFactory.TextSmallName, untrack.transform, "Label", "x", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Center);
        kit.Stretch(cross, 0f, 0f, 0f, 0f);

        GameObject lines = kit.Empty("Lines", entry.transform);
        shell.AddColumn(lines, 0f, new RectOffset(5, 0, 0, 0));
        TMP_Text line = kit.Text(UIKitPrefabFactory.TextSmallName, lines.transform, "Line Template", "Objective", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        kit.ThemeText(line, UITextStyleRole.Small, UITextColorRole.Primary, false);
        line.textWrappingMode = TextWrappingModes.Normal;
        // Left-aligned text punches from its left edge, or it would seem to jump sideways.
        SetLeftPivot(line.rectTransform);
        SetLeftPivot(title.rectTransform);
        polish.AddPunch(line.gameObject, line, 10f);
        UIPunch titlePunch = polish.AddPunch(title.gameObject, title, 12f);
        line.gameObject.SetActive(false);
        UILayoutAppear appear = polish.AddLayoutAppear(entry, slideFrom, 0.32f, 0.06f);

        TrackerQuestEntryUI view = entry.AddComponent<TrackerQuestEntryUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "titleButton", titleButton);
        writer.SetObject(fields, "title", title);
        writer.SetObject(fields, "untrackButton", untrackButton);
        writer.SetObject(fields, "lineTemplate", line);
        writer.SetObject(fields, "lineArea", lines.transform);
        writer.SetBool(fields, "showsUntrackOnHover", true);
        writer.SetObject(fields, "appear", appear);
        writer.SetObject(fields, "titlePunch", titlePunch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private TrackerEventEntryUI BuildEventTemplate(Transform parent)
    {
        GameObject entry = kit.Empty("Event Template", parent);
        kit.PlaceTopLeft(entry.transform, 0f, 0f, PcWidth - 8f, 30f);
        shell.AddColumn(entry, 1f, null);

        TMP_Text eventName = kit.Text(UIKitPrefabFactory.TextName, entry.transform, "Name", "Event", UITextStyleRole.Body, UITextColorRole.Accent, TextAlignmentOptions.Left);
        kit.ThemeText(eventName, UITextStyleRole.Body, UITextColorRole.Accent, false);
        TMP_Text objective = kit.Text(UIKitPrefabFactory.TextSmallName, entry.transform, "Objective", "0/3 Enemies", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.ThemeText(objective, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        RectTransform progressFill = shell.AddBar(entry.transform, "Progress Bar", 3f, shell.Accent);
        TMP_Text timer = kit.Text(UIKitPrefabFactory.TextSmallName, entry.transform, "Timer", "30s left", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.ThemeText(timer, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        RectTransform timerFill = shell.AddBar(entry.transform, "Timer Bar", 2f, kit.Theme.GetTextColor(UITextColorRole.Secondary));

        foreach (TMP_Text text in new[] { eventName, objective, timer }) SetLeftPivot(text.rectTransform);
        UIPunch namePunch = polish.AddPunch(eventName.gameObject, eventName, 12f);
        UIPunch objectivePunch = polish.AddPunch(objective.gameObject, objective, 12f);
        UIPunch timerPunch = polish.AddPunch(timer.gameObject, timer, 10f);
        UILayoutAppear appear = polish.AddLayoutAppear(entry, slideFrom, 0.35f, 0.06f);

        TrackerEventEntryUI view = entry.AddComponent<TrackerEventEntryUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "nameText", eventName);
        writer.SetObject(fields, "objectiveText", objective);
        writer.SetObject(fields, "timerText", timer);
        writer.SetObject(fields, "progressFill", progressFill);
        writer.SetObject(fields, "progressFillImage", progressFill.GetComponent<Image>());
        writer.SetObject(fields, "timerFill", timerFill);
        writer.SetObject(fields, "appear", appear);
        writer.SetObject(fields, "namePunch", namePunch);
        writer.SetObject(fields, "objectivePunch", objectivePunch);
        writer.SetObject(fields, "timerPunch", timerPunch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    // Phones have no hover and need bigger touch targets, so rows grow and the ✕ always shows.
    private void MakeMobile(GameObject instance)
    {
        Transform root = instance.transform;
        foreach (UILayoutAppear appear in root.GetComponentsInChildren<UILayoutAppear>(true))
        {
            SerializedObject appearFields = new SerializedObject(appear);
            writer.SetVector2(appearFields, "fromOffset", mobileSlideFrom);
            appearFields.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach (TrackerSectionUI section in root.GetComponentsInChildren<TrackerSectionUI>(true))
        {
            Transform header = section.transform.Find("Header");
            if (header == null) continue;
            shell.SetLayout(header.gameObject, 15f);
            Restyle(header, "Title", UITextStyleRole.Body, true);
            Restyle(header, "Count", UITextStyleRole.Body, true);
            Restyle(header, "Chevron", UITextStyleRole.Body, true);
        }

        TrackerQuestEntryUI quest = root.GetComponentInChildren<TrackerQuestEntryUI>(true);
        if (quest != null)
        {
            Transform titleRow = quest.transform.Find("Title Row");
            if (titleRow != null) shell.SetLayout(titleRow.gameObject, 14f);
            Restyle(quest.transform, "Title", UITextStyleRole.Header, true);
            Restyle(quest.transform, "Line Template", UITextStyleRole.Body, false);
            RectTransform untrack = shell.Find<RectTransform>(quest.transform, "Untrack Button");
            if (untrack != null) kit.PlaceTopRight(untrack, 0f, 0f, 14f, 14f);
            Restyle(untrack, "Label", UITextStyleRole.Body, true);
            SerializedObject fields = new SerializedObject(quest);
            writer.SetBool(fields, "showsUntrackOnHover", false);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        TrackerEventEntryUI eventEntry = root.GetComponentInChildren<TrackerEventEntryUI>(true);
        if (eventEntry == null) return;
        Restyle(eventEntry.transform, "Name", UITextStyleRole.Header, false);
        Restyle(eventEntry.transform, "Objective", UITextStyleRole.Body, false);
        Restyle(eventEntry.transform, "Timer", UITextStyleRole.Body, false);
        SetHeight(eventEntry.transform, "Progress Bar", 4f);
        SetHeight(eventEntry.transform, "Timer Bar", 3f);
    }

    private void Restyle(Transform parent, string objectName, UITextStyleRole style, bool applyColor)
    {
        if (parent == null) return;
        TMP_Text text = shell.Find<TMP_Text>(parent, objectName);
        if (text == null || !text.TryGetComponent(out ThemedText themed)) return;
        UITextColorRole colorRole = (UITextColorRole)new SerializedObject(themed).FindProperty("colorRole").enumValueIndex;
        kit.ThemeText(text, style, colorRole, applyColor);
    }

    // Moving the pivot moves the rect, so its edges are put back where they were.
    private void SetLeftPivot(RectTransform rect)
    {
        Vector2 offsetMin = rect.offsetMin;
        Vector2 offsetMax = rect.offsetMax;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private void SetHeight(Transform parent, string objectName, float height)
    {
        RectTransform target = shell.Find<RectTransform>(parent, objectName);
        if (target != null) shell.SetLayout(target.gameObject, height);
    }
}
