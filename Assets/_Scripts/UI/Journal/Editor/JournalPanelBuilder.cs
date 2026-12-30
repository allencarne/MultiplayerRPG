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
        polish.AddStagger(row, UICascadeRole.Slots);
        for (int i = 0; i < tabNames.Length; i++)
        {
            // Kit tabs come with the underline that pops in while the tab is open.
            GameObject tab = kit.Kit(UIKitPrefabFactory.TabName, row.transform, $"{tabNames[i]} Tab");
            kit.PlaceTopLeft(tab.transform, i * (TabWidth + 2f), 0f, TabWidth, TabHeight);
            shell.SetButtonLabel(tab, tabNames[i]);
            Transform mark = tab.transform.Find("Open Mark");
            mark.gameObject.SetActive(i == 0);
            kit.Record(mark.gameObject);

            tabs.Buttons[i] = tab.GetComponent<Button>();
            tabs.Labels[i] = shell.Find<TMP_Text>(tab.transform, "Label");
            tabs.Marks[i] = mark.gameObject;
        }
        return tabs;
    }

    private GameObject BuildPage(RectTransform content, string objectName)
    {
        GameObject page = kit.Empty(objectName, content);
        kit.PlaceTopLeft(page.transform, 0f, PagesTop, ContentWidth, PageHeight);
        // Rises and fades in whenever its tab opens.
        polish.AddAppear(page, UIEntranceRole.Page, UISlideFrom.Below);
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
        polish.AddAppear(empty.gameObject, UIEntranceRole.Fade, UISlideFrom.None, 0.1f);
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
            // From the right, toward the list.
            DetailsAppear = polish.AddAppear(details.Root, UIEntranceRole.Page, UISlideFrom.Right),
            ObjectiveStagger = polish.AddStagger(details.Objectives.gameObject, UICascadeRole.Rows),
            RewardStagger = polish.AddStagger(details.Rewards.gameObject, UICascadeRole.Slots),
            TrackPunch = polish.AddPunch(details.Track.gameObject, null, UIPunchRole.Nudge),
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

    // A kit group header; in a list it also slides in with the rows.
    private JournalGroupHeaderUI BuildGroupTemplate(Transform parent)
    {
        GameObject header = kit.Kit(UIKitPrefabFactory.GroupHeaderName, parent, "Group Template");
        kit.PlaceTopLeft(header.transform, 0f, 0f, ListWidth - 8f, 11f);
        polish.AddAppear(header, UIEntranceRole.Row, UISlideFrom.Left);
        TMP_Text chevron = shell.Find<TMP_Text>(header.transform, "Chevron");

        JournalGroupHeaderUI view = header.AddComponent<JournalGroupHeaderUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "button", header.GetComponent<Button>());
        writer.SetObject(fields, "label", shell.Find<TMP_Text>(header.transform, "Title"));
        writer.SetObject(fields, "chevron", chevron);
        writer.SetObject(fields, "countText", shell.Find<TMP_Text>(header.transform, "Count"));
        writer.SetObject(fields, "chevronPunch", chevron != null ? chevron.GetComponent<UIPunch>() : null);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    // A kit list row, plus the small mark that shows a quest is on the HUD tracker.
    private JournalQuestRowUI BuildRowTemplate(Transform parent)
    {
        GameObject row = kit.Kit(UIKitPrefabFactory.ListRowName, parent, "Row Template");
        kit.PlaceTopLeft(row.transform, 0f, 0f, ListWidth - 8f, 12f);
        Transform selected = row.transform.Find("Selected");
        TMP_Text label = shell.Find<TMP_Text>(row.transform, "Label");
        label.text = "Quest";
        kit.Stretch(label, 9f, 2f, 0f, 0f); // Room on the left for the tracked mark.
        kit.Record(label);

        Image tracked = shell.AddImage(row.transform, "Tracked Mark", null, shell.Highlight, false);
        kit.PlaceMiddleLeft(tracked, 3f, 3f, 3f);
        polish.AddAppear(tracked.gameObject, UIEntranceRole.Pop);
        tracked.gameObject.SetActive(false);

        JournalQuestRowUI view = row.AddComponent<JournalQuestRowUI>();
        Button button = row.GetComponent<Button>();
        UIAppear appear = row.GetComponent<UIAppear>();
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
