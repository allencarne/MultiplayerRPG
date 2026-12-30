using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Turns the player prefab's Quest Log Panel into the Journal: a kit window with five tabs
/// (Quests, Enemies, Items, Combat, Achievements). The Quests tab gets a grouped quest list on the
/// left and the chosen quest's details on the right; the others get a "coming soon" page. The
/// objective row and reward slot are copied from the Quest Info panel, so both panels match.
/// </summary>
public class JournalPanelBuilder
{
    private const float Width = 420f;
    private const float Height = 262f;
    private const float ContentWidth = Width - 8f;
    private const float TabWidth = 72f;
    private const float TabHeight = 14f;
    private const float PagesTop = 20f;
    private const float PageHeight = Height - 22f - PagesTop;
    private const float ListWidth = 128f;
    private const float DetailsX = ListWidth + 6f;
    private const float DetailsWidth = ContentWidth - DetailsX;
    private const float SlotSize = 18f;

    private readonly string[] tabNames = { "Quests", "Enemies", "Items", "Combat", "Achievements" };

    private readonly UIThemeSettings settings;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly PanelWindowShell shell;
    private readonly UIPolishFactory polish;

    // List rows slide in from the left; the details slide in from the right, toward the list.
    private readonly Vector2 rowSlideFrom = new Vector2(-10f, 0f);
    private readonly Vector2 detailsSlideFrom = new Vector2(10f, 0f);

    public JournalPanelBuilder(UIThemeSettings settings, SerializedFieldWriter writer, UIKitElements kit, PanelWindowShell shell, UIPolishFactory polish)
    {
        this.settings = settings;
        this.writer = writer;
        this.kit = kit;
        this.shell = shell;
        this.polish = polish;
    }

    private struct Tabs
    {
        public Button[] Buttons;
        public TMP_Text[] Labels;
        public GameObject[] Marks;
    }

    /// <returns>The Journal, and its Quests tab button (its first selected element for controllers).</returns>
    public (JournalPanelUI journal, GameObject firstSelected) Build(RectTransform panel, JournalSources sources, StringBuilder report)
    {
        PanelWindowShell.Window window = shell.Rebuild(panel, new Vector2(Width, Height), "Journal", report);
        panel.name = "Journal Panel";
        RectTransform content = window.Content;

        Tabs tabs = BuildTabs(content);
        GameObject divider = kit.Kit(UIKitPrefabFactory.DividerName, content, "Tab Divider");
        kit.PlaceTopLeft(divider.transform, 0f, TabHeight + 3f, ContentWidth, 1f);

        GameObject[] pages = new GameObject[tabNames.Length];
        JournalQuestsTab questsTab = BuildQuestsPage(content, sources, report, out pages[0]);
        for (int i = 1; i < tabNames.Length; i++) pages[i] = BuildComingSoonPage(content, tabNames[i]);

        if (!panel.TryGetComponent(out JournalPanelUI journal)) journal = panel.gameObject.AddComponent<JournalPanelUI>();
        SerializedObject fields = new SerializedObject(journal);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "playerUI", sources.PlayerUI);
        writer.SetObject(fields, "questsTab", questsTab);
        writer.SetObjectArray(fields, "tabButtons", tabs.Buttons);
        writer.SetObjectArray(fields, "tabLabels", tabs.Labels);
        writer.SetObjectArray(fields, "tabMarks", tabs.Marks);
        writer.SetObjectArray(fields, "tabPages", pages);
        fields.ApplyModifiedPropertiesWithoutUndo();

        shell.RemoveOldWindow(panel, report);
        report.AppendLine($"Built the Journal ({Width}x{Height}) with {tabNames.Length} tabs; only Quests has content for now.");
        return (journal, tabs.Buttons[0].gameObject);
    }

    private Tabs BuildTabs(RectTransform content)
    {
        Tabs tabs = new Tabs
        {
            Buttons = new Button[tabNames.Length],
            Labels = new TMP_Text[tabNames.Length],
            Marks = new GameObject[tabNames.Length],
        };
        // The tabs pop in one after another as the Journal opens.
        GameObject row = kit.Empty("Tabs", content);
        kit.PlaceTopLeft(row.transform, 0f, 0f, ContentWidth, TabHeight);
        polish.AddStagger(row, 0.06f, 0.035f);
        for (int i = 0; i < tabNames.Length; i++)
        {
            GameObject tab = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, $"{tabNames[i]} Tab");
            kit.PlaceTopLeft(tab.transform, i * (TabWidth + 2f), 0f, TabWidth, TabHeight);
            shell.SetButtonLabel(tab, tabNames[i]);
            TMP_Text label = shell.Find<TMP_Text>(tab.transform, "Label");
            // The Journal colours the open tab's label, so the theme mustn't overwrite it.
            if (label != null) kit.ThemeText(label, UITextStyleRole.Body, UITextColorRole.Secondary, false);

            Image mark = shell.AddImage(tab.transform, "Open Mark", null, shell.Highlight, false);
            kit.Place(mark, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(TabWidth - 12f, 1f));
            // The line grows out from the middle of the tab that opens.
            polish.AddAppear(mark.gameObject, new UIAppearSettings { Fade = false, FromScale = 0f, Duration = 0.25f });
            mark.gameObject.SetActive(i == 0);

            tabs.Buttons[i] = tab.GetComponent<Button>();
            tabs.Labels[i] = label;
            tabs.Marks[i] = mark.gameObject;
        }
        return tabs;
    }

    private GameObject BuildPage(RectTransform content, string objectName)
    {
        GameObject page = kit.Empty(objectName, content);
        kit.PlaceTopLeft(page.transform, 0f, PagesTop, ContentWidth, PageHeight);
        // Rises and fades in whenever its tab opens.
        polish.AddAppear(page, new UIAppearSettings { FromOffset = new Vector2(0f, -6f), Duration = 0.25f, HideDuration = 0f });
        return page;
    }

    private GameObject BuildComingSoonPage(RectTransform content, string tabName)
    {
        GameObject page = BuildPage(content, $"{tabName} Page");
        TMP_Text text = kit.Text(UIKitPrefabFactory.TextName, page.transform, "Coming Soon", $"{tabName}\nComing soon.", UITextStyleRole.Body, UITextColorRole.Secondary, TextAlignmentOptions.Center);
        kit.Stretch(text, 0f, 0f, 0f, 0f);
        page.SetActive(false);
        return page;
    }

    private JournalQuestsTab BuildQuestsPage(RectTransform content, JournalSources sources, StringBuilder report, out GameObject page)
    {
        page = BuildPage(content, "Quests Page");
        Transform templates = kit.Empty("Templates (copied at runtime)", page.transform).transform;
        templates.gameObject.SetActive(false);

        RectTransform listContent = shell.BuildScrollList(page.transform, "Quest List");
        kit.PlaceTopLeft(listContent.parent.parent, 0f, 0f, ListWidth, PageHeight);
        JournalGroupHeaderUI groupTemplate = BuildGroupTemplate(templates);
        JournalQuestRowUI rowTemplate = BuildRowTemplate(templates);
        QuestObjectiveRowUI objectiveTemplate = CopyTemplate<QuestObjectiveRowUI>(sources.QuestInfo, "objectiveTemplate", templates, "Objective Template", report);
        QuestRewardSlotUI rewardTemplate = CopyTemplate<QuestRewardSlotUI>(sources.QuestInfo, "rewardTemplate", templates, "Reward Slot Template", report);

        Details details = BuildDetails(page.transform);
        TMP_Text empty = kit.Text(UIKitPrefabFactory.TextName, page.transform, "Empty Text", "No quests yet.", UITextStyleRole.Body, UITextColorRole.Secondary, TextAlignmentOptions.Center);
        empty.textWrappingMode = TextWrappingModes.Normal;
        kit.PlaceTopLeft(empty, DetailsX, 70f, DetailsWidth, 40f);
        polish.AddAppear(empty.gameObject, new UIAppearSettings { Delay = 0.1f, Duration = 0.4f });
        empty.gameObject.SetActive(false);
        Juice juice = AddDetailsJuice(details, objectiveTemplate);

        JournalQuestsTab tab = page.AddComponent<JournalQuestsTab>();
        SerializedObject fields = new SerializedObject(tab);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "player", sources.Player);
        writer.SetObject(fields, "playerQuest", sources.PlayerQuest);
        writer.SetObject(fields, "playerStats", sources.PlayerStats);
        writer.SetObject(fields, "tracking", sources.Tracking);
        writer.SetObject(fields, "questList", sources.QuestList);
        writer.SetObject(fields, "richText", sources.RichText);
        writer.SetObject(fields, "listContent", listContent);
        writer.SetObject(fields, "groupTemplate", groupTemplate);
        writer.SetObject(fields, "rowTemplate", rowTemplate);
        writer.SetObject(fields, "details", details.Root);
        writer.SetObject(fields, "emptyText", empty);
        writer.SetObject(fields, "titleText", details.Title);
        writer.SetObject(fields, "levelText", details.Level);
        writer.SetObject(fields, "giverText", details.Giver);
        writer.SetObject(fields, "stateText", details.State);
        writer.SetObject(fields, "descriptionText", details.Story);
        writer.SetObject(fields, "descriptionScroll", details.StoryScroll);
        writer.SetObject(fields, "objectiveTemplate", objectiveTemplate);
        writer.SetObject(fields, "objectiveArea", details.Objectives);
        writer.SetObject(fields, "rewardTemplate", rewardTemplate);
        writer.SetObject(fields, "rewardArea", details.Rewards);
        writer.SetObject(fields, "goldIcon", ReadObject(sources.QuestInfo, "goldIcon"));
        writer.SetObject(fields, "expIcon", ReadObject(sources.QuestInfo, "expIcon"));
        writer.SetObject(fields, "hintText", details.Hint);
        writer.SetObject(fields, "trackButton", details.Track);
        writer.SetObject(fields, "trackLabel", shell.Find<TMP_Text>(details.Track.transform, "Label"));
        writer.SetObject(fields, "detailsAppear", juice.DetailsAppear);
        writer.SetObject(fields, "objectiveStagger", juice.ObjectiveStagger);
        writer.SetObject(fields, "rewardStagger", juice.RewardStagger);
        writer.SetObject(fields, "trackPunch", juice.TrackPunch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        if (sources.QuestList == null) report.AppendLine("WARNING: no QuestList found: set it on the Journal's Quests Page by hand.");
        return tab;
    }

    private struct Juice
    {
        public UIAppear DetailsAppear;
        public UIStaggerChildren ObjectiveStagger;
        public UIStaggerChildren RewardStagger;
        public UIPunch TrackPunch;
    }

    // A newly picked quest slides in, then its objectives fade in one by one and its rewards pop in
    // like inventory slots.
    private Juice AddDetailsJuice(Details details, QuestObjectiveRowUI objectiveTemplate)
    {
        Juice juice = new Juice
        {
            DetailsAppear = polish.AddAppear(details.Root, new UIAppearSettings { FromOffset = detailsSlideFrom, Duration = 0.3f, HideDuration = 0f }),
            ObjectiveStagger = polish.AddStagger(details.Objectives.gameObject, 0.1f, 0.05f),
            RewardStagger = polish.AddStagger(details.Rewards.gameObject, 0.16f, 0.06f),
            TrackPunch = polish.AddPunch(details.Track.gameObject, null, 12f),
        };
        if (objectiveTemplate == null) return juice;

        // Objective rows are too wide to pop whole, so they fade instead.
        if (!objectiveTemplate.TryGetComponent(out CanvasGroup group)) group = objectiveTemplate.gameObject.AddComponent<CanvasGroup>();
        if (!objectiveTemplate.TryGetComponent(out UIRevealParts reveal)) reveal = objectiveTemplate.gameObject.AddComponent<UIRevealParts>();
        SerializedObject fields = new SerializedObject(reveal);
        writer.SetObject(fields, "fadeGroup", group);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return juice;
    }

    private JournalGroupHeaderUI BuildGroupTemplate(Transform parent)
    {
        GameObject header = kit.Empty("Group Template", parent);
        kit.PlaceTopLeft(header.transform, 0f, 0f, ListWidth - 8f, 11f);
        shell.SetLayout(header, 11f);
        Button button = shell.AddStripButton(header);

        TMP_Text chevron = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Chevron", "-", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Center);
        kit.PlaceTopLeft(chevron, 1f, 1f, 6f, 9f);
        TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, header.transform, "Label", "In Progress (0)", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Left);
        kit.Stretch(label, 9f, 1f, 1f, 1f);
        polish.AddLayoutAppear(header, rowSlideFrom, 0.3f, 0.02f);
        UIPunch chevronPunch = polish.AddPunch(chevron.gameObject, null, 20f);

        JournalGroupHeaderUI view = header.AddComponent<JournalGroupHeaderUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "button", button);
        writer.SetObject(fields, "label", label);
        writer.SetObject(fields, "chevron", chevron);
        writer.SetObject(fields, "chevronPunch", chevronPunch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private JournalQuestRowUI BuildRowTemplate(Transform parent)
    {
        GameObject row = kit.Empty("Row Template", parent);
        kit.PlaceTopLeft(row.transform, 0f, 0f, ListWidth - 8f, 12f);
        shell.SetLayout(row, 12f);
        Button button = shell.AddStripButton(row);

        Color selectedColor = shell.Highlight;
        selectedColor.a = 0.22f;
        Image selected = shell.AddImage(row.transform, "Selected", null, selectedColor, false);
        kit.Stretch(selected.transform, 0f, 0f, 0f, 0f);
        selected.gameObject.SetActive(false);

        Image tracked = shell.AddImage(row.transform, "Tracked Mark", null, shell.Highlight, false);
        kit.PlaceMiddleLeft(tracked, 3f, 3f, 3f);
        tracked.gameObject.SetActive(false);

        TMP_Text label = kit.Text(UIKitPrefabFactory.TextName, row.transform, "Label", "Quest", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.Left);
        kit.ThemeText(label, UITextStyleRole.Body, UITextColorRole.Primary, false);
        label.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(label, 9f, 2f, 0f, 0f);

        UILayoutAppear appear = polish.AddLayoutAppear(row, rowSlideFrom, 0.3f, 0.02f);
        polish.AddAppear(selected.gameObject, new UIAppearSettings { Duration = 0.15f, HideDuration = 0f });
        polish.AddAppear(tracked.gameObject, new UIAppearSettings { Fade = false, FromScale = 0f, Duration = 0.3f, HideDuration = 0f });

        JournalQuestRowUI view = row.AddComponent<JournalQuestRowUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "button", button);
        writer.SetObject(fields, "label", label);
        writer.SetObject(fields, "trackedMark", tracked.gameObject);
        writer.SetObject(fields, "selectedMark", selected.gameObject);
        writer.SetObject(fields, "appear", appear);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private struct Details
    {
        public GameObject Root;
        public TMP_Text Title;
        public TMP_Text Level;
        public TMP_Text Giver;
        public TMP_Text State;
        public TMP_Text Story;
        public ScrollRect StoryScroll;
        public Transform Objectives;
        public Transform Rewards;
        public TMP_Text Hint;
        public Button Track;
    }

    // One column, so the story gives up room to quests with many objectives.
    private Details BuildDetails(Transform page)
    {
        Details details = new Details { Root = kit.Empty("Details", page) };
        kit.PlaceTopLeft(details.Root.transform, DetailsX, 0f, DetailsWidth, PageHeight);
        shell.AddColumn(details.Root, 2f, new RectOffset(0, 0, 0, 0));
        Transform column = details.Root.transform;

        GameObject titleRow = kit.Empty("Title Row", column);
        shell.SetLayout(titleRow, 13f);
        details.Title = kit.Text(UIKitPrefabFactory.TextHeaderName, titleRow.transform, "Title", "Quest", UITextStyleRole.Header, UITextColorRole.Accent, TextAlignmentOptions.Left);
        details.Title.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(details.Title, 0f, 62f, 0f, 0f);
        details.Level = kit.Text(UIKitPrefabFactory.TextSmallName, titleRow.transform, "Level", "Req. Lv 1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Right);
        kit.PlaceTopRight(details.Level, 0f, 2f, 60f, 9f);

        GameObject giverRow = kit.Empty("Giver Row", column);
        shell.SetLayout(giverRow, 9f);
        details.Giver = kit.Text(UIKitPrefabFactory.TextSmallName, giverRow.transform, "Giver", "From Someone", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.Stretch(details.Giver, 0f, 72f, 0f, 0f);
        details.State = kit.Text(UIKitPrefabFactory.TextSmallName, giverRow.transform, "State", "In Progress", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Right);
        kit.ThemeText(details.State, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        kit.PlaceTopRight(details.State, 0f, 0f, 70f, 9f);

        GameObject divider = kit.Kit(UIKitPrefabFactory.DividerName, column, "Divider");
        shell.SetLayout(divider, 1f);

        (details.Story, details.StoryScroll) = shell.BuildStory(column, 64f, 30f);

        AddLabel(column, "Objectives Label", "Objectives");
        GameObject objectives = kit.Empty("Objectives", column);
        shell.AddColumn(objectives, 2f, null);
        details.Objectives = objectives.transform;

        AddLabel(column, "Rewards Label", "Rewards");
        GameObject rewards = kit.Empty("Rewards", column);
        shell.SetLayout(rewards, SlotSize);
        shell.AddRow(rewards, 2f);
        details.Rewards = rewards.transform;

        GameObject footer = kit.Empty("Footer", column);
        shell.SetLayout(footer, 14f);
        details.Hint = kit.Text(UIKitPrefabFactory.TextSmallName, footer.transform, "Hint", string.Empty, UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.ThemeText(details.Hint, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        details.Hint.overflowMode = TextOverflowModes.Ellipsis;
        kit.Stretch(details.Hint, 0f, 62f, 3f, 0f);
        GameObject track = kit.Kit(UIKitPrefabFactory.ButtonName, footer.transform, "Track Button");
        kit.PlaceTopRight(track.transform, 0f, 0f, 56f, 14f);
        shell.SetButtonLabel(track, "Track");
        details.Track = track.GetComponent<Button>();
        return details;
    }

    private void AddLabel(Transform parent, string objectName, string value)
    {
        TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value, UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Left);
        shell.SetLayout(label.gameObject, 9f);
    }

    private T CopyTemplate<T>(QuestInfoPanel questInfo, string fieldName, Transform parent, string objectName, StringBuilder report) where T : Component
    {
        T source = ReadObject(questInfo, fieldName) as T;
        if (source == null)
        {
            report.AppendLine($"WARNING: the Quest Info panel has no {fieldName}: set the Journal's {objectName} by hand.");
            return null;
        }
        GameObject copy = Object.Instantiate(source.gameObject, parent);
        copy.name = objectName;
        copy.SetActive(true);
        return copy.GetComponent<T>();
    }

    private Object ReadObject(Object source, string fieldName)
    {
        if (source == null) return null;
        SerializedProperty property = new SerializedObject(source).FindProperty(fieldName);
        return property != null ? property.objectReferenceValue : null;
    }
}
