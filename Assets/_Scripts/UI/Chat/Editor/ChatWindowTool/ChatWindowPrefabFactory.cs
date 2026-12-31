using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Builds Prefab_UI_ChatWindow from kit prefabs: a see-through panel with tabs on
/// top, the scrolling lines, and the chat box with its channel button at the bottom, plus the channel
/// menu, the tab editor and a resize grip in the top-right corner. An existing prefab is kept.
/// </summary>
/// <remarks>Sizes are in the HUD's 640 x 360 UI pixels.</remarks>
public class ChatWindowPrefabFactory
{
    public const string PrefabPath = PrefabFolder + "/Prefab_UI_ChatWindow.prefab";
    private const string PrefabFolder = "Assets/Prefabs/UI/Chat";

    private const float PanelAlpha = 0.75f;
    private const float Inset = 2f;
    private const float TabBarHeight = 14f;
    private const float InputHeight = 12f;
    private const float ChannelButtonWidth = 34f;
    private const float GripSize = 10f;
    private const float MarkLength = 7f;
    private const string ResizeSaveKey = "Chat";

    // Bottom-left, above the experience bar and clear of the skill bar at 640 wide.
    private readonly Vector2 margin = new Vector2(4f, 12f);
    private readonly Vector2 defaultSize = new Vector2(212f, 112f);
    private readonly Vector2 minSize = new Vector2(190f, 80f);
    private readonly Vector2 maxSize = new Vector2(380f, 230f);

    private readonly UIKitElements kit;
    private readonly UIThemeSettings settings;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;
    private readonly UIResizeRules rules = new UIResizeRules();

    public ChatWindowPrefabFactory(UIKitElements kit, UIThemeSettings settings, SerializedFieldWriter writer, List<string> report)
    {
        this.kit = kit;
        this.settings = settings;
        this.writer = writer;
        this.report = report;
    }

    private UITheme Theme => kit.Theme;

    /// <summary>Builds the prefab in the active scene (a temporary one) and saves it, or loads the existing one.</summary>
    public GameObject LoadOrBuild()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
        {
            report.Add("Kept existing " + PrefabPath);
            return existing;
        }
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Chat");

        GameObject root = BuildWindow();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        report.Add(prefab != null ? "Created " + PrefabPath : "FAILED to save " + PrefabPath);
        return prefab;
    }

    private GameObject BuildWindow()
    {
        GameObject root = new GameObject("Chat Window", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = margin;
        rect.sizeDelta = defaultSize;
        BuildBackground(root);

        ChatTabBar tabBar = BuildTabBar(root.transform);
        ChatMessageList messages = BuildMessages(root.transform);
        ChatInputBox input = BuildInputRow(root.transform);
        BuildGrip(root.transform, rect);
        ChatChannelMenu channelMenu = BuildChannelMenu(root.transform);
        ChatTabEditor tabEditor = BuildTabEditor(root.transform);

        SerializedObject window = new SerializedObject(root.AddComponent<ChatWindow>());
        writer.SetObject(window, "tabBar", tabBar);
        writer.SetObject(window, "messages", messages);
        writer.SetObject(window, "input", input);
        writer.SetObject(window, "channelMenu", channelMenu);
        writer.SetObject(window, "tabEditor", tabEditor);
        window.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<ChatTypingGuard>(); // Its PlayerInput is set on the HUD's copy.
        return root;
    }

    private void BuildBackground(GameObject root)
    {
        Image background = kit.ThemeImage(root, UIImageRole.Panel, true);
        SerializedObject themed = new SerializedObject(root.GetComponent<ThemedImage>());
        writer.SetFloat(themed, "alpha", PanelAlpha);
        themed.ApplyModifiedPropertiesWithoutUndo();
        Color color = background.color;
        color.a *= PanelAlpha;
        background.color = color;
    }

    private ChatTabBar BuildTabBar(Transform parent)
    {
        GameObject bar = kit.Empty("Tab Bar", parent);
        StretchTop(bar.transform, Inset, GripSize + Inset, 1f, TabBarHeight);
        HorizontalLayoutGroup layout = bar.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 1f;
        layout.padding = new RectOffset(0, 0, 0, 2); // Room for the open tab's line under it.
        layout.childAlignment = TextAnchor.LowerLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        bar.AddComponent<RectMask2D>();

        ChatTabButton template = BuildTabTemplate(bar.transform);
        Button add = kit.Kit(UIKitPrefabFactory.ButtonName, bar.transform, "Add Tab Button").GetComponent<Button>();
        SetLabel(add.transform, "+", UITextStyleRole.Body, UITextColorRole.Primary, true);
        LayoutElement addSize = add.gameObject.AddComponent<LayoutElement>();
        addSize.minWidth = addSize.preferredWidth = 12f;

        ChatTabBar tabBar = bar.AddComponent<ChatTabBar>();
        SerializedObject fields = new SerializedObject(tabBar);
        writer.SetObject(fields, "tabTemplate", template);
        writer.SetObject(fields, "tabParent", bar.transform);
        writer.SetObject(fields, "addButton", add);
        writer.SetColor(fields, "openColor", Theme.GetTextColor(UITextColorRole.Accent));
        writer.SetColor(fields, "closedColor", Theme.GetTextColor(UITextColorRole.Secondary));
        writer.SetColor(fields, "unreadColor", Theme.ButtonColors.highlightedColor);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return tabBar;
    }

    private ChatTabButton BuildTabTemplate(Transform bar)
    {
        GameObject tab = kit.Kit(UIKitPrefabFactory.TabName, bar, "Tab Template");
        TMP_Text label = SetLabel(tab.transform, "General", UITextStyleRole.Small, UITextColorRole.Secondary, false);
        LayoutElement size = tab.AddComponent<LayoutElement>();
        size.minWidth = 18f;
        size.preferredWidth = 40f;

        ChatTabButton button = tab.AddComponent<ChatTabButton>();
        SerializedObject fields = new SerializedObject(button);
        writer.SetObject(fields, "button", tab.GetComponent<Button>());
        writer.SetObject(fields, "label", label);
        writer.SetObject(fields, "openMark", tab.transform.Find("Open Mark").gameObject);
        writer.SetObject(fields, "layout", size);
        fields.ApplyModifiedPropertiesWithoutUndo();
        tab.SetActive(false);
        return button;
    }

    private ChatMessageList BuildMessages(Transform parent)
    {
        GameObject area = kit.Empty("Messages", parent);
        kit.Stretch(area.transform, Inset, Inset, TabBarHeight + 2f, InputHeight + Inset + 2f);
        Image wheelArea = area.AddComponent<Image>(); // Clear, but catches the mouse wheel between lines.
        wheelArea.color = new Color(0f, 0f, 0f, 0f);

        GameObject viewport = kit.Empty("Viewport", area.transform);
        kit.Stretch(viewport.transform, 0f, 0f, 0f, 0f);
        viewport.AddComponent<RectMask2D>();
        RectTransform content = BuildContent(viewport.transform);
        ChatMessageRow row = BuildRowTemplate(content);

        ScrollRect scroll = area.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = (RectTransform)viewport.transform;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 8f;

        Button newMessages = kit.Kit(UIKitPrefabFactory.ButtonName, area.transform, "New Messages Button").GetComponent<Button>();
        kit.Place(newMessages.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 1f), new Vector2(64f, 10f));
        TMP_Text newLabel = SetLabel(newMessages.transform, "New messages", UITextStyleRole.Small, UITextColorRole.Primary, true);
        newMessages.gameObject.SetActive(false);

        ChatMessageList list = area.AddComponent<ChatMessageList>();
        SerializedObject fields = new SerializedObject(list);
        writer.SetObject(fields, "scroll", scroll);
        writer.SetObject(fields, "content", content);
        writer.SetObject(fields, "rowTemplate", row);
        writer.SetObject(fields, "newMessagesButton", newMessages);
        writer.SetObject(fields, "newMessagesLabel", newLabel);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return list;
    }

    // Anchored to the bottom, so a few lines sit at the bottom of the window like a chat should.
    private RectTransform BuildContent(Transform viewport)
    {
        GameObject content = kit.Empty("Content", viewport);
        RectTransform rect = (RectTransform)content.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(1, 1, 1, 1);
        layout.spacing = 1f;
        layout.childAlignment = TextAnchor.LowerLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rect;
    }

    private ChatMessageRow BuildRowTemplate(Transform content)
    {
        TMP_Text text = kit.Text(UIKitPrefabFactory.TextSmallName, content, "Row Template", "[12:00] [Say] Name: message",
            UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        kit.ThemeText(text, UITextStyleRole.Small, UITextColorRole.Primary, false); // Lines colour themselves.
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        text.raycastTarget = true; // For clicking names.
        kit.Record(text);

        ChatMessageRow row = text.gameObject.AddComponent<ChatMessageRow>();
        SerializedObject fields = new SerializedObject(row);
        writer.SetObject(fields, "text", text);
        fields.ApplyModifiedPropertiesWithoutUndo();
        text.gameObject.SetActive(false);
        return row;
    }

    private ChatInputBox BuildInputRow(Transform parent)
    {
        GameObject row = kit.Empty("Input Row", parent);
        StretchBottom(row.transform, Inset, Inset, Inset, InputHeight);

        Button channel = kit.Kit(UIKitPrefabFactory.ButtonName, row.transform, "Channel Button").GetComponent<Button>();
        RectTransform channelRect = (RectTransform)channel.transform;
        channelRect.anchorMin = Vector2.zero;
        channelRect.anchorMax = new Vector2(0f, 1f);
        channelRect.pivot = new Vector2(0f, 0.5f);
        channelRect.anchoredPosition = Vector2.zero;
        channelRect.sizeDelta = new Vector2(ChannelButtonWidth, 0f);
        kit.Record(channelRect);
        TMP_Text channelLabel = SetLabel(channel.transform, "Say", UITextStyleRole.Small, UITextColorRole.Primary, false);

        TMP_InputField field = BuildInputField(row.transform, "Input Field", "Press Enter to chat");
        kit.Stretch(field.transform, ChannelButtonWidth + 2f, 0f, 0f, 0f);

        ChatInputBox input = row.AddComponent<ChatInputBox>();
        SerializedObject fields = new SerializedObject(input);
        writer.SetObject(fields, "field", field);
        writer.SetObject(fields, "channelButton", channel);
        writer.SetObject(fields, "channelLabel", channelLabel);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return input;
    }

    // The kit text box with Small text, so it matches the chat lines.
    private TMP_InputField BuildInputField(Transform parent, string objectName, string placeholder)
    {
        TMP_InputField field = kit.Kit(UIKitPrefabFactory.InputFieldName, parent, objectName).GetComponent<TMP_InputField>();
        TMP_Text typed = field.transform.Find("Text Area/Text").GetComponent<TMP_Text>();
        TMP_Text hint = field.transform.Find("Text Area/Placeholder").GetComponent<TMP_Text>();
        kit.ThemeText(typed, UITextStyleRole.Small, UITextColorRole.Primary, true);
        kit.ThemeText(hint, UITextStyleRole.Small, UITextColorRole.Disabled, true);
        hint.text = placeholder;
        kit.Record(hint);
        float size = Theme.GetTextStyle(UITextStyleRole.Small).Size;
        if (size > 0f) field.pointSize = size;
        kit.Record(field);
        return field;
    }

    private ChatChannelMenu BuildChannelMenu(Transform parent)
    {
        GameObject menu = kit.Kit(UIKitPrefabFactory.PanelInsetName, parent, "Channel Menu");
        kit.Place(menu.transform, Vector2.zero, Vector2.zero, new Vector2(Inset, InputHeight + Inset + 1f), new Vector2(70f, 40f));
        VerticalLayoutGroup layout = menu.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(2, 2, 2, 2);
        layout.spacing = 1f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = menu.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject option = kit.Kit(UIKitPrefabFactory.ListRowName, menu.transform, "Option Template");
        LayoutElement optionSize = option.GetComponent<LayoutElement>();
        if (optionSize == null) optionSize = option.AddComponent<LayoutElement>();
        optionSize.preferredWidth = 64f;
        optionSize.preferredHeight = 11f;
        kit.Record(optionSize);
        TMP_Text optionLabel = option.transform.Find("Label").GetComponent<TMP_Text>();
        kit.ThemeText(optionLabel, UITextStyleRole.Small, UITextColorRole.Primary, false);
        ChatChannelOption optionPart = option.AddComponent<ChatChannelOption>();
        SerializedObject optionFields = new SerializedObject(optionPart);
        writer.SetObject(optionFields, "button", option.GetComponent<Button>());
        writer.SetObject(optionFields, "label", optionLabel);
        optionFields.ApplyModifiedPropertiesWithoutUndo();
        option.SetActive(false);

        ChatChannelMenu channelMenu = menu.AddComponent<ChatChannelMenu>();
        SerializedObject fields = new SerializedObject(channelMenu);
        writer.SetObject(fields, "optionTemplate", optionPart);
        writer.SetObject(fields, "optionParent", menu.transform);
        writer.SetColor(fields, "comingSoonColor", Theme.GetTextColor(UITextColorRole.Disabled));
        fields.ApplyModifiedPropertiesWithoutUndo();
        menu.SetActive(false);
        return channelMenu;
    }

    // A kit Window that opens just above the chat window.
    private ChatTabEditor BuildTabEditor(Transform parent)
    {
        GameObject window = kit.Kit(UIKitPrefabFactory.WindowName, parent, "Tab Editor");
        kit.Place(window.transform, new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 4f), new Vector2(200f, 150f));
        Transform content = window.transform.Find("Content");
        TMP_Text title = window.transform.Find("HeaderBar/Title").GetComponent<TMP_Text>();
        title.text = "Edit Tab";
        kit.Record(title);

        kit.PlaceTopLeft(SmallText(content, "Name Label", "Name", UITextColorRole.Secondary), 0f, 1f, 28f, 10f);
        TMP_InputField nameField = BuildInputField(content, "Name Field", "Tab name");
        kit.PlaceTopLeft(nameField, 30f, 0f, 110f, 12f);
        kit.PlaceTopLeft(SmallText(content, "Channels Header", "Chat channels", UITextColorRole.Accent), 0f, 16f, 92f, 10f);
        kit.PlaceTopLeft(SmallText(content, "Messages Header", "Game messages", UITextColorRole.Accent), 98f, 16f, 92f, 10f);
        RectTransform channelList = BuildToggleList(content, "Channel List", 0f);
        RectTransform messageList = BuildToggleList(content, "Message List", 98f);
        ChatCategoryToggleRow rowTemplate = BuildToggleRowTemplate(content);

        Button delete = kit.Kit(UIKitPrefabFactory.ButtonName, content, "Delete Button").GetComponent<Button>();
        kit.Place(delete.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(52f, 13f));
        SetLabel(delete.transform, "Delete", UITextStyleRole.Body, UITextColorRole.Primary, true);
        Button save = kit.Kit(UIKitPrefabFactory.ButtonName, content, "Save Button").GetComponent<Button>();
        kit.Place(save.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(52f, 13f));
        SetLabel(save.transform, "Save", UITextStyleRole.Body, UITextColorRole.Primary, true);

        ChatTabEditor editor = window.AddComponent<ChatTabEditor>();
        SerializedObject fields = new SerializedObject(editor);
        writer.SetObject(fields, "title", title);
        writer.SetObject(fields, "nameField", nameField);
        writer.SetObject(fields, "rowTemplate", rowTemplate);
        writer.SetObject(fields, "channelList", channelList);
        writer.SetObject(fields, "messageList", messageList);
        writer.SetObject(fields, "saveButton", save);
        writer.SetObject(fields, "deleteButton", delete);
        writer.SetObject(fields, "closeButton", window.transform.Find("CloseButton").GetComponent<Button>());
        writer.SetColor(fields, "comingSoonColor", Theme.GetTextColor(UITextColorRole.Disabled));
        fields.ApplyModifiedPropertiesWithoutUndo();
        window.SetActive(false);
        return editor;
    }

    private RectTransform BuildToggleList(Transform parent, string objectName, float x)
    {
        GameObject list = kit.Empty(objectName, parent);
        RectTransform rect = kit.PlaceTopLeft(list.transform, x, 27f, 92f, 74f);
        VerticalLayoutGroup layout = list.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 1f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return rect;
    }

    private ChatCategoryToggleRow BuildToggleRowTemplate(Transform parent)
    {
        GameObject row = kit.Empty("Row Template", parent);
        kit.PlaceTopLeft(row.transform, 0f, 0f, 92f, 10f);
        row.AddComponent<LayoutElement>().preferredHeight = 10f;

        Toggle toggle = kit.Kit(UIKitPrefabFactory.ToggleName, row.transform, "Toggle").GetComponent<Toggle>();
        kit.PlaceMiddleLeft(toggle, 0f, 9f, 9f);
        TMP_Text label = SmallText(row.transform, "Label", "Category", UITextColorRole.Primary);
        kit.ThemeText(label, UITextStyleRole.Small, UITextColorRole.Primary, false); // Coloured by category.
        kit.Stretch(label, 12f, 0f, 0f, 0f);

        ChatCategoryToggleRow part = row.AddComponent<ChatCategoryToggleRow>();
        SerializedObject fields = new SerializedObject(part);
        writer.SetObject(fields, "toggle", toggle);
        writer.SetObject(fields, "label", label);
        fields.ApplyModifiedPropertiesWithoutUndo();
        row.SetActive(false);
        return part;
    }

    // The corner grip, like the minimap's: a clear hit area with an accent bracket.
    private void BuildGrip(Transform parent, RectTransform window)
    {
        GameObject grip = kit.Empty("Resize Grip", parent);
        Vector2 point = rules.ToPoint(UIResizeCorner.TopRight);
        kit.Place(grip.transform, point, point, Vector2.zero, new Vector2(GripSize, GripSize));
        Image hitArea = grip.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);

        GameObject mark = kit.Empty("Mark", grip.transform);
        kit.Stretch(mark.transform, 0f, 0f, 0f, 0f);
        CanvasGroup group = mark.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        BuildMarkLine(mark.transform, "Across", point, new Vector2(MarkLength, 1f));
        BuildMarkLine(mark.transform, "Down", point, new Vector2(1f, MarkLength));

        SerializedObject fields = new SerializedObject(grip.AddComponent<UIResizeHandle>());
        writer.SetObject(fields, "target", window);
        writer.SetEnum(fields, "corner", (int)UIResizeCorner.TopRight);
        writer.SetVector2(fields, "minSize", minSize);
        writer.SetVector2(fields, "maxSize", maxSize);
        writer.SetString(fields, "saveKey", ResizeSaveKey);
        writer.SetObject(fields, "mark", group);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void BuildMarkLine(Transform parent, string objectName, Vector2 point, Vector2 size)
    {
        GameObject line = kit.Empty(objectName, parent);
        kit.Place(line.transform, point, point, Vector2.zero, size);
        Image image = line.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = Theme.GetTextColor(UITextColorRole.Accent);
        SerializedObject fields = new SerializedObject(line.AddComponent<ThemedColorImage>());
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "colorRole", (int)UITextColorRole.Accent);
        writer.SetFloat(fields, "alpha", 1f);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private TMP_Text SmallText(Transform parent, string objectName, string value, UITextColorRole colorRole)
    {
        return kit.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value, UITextStyleRole.Small, colorRole, TextAlignmentOptions.MidlineLeft);
    }

    private TMP_Text SetLabel(Transform button, string value, UITextStyleRole styleRole, UITextColorRole colorRole, bool appliesColor)
    {
        TMP_Text label = button.Find("Label").GetComponent<TMP_Text>();
        kit.ThemeText(label, styleRole, colorRole, appliesColor);
        label.text = value;
        kit.Record(label);
        return label;
    }

    private void StretchTop(Transform target, float left, float right, float top, float height)
    {
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private void StretchBottom(Transform target, float left, float right, float bottom, float height)
    {
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
    }
}
