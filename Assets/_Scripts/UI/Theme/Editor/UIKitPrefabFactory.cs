using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Builds the UI kit prefabs in Assets/Prefabs/UI/Kit. Each prefab's own values match the given
/// theme, so it looks the same in the Editor as it does in Play Mode.
/// </summary>
public class UIKitPrefabFactory
{
    private const string KitParentFolder = "Assets/Prefabs/UI";
    private const string KitFolderName = "Kit";
    private const string KitFolder = KitParentFolder + "/" + KitFolderName;

    public const string TextName = "Prefab_UI_Kit_Text";
    public const string TextSmallName = "Prefab_UI_Kit_Text_Small";
    public const string TextHeaderName = "Prefab_UI_Kit_Text_Header";
    public const string TextTitleName = "Prefab_UI_Kit_Text_Title";
    public const string PanelName = "Prefab_UI_Kit_Panel";
    public const string PanelInsetName = "Prefab_UI_Kit_Panel_Inset";
    public const string ButtonName = "Prefab_UI_Kit_Button";
    public const string SlotName = "Prefab_UI_Kit_Slot";
    public const string DividerName = "Prefab_UI_Kit_Divider";
    public const string WindowName = "Prefab_UI_Kit_Window";
    public const string ListRowName = "Prefab_UI_Kit_ListRow";
    public const string GroupHeaderName = "Prefab_UI_Kit_GroupHeader";
    public const string TabName = "Prefab_UI_Kit_Tab";
    public const string SliderName = "Prefab_UI_Kit_Slider";
    public const string ToggleName = "Prefab_UI_Kit_Toggle";
    public const string StepperName = "Prefab_UI_Kit_Stepper";
    public const string TooltipName = "Prefab_UI_Kit_Tooltip";
    public const string InputFieldName = "Prefab_UI_Kit_InputField";

    private const float ListRowHeight = 12f;
    private const float InputFieldHeight = 14f;
    private const string InputFieldPlaceholder = "Type here...";
    private const float GroupHeaderHeight = 11f;
    private const int TooltipPadding = 4;
    private const float TooltipSpacing = 2f;
    private const float TooltipIconSize = 18f;

    private readonly UITheme theme;
    private readonly UIThemeSettings settings;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;
    private Scene workScene;
    private UIPolishFactory polish;

    private UIPolishFactory Polish => polish ??= new UIPolishFactory(settings, theme, writer);

    public UIKitPrefabFactory(UITheme theme, UIThemeSettings settings, SerializedFieldWriter writer, List<string> report)
    {
        this.theme = theme;
        this.settings = settings;
        this.writer = writer;
        this.report = report;
    }

    public GameObject Load(string prefabName) => AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(prefabName));

    public void Build(Scene scene)
    {
        workScene = scene;
        if (!AssetDatabase.IsValidFolder(KitFolder)) AssetDatabase.CreateFolder(KitParentFolder, KitFolderName);

        GameObject text = BuildIfMissing(TextName, CreateText);
        GameObject small = BuildIfMissing(TextSmallName, () => CreateTextVariant(text, TextSmallName, UITextStyleRole.Small,
            UITextColorRole.Secondary, "Small text", new Vector2(100f, 10f)));
        GameObject header = BuildIfMissing(TextHeaderName, () => CreateTextVariant(text, TextHeaderName,
            UITextStyleRole.Header, UITextColorRole.Primary, "Header", new Vector2(120f, 16f)));
        BuildIfMissing(TextTitleName, () => CreateTextVariant(text, TextTitleName, UITextStyleRole.Title,
            UITextColorRole.Accent, "Title", new Vector2(160f, 20f)));

        GameObject panel = BuildIfMissing(PanelName, CreatePanel);
        BuildIfMissing(PanelInsetName, () => CreatePanelInset(panel));

        GameObject button = BuildIfMissing(ButtonName, () => CreateButton(text));
        GameObject slot = BuildIfMissing(SlotName, CreateSlot);
        GameObject divider = BuildIfMissing(DividerName, CreateDivider);
        BuildIfMissing(WindowName, () => CreateWindow(panel, header, button));

        // Pieces that come with their animation, so a panel built from them is juiced already.
        BuildIfMissing(ListRowName, () => CreateListRow(text));
        BuildIfMissing(GroupHeaderName, () => CreateGroupHeader(small));
        BuildIfMissing(TabName, () => CreateTab(button));

        // Controls for settings and options.
        BuildIfMissing(SliderName, CreateSlider);
        BuildIfMissing(ToggleName, CreateToggle);
        BuildIfMissing(StepperName, () => CreateStepper(text, button));
        BuildIfMissing(InputFieldName, () => CreateInputField(text));

        // The one tooltip every hover in the game uses.
        BuildIfMissing(TooltipName, () => CreateTooltip(panel, text, header, slot, divider));
    }

    /// <summary>
    /// A Panel variant that fits its content: an icon slot, title and subtitle, a divider, the body, a
    /// footer and grey action hints. TooltipView hides the empty parts and sets the width. Never blocks
    /// the mouse, and fades in with the Fade role.
    /// </summary>
    private GameObject CreateTooltip(GameObject panelPrefab, GameObject textPrefab, GameObject headerPrefab,
        GameObject slotPrefab, GameObject dividerPrefab)
    {
        GameObject root = InstantiateRoot(panelPrefab, TooltipName);
        ((RectTransform)root.transform).pivot = new Vector2(0f, 1f); // TooltipPlacer gives the top-left corner.
        SetSize(root, new Vector2(110f, 50f)); // Also records the pivot change on the variant.
        Image background = root.GetComponent<Image>();
        background.raycastTarget = false;
        Record(background);

        AddVerticalLayout(root, TooltipPadding, TooltipSpacing);
        ContentSizeFitter fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; // TooltipView sets the width.
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject headerRow = CreateTooltipHeader(root.transform, headerPrefab, textPrefab, slotPrefab,
            out GameObject iconSlot, out Image icon, out Image rarity, out Image quality, out TMP_Text title, out TMP_Text subtitle);
        GameObject divider = InstantiateChild(dividerPrefab, root.transform, "Divider");
        divider.AddComponent<LayoutElement>().preferredHeight = 1f;

        TMP_Text body = CreateTooltipText(textPrefab, root.transform, "Body", "What it does.", UITextColorRole.Primary);
        TMP_Text footer = CreateTooltipText(textPrefab, root.transform, "Footer", "10 coins", UITextColorRole.Primary);
        TMP_Text hints = CreateTooltipText(textPrefab, root.transform, "Hints", "Right Click Options", UITextColorRole.Disabled);

        Polish.AddAppear(root, UIEntranceRole.Fade);
        if (!root.TryGetComponent(out CanvasGroup group)) group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        TooltipView view = root.AddComponent<TooltipView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "header", headerRow);
        writer.SetObject(fields, "iconSlot", iconSlot);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "iconBackground", rarity);
        writer.SetObject(fields, "iconBorder", quality);
        writer.SetObject(fields, "title", title);
        writer.SetObject(fields, "subtitle", subtitle);
        writer.SetObject(fields, "divider", divider);
        writer.SetObject(fields, "body", body);
        writer.SetObject(fields, "footer", footer);
        writer.SetObject(fields, "hints", hints);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // The icon slot on the left, with the title over the subtitle beside it.
    private GameObject CreateTooltipHeader(Transform parent, GameObject headerPrefab, GameObject textPrefab, GameObject slotPrefab,
        out GameObject iconSlot, out Image icon, out Image rarity, out Image quality, out TMP_Text title, out TMP_Text subtitle)
    {
        GameObject row = CreateUiObject("Header", Vector2.zero, parent);
        HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 3f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        iconSlot = CreateTooltipIconSlot(slotPrefab, row.transform, out icon, out rarity, out quality);

        GameObject names = CreateUiObject("Names", Vector2.zero, row.transform);
        AddVerticalLayout(names, 0, 0f);
        names.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject titleObject = InstantiateChild(headerPrefab, names.transform, "Title");
        SetText(titleObject, "Tooltip", TextAlignmentOptions.MidlineLeft);
        SetAppliesColor(titleObject, false); // TooltipView colours it, e.g. by rarity.
        title = titleObject.GetComponent<TMP_Text>();
        subtitle = CreateTooltipText(textPrefab, names.transform, "Subtitle", "Kind", UITextColorRole.Secondary);
        return row;
    }

    // The kit Slot, with a rarity fill behind the icon and a quality outline over it.
    private GameObject CreateTooltipIconSlot(GameObject slotPrefab, Transform parent, out Image icon, out Image rarity, out Image quality)
    {
        GameObject slot = InstantiateChild(slotPrefab, parent, "Icon Slot");
        LayoutElement size = slot.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = TooltipIconSize;
        size.minHeight = size.preferredHeight = TooltipIconSize;
        icon = slot.transform.Find("Icon").GetComponent<Image>();

        GameObject fill = CreateUiObject("Rarity", Vector2.zero, slot.transform);
        Stretch(fill, 1f, 1f, 1f, 1f);
        fill.transform.SetAsFirstSibling();
        rarity = fill.AddComponent<Image>();
        rarity.raycastTarget = false;
        rarity.enabled = false;

        GameObject outline = CreateUiObject("Quality Border", Vector2.zero, slot.transform);
        Stretch(outline, 0f, 0f, 0f, 0f);
        quality = outline.AddComponent<Image>();
        quality.sprite = theme.GetImageStyle(UIImageRole.Divider).Sprite; // 9-sliced: draws a 1-pixel outline.
        quality.type = Image.Type.Sliced;
        quality.fillCenter = false;
        quality.raycastTarget = false;
        quality.enabled = false;
        return slot;
    }

    // Small text that wraps, so long descriptions break inside the tooltip's max width.
    private TMP_Text CreateTooltipText(GameObject textPrefab, Transform parent, string objectName, string sample, UITextColorRole colorRole)
    {
        GameObject textObject = InstantiateChild(textPrefab, parent, objectName);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        ConfigureThemedText(textObject.GetComponent<ThemedText>(), UITextStyleRole.Small, colorRole);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        SetText(textObject, sample, TextAlignmentOptions.TopLeft);
        return text;
    }

    private void AddVerticalLayout(GameObject target, int padding, float spacing)
    {
        VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    /// <summary>
    /// A horizontal slider: an inset track, an accent fill and a handle with the button look and colours.
    /// Arrow keys or a controller's left / right move it while it's selected.
    /// </summary>
    private GameObject CreateSlider()
    {
        GameObject root = CreateUiObject(SliderName, new Vector2(90f, 10f), null);

        GameObject track = CreateUiObject("Track", Vector2.zero, root.transform);
        Stretch(track, 0f, 0f, 3f, 3f);
        Image trackImage = track.AddComponent<Image>();
        ConfigureThemedImage(track.AddComponent<ThemedImage>(), UIImageRole.PanelInset);
        trackImage.raycastTarget = true; // Clicking the track jumps the handle there.

        GameObject fillArea = CreateUiObject("Fill Area", Vector2.zero, root.transform);
        // Same side insets as the handle's area, so the fill ends under the handle's centre.
        Stretch(fillArea, 3f, 3f, 4f, 4f);
        GameObject fill = CreateUiObject("Fill", Vector2.zero, fillArea.transform);
        Stretch(fill, 0f, 0f, 0f, 0f);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.raycastTarget = false;
        ConfigureThemedColorImage(fill.AddComponent<ThemedColorImage>(), UITextColorRole.Accent, 0.85f);

        GameObject handleArea = CreateUiObject("Handle Slide Area", Vector2.zero, root.transform);
        Stretch(handleArea, 3f, 3f, 0f, 0f);
        GameObject handle = CreateUiObject("Handle", new Vector2(6f, 0f), handleArea.transform);
        RectTransform handleRect = (RectTransform)handle.transform;
        handleRect.anchorMin = new Vector2(0f, 0f);
        handleRect.anchorMax = new Vector2(0f, 1f);
        handleRect.sizeDelta = new Vector2(6f, 0f);
        Image handleImage = handle.AddComponent<Image>();
        MatchImage(handleImage, theme.ButtonSprite, Color.white);

        Slider slider = root.AddComponent<Slider>();
        slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.transition = Selectable.Transition.ColorTint;
        slider.colors = theme.ButtonColors;
        slider.value = 0.5f;
        AddThemedSelectable(root, true);
        return root;
    }

    /// <summary>A small slot-style box with an accent check, and a punch the code that owns it plays on change.</summary>
    private GameObject CreateToggle()
    {
        GameObject root = CreateUiObject(ToggleName, new Vector2(10f, 10f), null);

        GameObject box = CreateUiObject("Box", Vector2.zero, root.transform);
        Stretch(box, 0f, 0f, 0f, 0f);
        Image boxImage = box.AddComponent<Image>();
        ConfigureThemedImage(box.AddComponent<ThemedImage>(), UIImageRole.Slot);
        boxImage.raycastTarget = true;

        GameObject check = CreateUiObject("Check", Vector2.zero, box.transform);
        Stretch(check, 2f, 2f, 2f, 2f);
        Image checkImage = check.AddComponent<Image>();
        checkImage.raycastTarget = false;
        ConfigureThemedColorImage(check.AddComponent<ThemedColorImage>(), UITextColorRole.Accent, 1f);

        Toggle toggle = root.AddComponent<Toggle>();
        toggle.targetGraphic = boxImage;
        toggle.graphic = checkImage;
        toggle.transition = Selectable.Transition.ColorTint;
        toggle.colors = theme.ButtonColors;
        toggle.isOn = true;
        // The box keeps the slot sprite; only the colours come from the button theme.
        AddThemedSelectable(root, false);
        Polish.AddPunch(root, null, UIPunchRole.Nudge);
        return root;
    }

    /// <summary>"&lt; Option &gt;": an inset with the value in the middle and arrow buttons each side.</summary>
    private GameObject CreateStepper(GameObject textPrefab, GameObject buttonPrefab)
    {
        GameObject root = CreateUiObject(StepperName, new Vector2(80f, 12f), null);
        Image background = root.AddComponent<Image>();
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.PanelInset);
        background.raycastTarget = true;

        Button left = CreateStepperArrow(buttonPrefab, root.transform, "Left", "<", 0f);
        Button right = CreateStepperArrow(buttonPrefab, root.transform, "Right", ">", 1f);

        GameObject value = InstantiateChild(textPrefab, root.transform, "Value");
        Stretch(value, 12f, 12f, 0f, 0f);
        SetText(value, "Option", TextAlignmentOptions.Center);
        SetSingleLine(value);
        UIPunch punch = Polish.AddPunch(value, null, UIPunchRole.Nudge);

        UIOptionStepper stepper = root.AddComponent<UIOptionStepper>();
        stepper.targetGraphic = background;
        stepper.transition = Selectable.Transition.ColorTint;
        stepper.colors = theme.ButtonColors;
        SerializedObject fields = new SerializedObject(stepper);
        writer.SetObject(fields, "leftButton", left);
        writer.SetObject(fields, "rightButton", right);
        writer.SetObject(fields, "valueText", value.GetComponent<TMP_Text>());
        writer.SetObject(fields, "valuePunch", punch);
        fields.ApplyModifiedPropertiesWithoutUndo();
        // The inset keeps its sprite; only the colours come from the button theme.
        AddThemedSelectable(root, false);
        return root;
    }

    /// <summary>
    /// A one-line text box: an inset holding the typed text and a grey placeholder, with an accent caret
    /// and a soft highlight behind selected text. Rich text is off, so tags a player types show as typed.
    /// A controller's selection pulses an outline; nothing grows, which would move the text being typed.
    /// </summary>
    private GameObject CreateInputField(GameObject textPrefab)
    {
        GameObject root = CreateUiObject(InputFieldName, new Vector2(120f, InputFieldHeight), null);
        Image background = root.AddComponent<Image>();
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.PanelInset);
        background.raycastTarget = true; // Clicking anywhere on the box starts typing.

        // The mask keeps long text inside the box while it scrolls sideways.
        GameObject area = CreateUiObject("Text Area", Vector2.zero, root.transform);
        Stretch(area, 3f, 3f, 1f, 1f);
        area.AddComponent<RectMask2D>();
        TMP_Text placeholder = CreateInputText(textPrefab, area.transform, "Placeholder", InputFieldPlaceholder, UITextColorRole.Disabled);
        TMP_Text typed = CreateInputText(textPrefab, area.transform, "Text", string.Empty, UITextColorRole.Primary);

        TMP_InputField field = root.AddComponent<TMP_InputField>();
        field.textViewport = (RectTransform)area.transform;
        field.textComponent = typed;
        field.placeholder = placeholder;
        field.targetGraphic = background;
        field.transition = Selectable.Transition.ColorTint;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.richText = false;
        field.caretWidth = 1;
        MatchInputFont(field);
        field.text = string.Empty;

        ThemedInputField themed = root.AddComponent<ThemedInputField>();
        writer.AssignThemeSettings(themed, settings);
        MatchInputColors(field, themed);

        Polish.AddSelectionFeedback(root, new UISelectionFeedbackSettings { GrowPixels = Vector2.zero, LiftPixels = 0f, PressPixels = 0f });
        return root;
    }

    private TMP_Text CreateInputText(GameObject textPrefab, Transform parent, string objectName, string sample, UITextColorRole colorRole)
    {
        GameObject textObject = InstantiateChild(textPrefab, parent, objectName);
        Stretch(textObject, 0f, 0f, 0f, 0f);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        ConfigureThemedText(textObject.GetComponent<ThemedText>(), UITextStyleRole.Body, colorRole);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow; // The box scrolls the text; it's never cut with "...".
        SetText(textObject, sample, TextAlignmentOptions.MidlineLeft);
        return text;
    }

    // The box's own font settings, which TMP pushes onto both texts. Set to the theme's Body text so
    // the Inspector agrees with what ThemedText applies.
    private void MatchInputFont(TMP_InputField field)
    {
        UITheme.TextStyle style = theme.GetTextStyle(UITextStyleRole.Body);
        if (style.Font != null) field.fontAsset = style.Font;
        if (style.Size > 0f) field.pointSize = style.Size;
    }

    // The same colours ThemedInputField applies in Play Mode, so the prefab looks right in the Editor.
    private void MatchInputColors(TMP_InputField field, ThemedInputField themed)
    {
        field.colors = theme.ButtonColors;
        field.customCaretColor = true;
        field.caretColor = theme.GetTextColor(UITextColorRole.Accent);
        field.selectionColor = themed.SelectionColor(theme);
    }

    private Button CreateStepperArrow(GameObject buttonPrefab, Transform parent, string objectName, string label, float side)
    {
        GameObject arrow = InstantiateChild(buttonPrefab, parent, objectName);
        Place(arrow, new Vector2(side, 0.5f), new Vector2(side, 0.5f), new Vector2(side < 0.5f ? 1f : -1f, 0f), new Vector2(10f, 10f));
        GameObject arrowLabel = arrow.transform.Find("Label").gameObject;
        Stretch(arrowLabel, 0f, 0f, 0f, 0f);
        SetText(arrowLabel, label, TextAlignmentOptions.Center);

        // A controller selects the stepper itself and steps with left / right, never the arrows.
        Button button = arrow.GetComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        Record(button);
        return button;
    }

    private void AddThemedSelectable(GameObject target, bool applySprite)
    {
        ThemedSelectable themed = target.AddComponent<ThemedSelectable>();
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetBool(fields, "applySprite", applySprite);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void ConfigureThemedColorImage(ThemedColorImage themed, UITextColorRole colorRole, float alpha)
    {
        SerializedObject fields = new SerializedObject(themed);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetEnum(fields, "colorRole", (int)colorRole);
        writer.SetFloat(fields, "alpha", alpha);
        fields.ApplyModifiedPropertiesWithoutUndo();
        Color color = theme.GetTextColor(colorRole);
        color.a *= alpha;
        themed.GetComponent<Image>().color = color;
    }

    private GameObject BuildIfMissing(string prefabName, Func<GameObject> create)
    {
        GameObject existing = Load(prefabName);
        if (existing != null)
        {
            report.Add("Kept existing " + prefabName);
            return existing;
        }

        GameObject root = create();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PathFor(prefabName));
        Object.DestroyImmediate(root);
        report.Add(prefab != null ? "Created " + prefabName : "FAILED to save " + prefabName);
        return prefab;
    }

    private GameObject CreateText()
    {
        GameObject root = CreateUiObject(TextName, new Vector2(100f, 12f), null);
        TextMeshProUGUI text = root.AddComponent<TextMeshProUGUI>();
        text.text = "Text";
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.MidlineLeft;

        ThemedText themed = root.AddComponent<ThemedText>();
        ConfigureThemedText(themed, UITextStyleRole.Body, UITextColorRole.Primary);
        return root;
    }

    private GameObject CreateTextVariant(GameObject basePrefab, string variantName, UITextStyleRole styleRole,
        UITextColorRole colorRole, string sample, Vector2 size)
    {
        GameObject root = InstantiateRoot(basePrefab, variantName);
        SetSize(root, size);
        ConfigureThemedText(root.GetComponent<ThemedText>(), styleRole, colorRole);
        SetText(root, sample);
        return root;
    }

    private GameObject CreatePanel()
    {
        GameObject root = CreateUiObject(PanelName, new Vector2(160f, 100f), null);
        Image image = root.AddComponent<Image>();
        image.raycastTarget = true; // Windows block clicks from reaching whatever is behind them.
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.Panel);
        return root;
    }

    private GameObject CreatePanelInset(GameObject panelPrefab)
    {
        GameObject root = InstantiateRoot(panelPrefab, PanelInsetName);
        SetSize(root, new Vector2(140f, 60f));
        ConfigureThemedImage(root.GetComponent<ThemedImage>(), UIImageRole.PanelInset);
        return root;
    }

    private GameObject CreateButton(GameObject textPrefab)
    {
        GameObject root = CreateUiObject(ButtonName, new Vector2(64f, 14f), null);
        Image image = root.AddComponent<Image>();
        MatchImage(image, theme.ButtonSprite, Color.white);

        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = theme.ButtonColors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        writer.AssignThemeSettings(root.AddComponent<ThemedButton>(), settings);

        GameObject label = InstantiateChild(textPrefab, root.transform, "Label");
        Stretch(label, 2f, 2f, 1f, 1f);
        SetText(label, "Button", TextAlignmentOptions.Center);

        Polish.AddSelectionFeedback(root, new UISelectionFeedbackSettings());
        return root;
    }

    /// <summary>
    /// A clickable list row with no frame: a label and a "Selected" highlight. Slides in with the Row
    /// role, cascading down its list. Its label colour is left to code (rows colour by state).
    /// </summary>
    private GameObject CreateListRow(GameObject textPrefab)
    {
        GameObject root = CreateUiObject(ListRowName, new Vector2(120f, ListRowHeight), null);
        AddStripButton(root);
        root.AddComponent<LayoutElement>().preferredHeight = ListRowHeight;

        Color selectedColor = theme.ButtonColors.highlightedColor;
        selectedColor.a = 0.22f;
        GameObject selected = CreateUiObject("Selected", Vector2.zero, root.transform);
        Stretch(selected, 0f, 0f, 0f, 0f);
        Image selectedImage = selected.AddComponent<Image>();
        selectedImage.color = selectedColor;
        selectedImage.raycastTarget = false;
        Polish.AddAppear(selected, UIEntranceRole.Fade);
        selected.SetActive(false);

        GameObject label = InstantiateChild(textPrefab, root.transform, "Label");
        Stretch(label, 3f, 2f, 0f, 0f);
        SetText(label, "List row", TextAlignmentOptions.MidlineLeft);
        SetSingleLine(label);
        SetAppliesColor(label, false);

        Polish.AddAppear(root, UIEntranceRole.Row, UISlideFrom.Left);
        return root;
    }

    /// <summary>
    /// A clickable heading for a group or section: a +/- chevron, a title and a count. The chevron
    /// punches when clicked and the count when it rises (wired by the code that owns it). No entrance
    /// of its own, since its container decides how it appears.
    /// </summary>
    private GameObject CreateGroupHeader(GameObject smallTextPrefab)
    {
        GameObject root = CreateUiObject(GroupHeaderName, new Vector2(120f, GroupHeaderHeight), null);
        AddStripButton(root);
        root.AddComponent<LayoutElement>().preferredHeight = GroupHeaderHeight;

        GameObject chevron = CreateHeaderText(smallTextPrefab, root.transform, "Chevron", "-", TextAlignmentOptions.Center, UITextColorRole.Accent);
        Place(chevron, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(3.5f, 0f), new Vector2(7f, 9f));
        Polish.AddPunch(chevron, null, UIPunchRole.Celebrate);

        GameObject title = CreateHeaderText(smallTextPrefab, root.transform, "Title", "Group", TextAlignmentOptions.MidlineLeft, UITextColorRole.Accent);
        Stretch(title, 9f, 20f, 0f, 0f);

        GameObject count = CreateHeaderText(smallTextPrefab, root.transform, "Count", "0", TextAlignmentOptions.MidlineRight, UITextColorRole.Secondary);
        Place(count, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-1f, 0f), new Vector2(18f, 9f));
        Polish.AddPunch(count, null, UIPunchRole.Nudge);
        return root;
    }

    /// <summary>
    /// A kit Button with a line under it that pops in while its tab is open. The label colour is left
    /// to code, which colours the open tab.
    /// </summary>
    private GameObject CreateTab(GameObject buttonPrefab)
    {
        GameObject root = InstantiateRoot(buttonPrefab, TabName);
        SetSize(root, new Vector2(72f, 14f));
        SetAppliesColor(root.transform.Find("Label").gameObject, false);

        GameObject mark = CreateUiObject("Open Mark", Vector2.zero, root.transform);
        RectTransform rect = (RectTransform)mark.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(6f, -2f);
        rect.offsetMax = new Vector2(-6f, -1f);
        Image image = mark.AddComponent<Image>();
        image.color = theme.ButtonColors.highlightedColor;
        image.raycastTarget = false;
        Polish.AddAppear(mark, UIEntranceRole.Pop);
        mark.SetActive(false);
        return root;
    }

    private GameObject CreateHeaderText(GameObject prefab, Transform parent, string objectName, string value, TextAlignmentOptions alignment, UITextColorRole colorRole)
    {
        GameObject text = InstantiateChild(prefab, parent, objectName);
        ConfigureThemedText(text.GetComponent<ThemedText>(), UITextStyleRole.Small, colorRole);
        SetText(text, value, alignment);
        SetSingleLine(text);
        return text;
    }

    // Invisible until hovered or selected, then a soft theme highlight.
    private void AddStripButton(GameObject target)
    {
        Image background = target.AddComponent<Image>();
        background.color = Color.white;
        Button button = target.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        Color highlight = theme.ButtonColors.highlightedColor;
        button.colors = new ColorBlock
        {
            normalColor = new Color(1f, 1f, 1f, 0f),
            highlightedColor = new Color(highlight.r, highlight.g, highlight.b, 0.16f),
            pressedColor = new Color(highlight.r, highlight.g, highlight.b, 0.28f),
            selectedColor = new Color(highlight.r, highlight.g, highlight.b, 0.16f),
            disabledColor = new Color(1f, 1f, 1f, 0f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f,
        };
    }

    private void SetSingleLine(GameObject target)
    {
        TMP_Text text = target.GetComponent<TMP_Text>();
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        Record(text);
    }

    private void SetAppliesColor(GameObject target, bool appliesColor)
    {
        SerializedObject serialized = new SerializedObject(target.GetComponent<ThemedText>());
        writer.SetBool(serialized, "applyColor", appliesColor);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Record(target.GetComponent<ThemedText>());
    }

    private void Place(GameObject target, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Record(rect);
    }

    private GameObject CreateSlot()
    {
        GameObject root = CreateUiObject(SlotName, new Vector2(18f, 18f), null);
        root.AddComponent<Image>();
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.Slot);

        GameObject icon = CreateUiObject("Icon", Vector2.zero, root.transform);
        Stretch(icon, 1f, 1f, 1f, 1f);
        Image iconImage = icon.AddComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false; // An Image with no sprite draws a white box; enable it when an icon is set.
        return root;
    }

    private GameObject CreateDivider()
    {
        GameObject root = CreateUiObject(DividerName, new Vector2(100f, 1f), null);
        Image image = root.AddComponent<Image>();
        image.raycastTarget = false;
        ConfigureThemedImage(root.AddComponent<ThemedImage>(), UIImageRole.Divider);
        image.type = Image.Type.Simple; // A 1-unit-tall line has no room for 9-slice borders.
        return root;
    }

    private GameObject CreateWindow(GameObject panelPrefab, GameObject headerPrefab, GameObject buttonPrefab)
    {
        GameObject root = InstantiateRoot(panelPrefab, WindowName);
        SetSize(root, new Vector2(200f, 140f));

        GameObject headerBar = CreateHeaderBar(root.transform);
        GameObject title = InstantiateChild(headerPrefab, headerBar.transform, "Title");
        Stretch(title, 4f, 16f, 0f, 0f);
        SetText(title, "Window", TextAlignmentOptions.MidlineLeft);

        CreateCloseButton(buttonPrefab, root.transform);

        GameObject contentArea = CreateUiObject("Content", Vector2.zero, root.transform);
        Stretch(contentArea, 4f, 4f, 18f, 4f);
        return root;
    }

    private GameObject CreateHeaderBar(Transform parent)
    {
        GameObject headerBar = CreateUiObject("HeaderBar", Vector2.zero, parent);
        RectTransform rect = (RectTransform)headerBar.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -2f);
        rect.sizeDelta = new Vector2(-4f, 14f);
        headerBar.AddComponent<Image>().raycastTarget = true;
        ConfigureThemedImage(headerBar.AddComponent<ThemedImage>(), UIImageRole.HeaderBar);
        return headerBar;
    }

    private void CreateCloseButton(GameObject buttonPrefab, Transform parent)
    {
        GameObject close = InstantiateChild(buttonPrefab, parent, "CloseButton");
        RectTransform rect = (RectTransform)close.transform;
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-4f, -4f);
        rect.sizeDelta = new Vector2(10f, 10f);
        Record(rect);

        GameObject label = close.transform.Find("Label").gameObject;
        Stretch(label, 0f, 0f, 0f, 0f);
        SetText(label, "X", TextAlignmentOptions.Center);
    }

    private void ConfigureThemedText(ThemedText themed, UITextStyleRole styleRole, UITextColorRole colorRole)
    {
        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "styleRole", (int)styleRole);
        writer.SetEnum(serialized, "colorRole", (int)colorRole);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        TMP_Text text = themed.GetComponent<TMP_Text>();
        UITheme.TextStyle style = theme.GetTextStyle(styleRole);
        if (style.Font != null) text.font = style.Font;
        if (style.Material != null) text.fontSharedMaterial = style.Material;
        if (style.Size > 0f) text.fontSize = style.Size;
        text.color = theme.GetTextColor(colorRole);
        Record(text);
    }

    private void ConfigureThemedImage(ThemedImage themed, UIImageRole role)
    {
        SerializedObject serialized = new SerializedObject(themed);
        writer.SetObject(serialized, "themeSettings", settings);
        writer.SetEnum(serialized, "role", (int)role);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        UITheme.ImageStyle style = theme.GetImageStyle(role);
        MatchImage(themed.GetComponent<Image>(), style.Sprite, style.Color);
    }

    private void MatchImage(Image image, Sprite sprite, Color color)
    {
        image.sprite = sprite;
        bool hasBorder = sprite != null && sprite.border != Vector4.zero;
        image.type = hasBorder ? Image.Type.Sliced : Image.Type.Simple;
        image.fillCenter = true;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = color;
        Record(image);
    }

    private void SetText(GameObject target, string value, TextAlignmentOptions? alignment = null)
    {
        TMP_Text text = target.GetComponent<TMP_Text>();
        text.text = value;
        if (alignment.HasValue) text.alignment = alignment.Value;
        Record(text);
    }

    private GameObject CreateUiObject(string objectName, Vector2 size, Transform parent)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        RectTransform rect = (RectTransform)gameObject.transform;
        if (parent != null) rect.SetParent(parent, false);
        rect.sizeDelta = size;
        return gameObject;
    }

    private GameObject InstantiateRoot(GameObject prefab, string objectName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, workScene);
        instance.name = objectName;
        return instance;
    }

    private GameObject InstantiateChild(GameObject prefab, Transform parent, string objectName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = objectName;
        return instance;
    }

    private void SetSize(GameObject target, Vector2 size)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.sizeDelta = size;
        Record(rect);
    }

    private void Stretch(GameObject target, float left, float right, float top, float bottom)
    {
        RectTransform rect = (RectTransform)target.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        Record(rect);
    }

    // Changes made by script to a prefab instance must be recorded, or Unity can drop them on save.
    private void Record(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    private string PathFor(string prefabName) => KitFolder + "/" + prefabName + ".prefab";
}
