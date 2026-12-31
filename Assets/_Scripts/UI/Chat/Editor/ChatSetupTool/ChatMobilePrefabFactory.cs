using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ONE-TIME TOOL PART. Builds Prefab_UI_ChatMobile from kit prefabs, following the mockup: a closed
/// preview of the newest lines (top centre, under the camera zoom buttons), and an open panel down
/// the left side with big tabs, an S/M/L width button, a close button, quick replies, and the chat
/// box with a Send button. An existing prefab is kept.
/// </summary>
/// <remarks>Sizes are in the mobile HUD's units (360 high). Touch targets are about 30 units, which is
/// roughly 6 mm on a phone.</remarks>
public class ChatMobilePrefabFactory
{
    private const string BubbleIconPath = "Assets/Art/UI/Chat/Spr_UI_Chat_Bubble.png";
    private const float Inset = 3f;
    private const float TopBarHeight = 30f;
    private const float QuickRowHeight = 22f;
    private const float InputHeight = 30f;
    private const float LineSize = 10f;
    private const float PreviewLineSize = 9f;
    private const float PreviewLineHeight = 11f;
    private const int PreviewLines = 2;

    private readonly Vector2 previewPosition = new Vector2(0f, -42f);
    private readonly Vector2 previewSize = new Vector2(250f, 26f);
    private readonly Vector2[] panelWidths = { new Vector2(280f, 0f), new Vector2(340f, 0f), new Vector2(420f, 0f) };
    private readonly Color whisperColor = new Color(0.906f, 0.608f, 0.949f);
    private readonly Color badgeTextColor = new Color(0.1f, 0.1f, 0.1f);

    private readonly ChatToolParts parts;
    private readonly UIThemeSettings settings;
    private readonly List<string> report;
    private UIKitElements Kit => parts.Kit;
    private SerializedFieldWriter Writer => parts.Writer;
    private UITheme Theme => parts.Kit.Theme;

    public ChatMobilePrefabFactory(ChatToolParts parts, UIThemeSettings settings, List<string> report)
    {
        this.parts = parts;
        this.settings = settings;
        this.report = report;
    }

    public GameObject LoadOrBuild()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ChatToolParts.MobileChatPath);
        if (existing != null)
        {
            report.Add("Kept existing " + ChatToolParts.MobileChatPath);
            return existing;
        }
        Sprite bubble = parts.ImportIcon(BubbleIconPath, report);
        GameObject root = BuildRoot(bubble);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ChatToolParts.MobileChatPath);
        Object.DestroyImmediate(root);
        report.Add(prefab != null ? "Created " + ChatToolParts.MobileChatPath : "FAILED to save " + ChatToolParts.MobileChatPath);
        return prefab;
    }

    private GameObject BuildRoot(Sprite bubble)
    {
        GameObject root = new GameObject("Chat Mobile", typeof(RectTransform));
        root.layer = LayerMask.NameToLayer("UI");
        Kit.Stretch(root.transform, 0f, 0f, 0f, 0f);

        ChatPreview preview = BuildPreview(root.transform, bubble);
        GameObject panel = BuildPanel(root.transform, out Button closeButton);

        SerializedObject toggle = new SerializedObject(root.AddComponent<ChatMobileToggle>());
        Writer.SetObject(toggle, "preview", preview);
        Writer.SetObject(toggle, "panel", panel);
        Writer.SetObject(toggle, "closeButton", closeButton);
        toggle.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);
        return root;
    }

    private ChatPreview BuildPreview(Transform parent, Sprite bubble)
    {
        GameObject preview = Kit.Empty("Preview", parent);
        Kit.Place(preview.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), previewPosition, previewSize);
        Image background = Kit.ThemeImage(preview, UIImageRole.Panel, true);
        Button open = preview.AddComponent<Button>();
        open.transition = Selectable.Transition.None;
        open.targetGraphic = background;

        TMP_Text[] lines = new TMP_Text[PreviewLines];
        for (int i = 0; i < PreviewLines; i++)
        {
            TMP_Text line = parts.Text(preview.transform, $"Line {i + 1}", string.Empty, UITextColorRole.Primary, PreviewLineSize, TextAlignmentOptions.MidlineLeft);
            parts.FixText(line, UITextStyleRole.Small, UITextColorRole.Primary, false, PreviewLineSize);
            line.richText = true;
            line.overflowMode = TextOverflowModes.Ellipsis;
            parts.StretchTop(line.transform, 4f, 26f, 2f + i * PreviewLineHeight, PreviewLineHeight);
            lines[i] = line;
        }

        BuildBubble(preview.transform, bubble);
        GameObject badge = BuildBadge(preview.transform, out TMP_Text badgeLabel);
        ChatIdleFade fade = AddFade(preview, background, new CanvasGroup[0], new TMP_InputField[0], new GameObject[0], true);

        ChatPreview part = preview.AddComponent<ChatPreview>();
        SerializedObject fields = new SerializedObject(part);
        Writer.SetObjectArray(fields, "lines", lines);
        Writer.SetObject(fields, "openButton", open);
        Writer.SetObject(fields, "fade", fade);
        Writer.SetObject(fields, "badge", badge);
        Writer.SetObject(fields, "badgeLabel", badgeLabel);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return part;
    }

    private void BuildBubble(Transform parent, Sprite bubble)
    {
        GameObject icon = Kit.Empty("Chat Icon", parent);
        Kit.Place(icon.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-3f, 0f), new Vector2(18f, 18f));
        Image image = icon.AddComponent<Image>();
        image.sprite = bubble;
        image.raycastTarget = false;
        image.color = Theme.GetTextColor(UITextColorRole.Secondary);
        SerializedObject themed = new SerializedObject(icon.AddComponent<ThemedColorImage>());
        Writer.SetObject(themed, "themeSettings", settings);
        Writer.SetEnum(themed, "colorRole", (int)UITextColorRole.Secondary);
        Writer.SetFloat(themed, "alpha", 1f);
        themed.ApplyModifiedPropertiesWithoutUndo();
    }

    private GameObject BuildBadge(Transform parent, out TMP_Text label)
    {
        GameObject badge = Kit.Empty("Whisper Badge", parent);
        Kit.Place(badge.transform, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-5f, -3f), new Vector2(12f, 9f));
        Image image = badge.AddComponent<Image>();
        image.color = whisperColor;
        image.raycastTarget = false;
        label = parts.Text(badge.transform, "Label", "1", UITextColorRole.Primary, 7f, TextAlignmentOptions.Center);
        parts.FixText(label, UITextStyleRole.Small, UITextColorRole.Primary, false, 7f);
        label.color = badgeTextColor;
        Kit.Stretch(label.transform, 0f, 0f, 0f, 0f);
        badge.SetActive(false);
        return badge;
    }

    private GameObject BuildPanel(Transform parent, out Button closeButton)
    {
        GameObject panel = Kit.Empty("Panel", parent);
        parts.StretchSide(panel.transform, true, 0f, panelWidths[1].x);
        Image background = Kit.ThemeImage(panel, UIImageRole.Panel, true);

        GameObject topBar = Kit.Empty("Top Bar", panel.transform);
        parts.StretchTop(topBar.transform, Inset, Inset, Inset, TopBarHeight);
        ChatTabBar tabBar = BuildTabBar(topBar.transform);
        Button sizeButton = parts.Button(topBar.transform, "Size Button", "A M", 9f);
        Kit.Place(sizeButton.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-33f, 0f), new Vector2(30f, 28f));
        closeButton = parts.Button(topBar.transform, "Close Button", "X", 11f);
        Kit.Place(closeButton.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(30f, 28f));

        ChatMessageList messages = BuildMessages(panel.transform);
        BuildQuickReplies(panel.transform);
        ChatInputBox input = BuildInputRow(panel.transform, out TMP_InputField field);
        ChatChannelMenu channelMenu = BuildChannelMenu(panel.transform);
        ChatTabEditor tabEditor = BuildTabEditor(panel.transform);

        UISizePresets presets = panel.AddComponent<UISizePresets>();
        SerializedObject presetFields = new SerializedObject(presets);
        Writer.SetObject(presetFields, "target", panel.transform);
        WriteVectors(presetFields.FindProperty("sizes"), panelWidths);
        WriteStrings(presetFields.FindProperty("names"), new[] { "A S", "A M", "A L" });
        Writer.SetInt(presetFields, "defaultIndex", 1);
        Writer.SetString(presetFields, "saveKey", "ChatMobile");
        Writer.SetObject(presetFields, "cycleButton", sizeButton);
        Writer.SetObject(presetFields, "label", sizeButton.transform.Find("Label").GetComponent<TMP_Text>());
        presetFields.ApplyModifiedPropertiesWithoutUndo();

        AddFade(panel, background, new CanvasGroup[0], new[] { field }, new GameObject[0], false);
        panel.AddComponent<ChatTypingGuard>(); // Its PlayerInput is set on the HUD's copy.

        SerializedObject window = new SerializedObject(panel.AddComponent<ChatWindow>());
        Writer.SetObject(window, "tabBar", tabBar);
        Writer.SetObject(window, "messages", messages);
        Writer.SetObject(window, "input", input);
        Writer.SetObject(window, "channelMenu", channelMenu);
        Writer.SetObject(window, "tabEditor", tabEditor);
        Writer.SetObject(window, "sizePresets", presets);
        window.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    private ChatTabBar BuildTabBar(Transform parent)
    {
        GameObject bar = Kit.Empty("Tab Bar", parent);
        Kit.Stretch(bar.transform, 0f, 66f, 0f, 0f);
        HorizontalLayoutGroup layout = bar.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 2f;
        layout.padding = new RectOffset(0, 0, 0, 2);
        layout.childAlignment = TextAnchor.LowerLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        bar.AddComponent<RectMask2D>();

        GameObject tab = Kit.Kit(UIKitPrefabFactory.TabName, bar.transform, "Tab Template");
        TMP_Text label = parts.Label(tab.transform, "General", UITextColorRole.Secondary, false, LineSize);
        LayoutElement size = tab.AddComponent<LayoutElement>();
        size.minWidth = 30f;
        size.preferredWidth = 60f;
        ChatTabButton button = tab.AddComponent<ChatTabButton>();
        SerializedObject buttonFields = new SerializedObject(button);
        Writer.SetObject(buttonFields, "button", tab.GetComponent<Button>());
        Writer.SetObject(buttonFields, "label", label);
        Writer.SetObject(buttonFields, "openMark", tab.transform.Find("Open Mark").gameObject);
        Writer.SetObject(buttonFields, "layout", size);
        buttonFields.ApplyModifiedPropertiesWithoutUndo();
        tab.SetActive(false);

        Button add = parts.Button(bar.transform, "Add Tab Button", "+", 12f);
        LayoutElement addSize = add.gameObject.AddComponent<LayoutElement>();
        addSize.minWidth = addSize.preferredWidth = 26f;

        ChatTabBar tabBar = bar.AddComponent<ChatTabBar>();
        SerializedObject fields = new SerializedObject(tabBar);
        Writer.SetObject(fields, "tabTemplate", button);
        Writer.SetObject(fields, "tabParent", bar.transform);
        Writer.SetObject(fields, "addButton", add);
        Writer.SetColor(fields, "openColor", Theme.GetTextColor(UITextColorRole.Accent));
        Writer.SetColor(fields, "closedColor", Theme.GetTextColor(UITextColorRole.Secondary));
        Writer.SetColor(fields, "unreadColor", Theme.ButtonColors.highlightedColor);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return tabBar;
    }

    private ChatMessageList BuildMessages(Transform parent)
    {
        GameObject area = Kit.Empty("Messages", parent);
        Kit.Stretch(area.transform, Inset, Inset, Inset + TopBarHeight + 3f, Inset + InputHeight + 3f + QuickRowHeight + 3f);
        area.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f); // Clear, but catches drags between lines.

        GameObject viewport = Kit.Empty("Viewport", area.transform);
        Kit.Stretch(viewport.transform, 0f, 0f, 0f, 0f);
        viewport.AddComponent<RectMask2D>();
        RectTransform content = BuildContent(viewport.transform);
        ChatMessageRow row = BuildRowTemplate(content);

        ScrollRect scroll = area.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = (RectTransform)viewport.transform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 20f;

        Button newMessages = parts.Button(area.transform, "New Messages Button", "New messages", 8f);
        Kit.Place(newMessages.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-2f, 2f), new Vector2(90f, 18f));
        newMessages.gameObject.SetActive(false);

        ChatMessageList list = area.AddComponent<ChatMessageList>();
        SerializedObject fields = new SerializedObject(list);
        Writer.SetObject(fields, "scroll", scroll);
        Writer.SetObject(fields, "content", content);
        Writer.SetObject(fields, "rowTemplate", row);
        Writer.SetFloat(fields, "baseTextSize", LineSize);
        Writer.SetObject(fields, "newMessagesButton", newMessages);
        Writer.SetObject(fields, "newMessagesLabel", newMessages.transform.Find("Label").GetComponent<TMP_Text>());
        fields.ApplyModifiedPropertiesWithoutUndo();
        return list;
    }

    private RectTransform BuildContent(Transform viewport)
    {
        GameObject content = Kit.Empty("Content", viewport);
        RectTransform rect = (RectTransform)content.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(2, 2, 2, 2);
        layout.spacing = 2f;
        layout.childAlignment = TextAnchor.LowerLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rect;
    }

    private ChatMessageRow BuildRowTemplate(Transform content)
    {
        TMP_Text text = parts.Text(content, "Row Template", "[Say] Name: message", UITextColorRole.Primary, LineSize, TextAlignmentOptions.TopLeft);
        parts.FixText(text, UITextStyleRole.Small, UITextColorRole.Primary, false, LineSize); // Lines colour themselves.
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        text.raycastTarget = true; // For tapping names.
        ChatMessageRow row = text.gameObject.AddComponent<ChatMessageRow>();
        parts.SetObject(row, "text", text);
        text.gameObject.SetActive(false);
        return row;
    }

    private void BuildQuickReplies(Transform parent)
    {
        GameObject row = Kit.Empty("Quick Replies", parent);
        parts.StretchBottom(row.transform, Inset, Inset, Inset + InputHeight + 3f, QuickRowHeight);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        row.AddComponent<RectMask2D>();

        Button chip = parts.Button(row.transform, "Chip Template", "Thanks!", 8f);
        parts.Label(chip.transform, "Thanks!", UITextColorRole.Accent, true, 8f);
        chip.gameObject.AddComponent<LayoutElement>().preferredWidth = 50f;
        chip.gameObject.SetActive(false);

        SerializedObject fields = new SerializedObject(row.AddComponent<ChatQuickReplies>());
        Writer.SetObject(fields, "chipTemplate", chip);
        Writer.SetObject(fields, "chipParent", row.transform);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private ChatInputBox BuildInputRow(Transform parent, out TMP_InputField field)
    {
        GameObject row = Kit.Empty("Input Row", parent);
        parts.StretchBottom(row.transform, Inset, Inset, Inset, InputHeight);

        Button channel = parts.Button(row.transform, "Channel Button", "Say", 9f);
        parts.StretchSide(channel.transform, true, 0f, 56f);
        TMP_Text channelLabel = parts.Label(channel.transform, "Say", UITextColorRole.Primary, false, 9f);

        field = Kit.Kit(UIKitPrefabFactory.InputFieldName, row.transform, "Input Field").GetComponent<TMP_InputField>();
        parts.FixText(field.transform.Find("Text Area/Text").GetComponent<TMP_Text>(), UITextStyleRole.Small, UITextColorRole.Primary, true, LineSize);
        TMP_Text hint = field.transform.Find("Text Area/Placeholder").GetComponent<TMP_Text>();
        parts.FixText(hint, UITextStyleRole.Small, UITextColorRole.Disabled, true, LineSize);
        hint.text = "Message";
        field.pointSize = LineSize;
        Kit.Stretch(field.transform, 59f, 53f, 0f, 0f);

        Button send = parts.Button(row.transform, "Send Button", "Send", LineSize);
        parts.StretchSide(send.transform, false, 0f, 50f);

        ChatInputBox input = row.AddComponent<ChatInputBox>();
        SerializedObject fields = new SerializedObject(input);
        Writer.SetObject(fields, "field", field);
        Writer.SetObject(fields, "channelButton", channel);
        Writer.SetObject(fields, "channelLabel", channelLabel);
        Writer.SetObject(fields, "sendButton", send);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return input;
    }

    // The desktop menu's parts at twice the size, so each channel is a comfortable tap.
    private ChatChannelMenu BuildChannelMenu(Transform parent)
    {
        GameObject menu = Kit.Kit(UIKitPrefabFactory.PanelInsetName, parent, "Channel Menu");
        Kit.Place(menu.transform, Vector2.zero, Vector2.zero, new Vector2(Inset, Inset + InputHeight + 2f), new Vector2(70f, 40f));
        menu.transform.localScale = new Vector3(2f, 2f, 1f);
        VerticalLayoutGroup layout = menu.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(2, 2, 2, 2);
        layout.spacing = 1f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = menu.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject option = Kit.Kit(UIKitPrefabFactory.ListRowName, menu.transform, "Option Template");
        if (!option.TryGetComponent(out LayoutElement optionSize)) optionSize = option.AddComponent<LayoutElement>();
        optionSize.preferredWidth = 64f;
        optionSize.preferredHeight = 11f;
        TMP_Text optionLabel = option.transform.Find("Label").GetComponent<TMP_Text>();
        Kit.ThemeText(optionLabel, UITextStyleRole.Small, UITextColorRole.Primary, false);
        ChatChannelOption optionPart = option.AddComponent<ChatChannelOption>();
        SerializedObject optionFields = new SerializedObject(optionPart);
        Writer.SetObject(optionFields, "button", option.GetComponent<Button>());
        Writer.SetObject(optionFields, "label", optionLabel);
        optionFields.ApplyModifiedPropertiesWithoutUndo();
        option.SetActive(false);

        ChatChannelMenu channelMenu = menu.AddComponent<ChatChannelMenu>();
        SerializedObject fields = new SerializedObject(channelMenu);
        Writer.SetObject(fields, "optionTemplate", optionPart);
        Writer.SetObject(fields, "optionParent", menu.transform);
        Writer.SetColor(fields, "comingSoonColor", Theme.GetTextColor(UITextColorRole.Disabled));
        fields.ApplyModifiedPropertiesWithoutUndo();
        menu.SetActive(false);
        return channelMenu;
    }

    // The desktop editor's layout, shown half as big again in the middle of the panel.
    private ChatTabEditor BuildTabEditor(Transform parent)
    {
        GameObject window = Kit.Kit(UIKitPrefabFactory.WindowName, parent, "Tab Editor");
        Kit.Place(window.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 150f));
        window.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        Transform content = window.transform.Find("Content");
        TMP_Text title = window.transform.Find("HeaderBar/Title").GetComponent<TMP_Text>();
        title.text = "Edit Tab";
        Kit.Record(title);

        Kit.PlaceTopLeft(SmallText(content, "Name Label", "Name", UITextColorRole.Secondary), 0f, 1f, 28f, 10f);
        TMP_InputField nameField = Kit.Kit(UIKitPrefabFactory.InputFieldName, content, "Name Field").GetComponent<TMP_InputField>();
        Kit.PlaceTopLeft(nameField, 30f, 0f, 110f, 12f);
        Kit.PlaceTopLeft(SmallText(content, "Channels Header", "Chat channels", UITextColorRole.Accent), 0f, 16f, 92f, 10f);
        Kit.PlaceTopLeft(SmallText(content, "Messages Header", "Game messages", UITextColorRole.Accent), 98f, 16f, 92f, 10f);
        RectTransform channelList = BuildToggleList(content, "Channel List", 0f);
        RectTransform messageList = BuildToggleList(content, "Message List", 98f);
        ChatCategoryToggleRow rowTemplate = BuildToggleRowTemplate(content);

        Button delete = Kit.Kit(UIKitPrefabFactory.ButtonName, content, "Delete Button").GetComponent<Button>();
        Kit.Place(delete.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(52f, 13f));
        SetKitLabel(delete.transform, "Delete");
        Button save = Kit.Kit(UIKitPrefabFactory.ButtonName, content, "Save Button").GetComponent<Button>();
        Kit.Place(save.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(52f, 13f));
        SetKitLabel(save.transform, "Save");

        ChatTabEditor editor = window.AddComponent<ChatTabEditor>();
        SerializedObject fields = new SerializedObject(editor);
        Writer.SetObject(fields, "title", title);
        Writer.SetObject(fields, "nameField", nameField);
        Writer.SetObject(fields, "rowTemplate", rowTemplate);
        Writer.SetObject(fields, "channelList", channelList);
        Writer.SetObject(fields, "messageList", messageList);
        Writer.SetObject(fields, "saveButton", save);
        Writer.SetObject(fields, "deleteButton", delete);
        Writer.SetObject(fields, "closeButton", window.transform.Find("CloseButton").GetComponent<Button>());
        Writer.SetColor(fields, "comingSoonColor", Theme.GetTextColor(UITextColorRole.Disabled));
        fields.ApplyModifiedPropertiesWithoutUndo();
        window.SetActive(false);
        return editor;
    }

    private RectTransform BuildToggleList(Transform parent, string objectName, float x)
    {
        GameObject list = Kit.Empty(objectName, parent);
        RectTransform rect = Kit.PlaceTopLeft(list.transform, x, 27f, 92f, 74f);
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
        GameObject row = Kit.Empty("Row Template", parent);
        Kit.PlaceTopLeft(row.transform, 0f, 0f, 92f, 10f);
        row.AddComponent<LayoutElement>().preferredHeight = 10f;
        Toggle toggle = Kit.Kit(UIKitPrefabFactory.ToggleName, row.transform, "Toggle").GetComponent<Toggle>();
        Kit.PlaceMiddleLeft(toggle, 0f, 9f, 9f);
        TMP_Text label = SmallText(row.transform, "Label", "Category", UITextColorRole.Primary);
        Kit.ThemeText(label, UITextStyleRole.Small, UITextColorRole.Primary, false); // Coloured by category.
        Kit.Stretch(label, 12f, 0f, 0f, 0f);

        ChatCategoryToggleRow part = row.AddComponent<ChatCategoryToggleRow>();
        SerializedObject fields = new SerializedObject(part);
        Writer.SetObject(fields, "toggle", toggle);
        Writer.SetObject(fields, "label", label);
        fields.ApplyModifiedPropertiesWithoutUndo();
        row.SetActive(false);
        return part;
    }

    private TMP_Text SmallText(Transform parent, string objectName, string value, UITextColorRole colorRole)
    {
        return Kit.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value, UITextStyleRole.Small, colorRole, TextAlignmentOptions.MidlineLeft);
    }

    private void SetKitLabel(Transform button, string value)
    {
        TMP_Text label = button.Find("Label").GetComponent<TMP_Text>();
        Kit.ThemeText(label, UITextStyleRole.Body, UITextColorRole.Primary, true);
        label.text = value;
        Kit.Record(label);
    }

    private ChatIdleFade AddFade(GameObject target, Graphic background, CanvasGroup[] controls, TMP_InputField[] fields, GameObject[] keepAwake, bool canFade)
    {
        ChatIdleFade fade = target.AddComponent<ChatIdleFade>();
        SerializedObject values = new SerializedObject(fade);
        Writer.SetObject(values, "background", background);
        Writer.SetObjectArray(values, "controls", controls);
        Writer.SetObjectArray(values, "inputFields", fields);
        Writer.SetObjectArray(values, "keepAwakeWhileOpen", keepAwake);
        Writer.SetBool(values, "canFade", canFade);
        values.ApplyModifiedPropertiesWithoutUndo();
        return fade;
    }

    private void WriteVectors(SerializedProperty list, Vector2[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).vector2Value = values[i];
    }

    private void WriteStrings(SerializedProperty list, string[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).stringValue = values[i];
    }
}
