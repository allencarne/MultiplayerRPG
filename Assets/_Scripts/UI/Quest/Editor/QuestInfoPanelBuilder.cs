using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the new Quest Info panel inside the player prefab's "Quest Info Panel": a kit
/// window whose content is one vertical layout (header line, scrolling story, objectives,
/// starter items and rewards, a message line, buttons), so the story box gives up room when a
/// quest has more objectives.
/// </summary>
public class QuestInfoPanelBuilder
{
    private const string GoldIconPath = "Assets/Art/Icons/Item Icons/Currency/Spr_Icon_Currency_Coin.png";
    private const string ExpIconPath = "Assets/Art/Icons/Item Icons/Misc/EXP Icon.png";
    private const float SlotSize = 18f;
    private const float ButtonWidth = 56f;
    private const float ButtonHeight = 14f;
    private const float PortraitSize = 28f;
    // A little above the head's centre (about 1.65), so the face fills the small frame.
    private const float PortraitCameraHeight = 1.6f;
    // The inventory's preview rig is at y -10000 and the dialogue portrait's at -9800.
    private const float RigWorldY = -9700f;

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly MigratedPanelShell shell;

    public QuestInfoPanelBuilder(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, MigratedPanelShell shell)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    /// <returns>The Accept button, the panel's first selected element for controllers.</returns>
    public GameObject Build(QuestInfoPanel panel, StringBuilder report)
    {
        Button oldDecline = shell.Find<Button>(shell.FindOldButtonRoot(panel.transform), "Decline Button");
        MigratedPanelShell.Window window = shell.Rebuild((RectTransform)panel.transform, new Vector2(236f, 246f), null, "Quest", report);
        RectTransform content = window.Content;
        shell.AddColumn(content.gameObject, 3f, new RectOffset(2, 2, 1, 1));

        Transform templates = kit.Empty("Templates (copied at runtime)", content).transform;
        templates.gameObject.SetActive(false);
        QuestObjectiveRowUI objectiveTemplate = BuildObjectiveTemplate(templates);
        QuestRewardSlotUI rewardTemplate = BuildRewardTemplate(templates);

        GiverRow giver = BuildGiverRow(content, report);
        (TMP_Text story, ScrollRect scroll, Scrollbar scrollbar) = BuildStory(content);
        AddLabel(content, "Objectives Label", "Objectives");
        GameObject objectives = BuildObjectiveArea(content);
        BuildRewardsRow(content, out GameObject starterGroup, out Transform starterSlots, out Transform rewardSlots);
        TMP_Text message = BuildMessage(content);
        ButtonRow buttons = BuildButtons(content);

        UnityEventTools.AddPersistentListener(buttons.Accept.onClick, new UnityAction(panel.AcceptButton));
        kit.Record(buttons.Accept);
        shell.CopyClick(oldDecline, buttons.Decline, "Decline button", report);
        SetScrollbarNavigation(scrollbar, buttons.Accept);

        SerializedObject fields = new SerializedObject(panel);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "titleText", window.Title);
        writer.SetObject(fields, "giverText", giver.Name);
        writer.SetObject(fields, "giverDetailText", giver.Detail);
        writer.SetObject(fields, "giverPortrait", giver.Portrait);
        writer.SetObject(fields, "stateText", giver.State);
        writer.SetObject(fields, "descriptionText", story);
        writer.SetObject(fields, "descriptionScroll", scroll);
        writer.SetObject(fields, "messageText", message);
        writer.SetObject(fields, "objectiveTemplate", objectiveTemplate);
        writer.SetObject(fields, "objectiveArea", objectives.transform);
        writer.SetObject(fields, "rewardTemplate", rewardTemplate);
        writer.SetObject(fields, "rewardArea", rewardSlots);
        writer.SetObject(fields, "starterGroup", starterGroup);
        writer.SetObject(fields, "starterArea", starterSlots);
        writer.SetObject(fields, "goldIcon", LoadSprite(GoldIconPath, report));
        writer.SetObject(fields, "expIcon", LoadSprite(ExpIconPath, report));
        writer.SetObject(fields, "acceptButton", buttons.Accept);
        writer.SetObject(fields, "acceptLabel", shell.Find<TMP_Text>(buttons.Accept.transform, "Label"));
        writer.SetObject(fields, "declineButton", buttons.Decline);
        writer.SetObject(fields, "declineLabel", shell.Find<TMP_Text>(buttons.Decline.transform, "Label"));
        writer.SetObject(fields, "closeButton", window.CloseButton);
        writer.SetObject(fields, "turnInGlow", buttons.Glow);
        writer.SetObjectArray(fields, "replayStaggers", new Object[]
        {
            objectives.GetComponent<UIStaggerChildren>(),
            starterSlots.GetComponent<UIStaggerChildren>(),
            rewardSlots.GetComponent<UIStaggerChildren>(),
        });
        fields.ApplyModifiedPropertiesWithoutUndo();
        shell.RemoveOldWindow(panel.transform, report);
        report.AppendLine("Built the Quest Info panel with the quest giver's live portrait, and wired QuestInfoPanel.");
        return buttons.Accept.gameObject;
    }

    private struct GiverRow
    {
        public NPCPortraitUI Portrait;
        public TMP_Text Name;
        public TMP_Text Detail;
        public TMP_Text State;
    }

    // A close-up of the giver's face (24x24 texture pixels), their name with icons, and the quest's state.
    private GiverRow BuildGiverRow(RectTransform content, StringBuilder report)
    {
        GameObject row = kit.Empty("Giver Row", content);
        shell.SetLayout(row, PortraitSize);

        NPCPortraitUI portrait = shell.BuildPortrait(row.transform, "Giver Portrait", PortraitSize, 2f, PortraitCameraHeight, new Vector3(-10000f, RigWorldY, 0f), report);
        polish.AddAppear(portrait.gameObject, new UIAppearSettings { Delay = 0.08f, FromScale = 0.6f });

        TMP_Text giverName = kit.Text(UIKitPrefabFactory.TextName, row.transform, "Giver Name", "Someone", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.Left);
        kit.Stretch(giverName, PortraitSize + 4f, 72f, 2f, PortraitSize - 14f);
        giverName.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(giverName);

        TMP_Text detail = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Giver Detail", "Villager - Lv 1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.Stretch(detail, PortraitSize + 4f, 0f, 15f, 4f);

        TMP_Text state = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, "State", "New", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Right);
        kit.ThemeText(state, UITextStyleRole.Small, UITextColorRole.Accent, false);
        kit.PlaceTopRight(state, 0f, 3f, 70f, 9f);
        return new GiverRow { Portrait = portrait, Name = giverName, Detail = detail, State = state };
    }

    private (TMP_Text story, ScrollRect scroll, Scrollbar scrollbar) BuildStory(RectTransform content)
    {
        GameObject story = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Story");
        shell.SetLayout(story, 60f, 34f, 1f);

        RectTransform viewport = (RectTransform)kit.Empty("Viewport", story.transform).transform;
        kit.Stretch(viewport, 4f, 8f, 3f, 3f);
        viewport.gameObject.AddComponent<RectMask2D>();
        // Invisible, so the mouse wheel scrolls anywhere over the text.
        Image wheelTarget = viewport.gameObject.AddComponent<Image>();
        wheelTarget.color = Color.clear;

        TMP_Text text = kit.Text(UIKitPrefabFactory.TextName, viewport, "Story Text", "Quest story.", UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(0f, 12f);
        ContentSizeFitter fitter = text.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        kit.Record(text);

        Scrollbar scrollbar = BuildScrollbar(story.transform);
        ScrollRect scroll = story.AddComponent<ScrollRect>();
        scroll.content = textRect;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 10f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (text, scroll, scrollbar);
    }

    private Scrollbar BuildScrollbar(Transform parent)
    {
        GameObject bar = kit.Empty("Scrollbar", parent);
        RectTransform rect = (RectTransform)bar.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(-5f, 3f);
        rect.offsetMax = new Vector2(-2f, -3f);
        Color trackColor = shell.Disabled;
        trackColor.a = 0.35f;
        Image track = bar.AddComponent<Image>();
        track.color = trackColor;

        GameObject area = kit.Empty("Sliding Area", bar.transform);
        kit.Stretch(area.transform, 0f, 0f, 0f, 0f);
        Image handle = shell.AddImage(area.transform, "Handle", null, Color.white, true);
        kit.Stretch(handle.transform, 0f, 0f, 0f, 0f);

        Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
        scrollbar.handleRect = (RectTransform)handle.transform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = theme.ButtonColors;
        colors.normalColor = shell.Accent * new Color(1f, 1f, 1f, 0.6f);
        scrollbar.colors = colors;
        return scrollbar;
    }

    // Up and down scroll the story; left or right goes back to the buttons.
    private void SetScrollbarNavigation(Scrollbar scrollbar, Button accept)
    {
        Navigation navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = accept,
            selectOnRight = accept,
        };
        scrollbar.navigation = navigation;
    }

    private void AddLabel(RectTransform parent, string objectName, string value)
    {
        TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value, UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Left);
        shell.SetLayout(label.gameObject, 9f);
    }

    private GameObject BuildObjectiveArea(RectTransform content)
    {
        GameObject area = kit.Empty("Objectives", content);
        shell.AddColumn(area, 2f, null);
        polish.AddStagger(area, 0.15f, 0.05f);
        return area;
    }

    private void BuildRewardsRow(RectTransform content, out GameObject starterGroup, out Transform starterSlots, out Transform rewardSlots)
    {
        GameObject row = kit.Empty("Rewards Row", content);
        shell.SetLayout(row, 28f);
        shell.AddRow(row, 12f);
        starterGroup = BuildSlotGroup(row.transform, "Starter Group", "You'll receive", 0.2f, out starterSlots);
        BuildSlotGroup(row.transform, "Reward Group", "Rewards", 0.25f, out rewardSlots);
    }

    private GameObject BuildSlotGroup(Transform parent, string objectName, string label, float staggerDelay, out Transform slots)
    {
        GameObject group = kit.Empty(objectName, parent);
        VerticalLayoutGroup column = shell.AddColumn(group, 1f, null);
        column.childForceExpandWidth = false;
        AddLabel((RectTransform)group.transform, "Label", label);

        GameObject slotRow = kit.Empty("Slots", group.transform);
        shell.SetLayout(slotRow, SlotSize);
        shell.AddRow(slotRow, 2f);
        polish.AddStagger(slotRow, staggerDelay, 0.04f);
        slots = slotRow.transform;
        return group;
    }

    private TMP_Text BuildMessage(RectTransform content)
    {
        TMP_Text message = kit.Text(UIKitPrefabFactory.TextSmallName, content, "Message", string.Empty, UITextStyleRole.Small, UITextColorRole.Warning, TextAlignmentOptions.Left);
        kit.ThemeText(message, UITextStyleRole.Small, UITextColorRole.Warning, false);
        message.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(message);
        shell.SetLayout(message.gameObject, 9f);
        return message;
    }

    private struct ButtonRow
    {
        public Button Accept;
        public Button Decline;
        public GameObject Glow;
    }

    private ButtonRow BuildButtons(RectTransform content)
    {
        GameObject row = kit.Empty("Buttons", content);
        shell.SetLayout(row, ButtonHeight + 2f);

        Image glow = shell.AddImage(row.transform, "Turn In Glow", theme.ButtonSprite, shell.Accent, false);
        kit.PlaceTopRight(glow.transform, -2f, -1f, ButtonWidth + 4f, ButtonHeight + 4f);
        shell.AddPulse(glow, 4f, 0.1f, 0.6f);
        glow.gameObject.SetActive(false);

        GameObject decline = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, "Decline Button");
        kit.PlaceTopRight(decline.transform, ButtonWidth + 4f, 1f, ButtonWidth, ButtonHeight);
        shell.SetButtonLabel(decline, "Decline");

        GameObject accept = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, "Accept Button");
        kit.PlaceTopRight(accept.transform, 0f, 1f, ButtonWidth, ButtonHeight);
        shell.SetButtonLabel(accept, "Accept");

        return new ButtonRow { Accept = accept.GetComponent<Button>(), Decline = decline.GetComponent<Button>(), Glow = glow.gameObject };
    }

    private QuestObjectiveRowUI BuildObjectiveTemplate(Transform parent)
    {
        GameObject row = kit.Empty("Objective Template", parent);
        kit.PlaceTopLeft(row.transform, 0f, 0f, 220f, 12f);
        shell.AddColumn(row, 1f, new RectOffset(10, 24, 0, 1));

        TMP_Text description = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Text", "Objective", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        kit.ThemeText(description, UITextStyleRole.Small, UITextColorRole.Primary, false);
        description.textWrappingMode = TextWrappingModes.Normal;
        kit.Record(description);

        Color trackColor = shell.Disabled;
        trackColor.a = 0.5f;
        Image track = shell.AddImage(row.transform, "Bar", null, trackColor, false);
        shell.SetLayout(track.gameObject, 2f);
        Image fill = shell.AddImage(track.transform, "Fill", null, shell.Accent, false);
        RectTransform fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.5f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image box = shell.AddImage(row.transform, "Box", theme.GetImageStyle(UIImageRole.Divider).Sprite, shell.Disabled, false);
        box.fillCenter = false;
        shell.IgnoreLayout(box.gameObject);
        kit.PlaceTopLeft(box.transform, 1f, 1f, 6f, 6f);
        Image tick = shell.AddImage(box.transform, "Tick", null, Color.white, false);
        kit.Stretch(tick.transform, 2f, 2f, 2f, 2f);

        TMP_Text count = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Count", "0/1", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopRight);
        kit.ThemeText(count, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        shell.IgnoreLayout(count.gameObject);
        kit.PlaceTopRight(count, 0f, 0f, 22f, 9f);

        QuestObjectiveRowUI view = row.AddComponent<QuestObjectiveRowUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "description", description);
        writer.SetObject(fields, "count", count);
        writer.SetObject(fields, "box", box);
        writer.SetObject(fields, "tick", tick);
        writer.SetObject(fields, "bar", track.gameObject);
        writer.SetObject(fields, "barFill", fillRect);
        writer.SetObject(fields, "barFillImage", fill);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private QuestRewardSlotUI BuildRewardTemplate(Transform parent)
    {
        GameObject slot = kit.Kit(UIKitPrefabFactory.SlotName, parent, "Reward Slot Template");
        kit.PlaceTopLeft(slot.transform, 0f, 0f, SlotSize, SlotSize);
        LayoutElement size = slot.AddComponent<LayoutElement>();
        size.preferredWidth = SlotSize;
        size.preferredHeight = SlotSize;

        Image frame = slot.GetComponent<Image>();
        frame.raycastTarget = true;
        kit.Record(frame);

        Image rarity = shell.AddImage(slot.transform, "Rarity", null, Color.clear, false);
        kit.Stretch(rarity.transform, 1f, 1f, 1f, 1f);
        rarity.transform.SetSiblingIndex(0);

        Transform iconTransform = slot.transform.Find("Icon");
        Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        if (icon != null)
        {
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            kit.Record(icon);
        }

        TMP_Text amount = kit.Text(UIKitPrefabFactory.TextSmallName, slot.transform, "Amount", "1", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.BottomRight);
        kit.Place(amount, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(SlotSize, 8f));

        shell.AddQuietButton(slot, frame, true);
        QuestRewardSlotUI view = slot.AddComponent<QuestRewardSlotUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "rarity", rarity);
        writer.SetObject(fields, "amount", amount);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private Sprite LoadSprite(string path, StringBuilder report)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) report.AppendLine($"WARNING: no sprite at {path}: set it on QuestInfoPanel by hand.");
        return sprite;
    }
}
