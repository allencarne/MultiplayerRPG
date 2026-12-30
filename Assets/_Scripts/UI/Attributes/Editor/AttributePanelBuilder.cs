using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only, for the one-time Attribute migration. Puts a kit window inside the existing
/// Attribute Panel: a character card (class icon, name, class, level, points to spend), one row per
/// stat from the catalog, Reset and Apply buttons, and the stat tooltip beside it. Then wires
/// AttributeUI, AttributePoints, PlayerStats and PlayerUI to the new pieces.
/// </summary>
/// <remarks>
/// The panel root keeps its UIZoom and position, and PlayerUI still opens and closes it. The old
/// close and zoom buttons move into the new header because they're already wired.
/// Layout, in UI pixels: window 172 wide, content 164 wide; rows 10 tall.
/// </remarks>
public class AttributePanelBuilder
{
    public const string WindowName = "Window";
    public const string LegacyName = "Legacy UI (old, disabled)";

    private const float WindowWidth = 172f;
    private const float ContentWidth = 164f;
    private const float WindowChrome = 22f; // Header bar 18 + bottom padding 4, from the kit Window.
    private const float CardHeight = 28f;
    private const float StatsLabelTop = 31f;
    private const float ListTop = 41f;
    private const float ListPadding = 3f;
    private const float ButtonHeight = 12f;
    private const float ButtonWidth = 40f;

    private readonly UIKitElements ui;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly List<string> report;

    private TMP_Text nameText;
    private TMP_Text levelText;
    private TMP_Text classText;
    private Image classIcon;
    private TMP_Text pointsText;
    private Button applyButton;
    private Button resetButton;
    private readonly List<StatRowUI> rows = new List<StatRowUI>();

    public AttributePanelBuilder(UIKitElements ui, UIPolishFactory polish, SerializedFieldWriter writer, List<string> report)
    {
        this.ui = ui;
        this.polish = polish;
        this.writer = writer;
        this.report = report;
    }

    public void Build(AttributePanelParts parts, StatCatalog catalog, GameObject rowPrefab)
    {
        float listHeight = catalog.Definitions.Count * StatRowPrefabBuilder.RowHeight + ListPadding * 2f;
        float buttonsTop = ListTop + listHeight + 3f;
        float windowHeight = buttonsTop + ButtonHeight + WindowChrome;

        PrepareRoot(parts.Root, windowHeight);
        Transform content = BuildWindow(parts).Find("Content");
        BuildCard(content);
        ui.PlaceTopLeft(Label(content, "Stats Label", "Stats", UITextColorRole.Secondary), 2f, StatsLabelTop, 60f, 9f);
        StatTooltip tooltip = new StatTooltipBuilder(ui, writer).Build(parts.Root);
        BuildList(content, listHeight, catalog, rowPrefab, parts.AttributePoints, tooltip);
        BuildButtons(content, buttonsTop);
        MoveOldObjectsToLegacy(parts);
        Wire(parts, catalog);
    }

    // The root stays the panel PlayerUI opens and closes; the window inside it draws everything.
    private void PrepareRoot(RectTransform root, float windowHeight)
    {
        // Keep the left edge where players are used to it.
        float left = root.anchoredPosition.x - root.sizeDelta.x * root.pivot.x;
        root.sizeDelta = new Vector2(WindowWidth, windowHeight);
        root.anchoredPosition = new Vector2(left + WindowWidth * root.pivot.x, root.anchoredPosition.y);

        if (root.TryGetComponent(out Image oldBackground)) oldBackground.enabled = false;
        if (root.TryGetComponent(out UIBounceAnimation oldBounce))
        {
            Object.DestroyImmediate(oldBounce);
            report.Add("Replaced UIBounceAnimation on the panel with a UIAppear entrance on its new Window.");
        }
    }

    private Transform BuildWindow(AttributePanelParts parts)
    {
        GameObject window = ui.Kit(UIKitPrefabFactory.WindowName, parts.Root, WindowName);
        window.transform.SetAsFirstSibling();
        ui.Stretch(window.transform, 0f, 0f, 0f, 0f);
        polish.AddAppear(window, new UIAppearSettings
        {
            Duration = 0.3f, HideDuration = 0.15f, FromOffset = new Vector2(0f, -6f), FromScale = 0.94f
        });

        Transform header = window.transform.Find("HeaderBar");
        TMP_Text title = header.Find("Title").GetComponent<TMP_Text>();
        title.text = "Attributes";
        ui.Record(title);
        ui.Stretch(title.transform, 4f, 40f, 0f, 0f);

        GameObject kitClose = window.transform.Find("CloseButton").gameObject;
        kitClose.SetActive(false);
        ui.Record(kitClose);
        PlaceHeaderButton(parts.CloseButton, header, 2f);
        PlaceHeaderButton(parts.ZoomInButton, header, 14f);
        PlaceHeaderButton(parts.ZoomOutButton, header, 26f);
        AddHeaderDrag(header.gameObject, parts.OldDrag);
        return window.transform;
    }

    private void PlaceHeaderButton(Button button, Transform header, float fromRight)
    {
        button.transform.SetParent(header, false);
        ui.PlaceTopRight(button.transform, fromRight, 2f, 10f, 10f);
        RestyleButton(button, UITextStyleRole.Body);
    }

    private void AddHeaderDrag(GameObject header, DragUI oldDrag)
    {
        DragUI drag = header.AddComponent<DragUI>();
        SerializedObject oldFields = new SerializedObject(oldDrag);
        SerializedObject fields = new SerializedObject(drag);
        writer.SetObject(fields, "rect", oldFields.FindProperty("rect").objectReferenceValue);
        writer.SetObject(fields, "canvas", oldFields.FindProperty("canvas").objectReferenceValue);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private void BuildCard(Transform content)
    {
        GameObject card = ui.Empty("Character Card", content);
        ui.PlaceTopLeft(card.transform, 0f, 0f, ContentWidth, CardHeight);
        ui.ThemeImage(card, UIImageRole.PanelInset, false);

        GameObject slot = ui.Kit(UIKitPrefabFactory.SlotName, card.transform, "Class Slot");
        ui.PlaceTopLeft(slot.transform, 4f, 4f, 20f, 20f);
        classIcon = slot.transform.Find("Icon")?.GetComponent<Image>();
        if (classIcon == null) classIcon = ui.Empty("Icon", slot.transform).AddComponent<Image>();
        ui.Stretch(classIcon, 2f, 2f, 2f, 2f);
        classIcon.enabled = true;
        classIcon.preserveAspect = true;
        classIcon.raycastTarget = false;
        ui.Record(classIcon);

        nameText = ui.Text(UIKitPrefabFactory.TextName, card.transform, "Name", "Player Name",
            UITextStyleRole.Body, UITextColorRole.Primary, TextAlignmentOptions.MidlineLeft);
        ui.PlaceTopLeft(nameText, 28f, 3f, 90f, 12f);
        classText = Label(card.transform, "Class", "Beginner", UITextColorRole.Secondary);
        ui.PlaceTopLeft(classText, 28f, 15f, 70f, 9f);

        levelText = ui.Text(UIKitPrefabFactory.TextName, card.transform, "Level", "Lv 1",
            UITextStyleRole.Body, UITextColorRole.Accent, TextAlignmentOptions.MidlineRight);
        ui.PlaceTopRight(levelText, 5f, 3f, 40f, 12f);
        pointsText = Label(card.transform, "Points", "0 to spend", UITextColorRole.Accent);
        pointsText.alignment = TextAlignmentOptions.MidlineRight;
        ui.PlaceTopRight(pointsText, 5f, 15f, 60f, 9f);
    }

    private void BuildList(Transform content, float height, StatCatalog catalog, GameObject rowPrefab,
        AttributePoints attributePoints, StatTooltip tooltip)
    {
        GameObject list = ui.Empty("Stat List", content);
        ui.PlaceTopLeft(list.transform, 0f, ListTop, ContentWidth, height);
        ui.ThemeImage(list, UIImageRole.PanelInset, false);

        VerticalLayoutGroup layout = list.AddComponent<VerticalLayoutGroup>();
        int padding = Mathf.RoundToInt(ListPadding);
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        rows.Clear();
        foreach (StatDefinition definition in catalog.Definitions)
        {
            if (definition == null) continue;
            GameObject rowObject = (GameObject)PrefabUtility.InstantiatePrefab(rowPrefab, list.transform);
            rowObject.name = "Stat - " + definition.DisplayName;
            rows.Add(SetUpRow(rowObject.GetComponent<StatRowUI>(), definition, attributePoints, tooltip));
        }
        polish.AddStagger(list, 0.12f, 0.02f);
    }

    private StatRowUI SetUpRow(StatRowUI row, StatDefinition definition, AttributePoints attributePoints, StatTooltip tooltip)
    {
        SerializedObject fields = new SerializedObject(row);
        writer.SetObject(fields, "definition", definition);
        writer.SetObject(fields, "attributePoints", attributePoints);
        writer.SetObject(fields, "tooltip", tooltip);
        fields.ApplyModifiedPropertiesWithoutUndo();

        // The row sets these itself at runtime; set here too so the prefab reads right in the Editor.
        Image icon = row.transform.Find("Icon").GetComponent<Image>();
        icon.sprite = definition.Icon;
        ui.Record(icon);
        TMP_Text label = row.transform.Find("Name").GetComponent<TMP_Text>();
        label.text = definition.DisplayName;
        label.color = definition.Color;
        ui.Record(label);
        return row;
    }

    private void BuildButtons(Transform content, float top)
    {
        TMP_Text hint = Label(content, "Hint", "Hover a stat for details", UITextColorRole.Disabled);
        ui.PlaceTopLeft(hint, 2f, top, 80f, ButtonHeight);

        applyButton = KitButton(content, "Apply Button", "Apply");
        ui.PlaceTopRight(applyButton, 0f, top, ButtonWidth, ButtonHeight);
        resetButton = KitButton(content, "Reset Button", "Reset");
        ui.PlaceTopRight(resetButton, ButtonWidth + 3f, top, ButtonWidth, ButtonHeight);
    }

    private Button KitButton(Transform parent, string objectName, string label)
    {
        GameObject buttonObject = ui.Kit(UIKitPrefabFactory.ButtonName, parent, objectName);
        TMP_Text text = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            ui.Record(text);
            ui.ThemeText(text, UITextStyleRole.Small, UITextColorRole.Primary, true);
        }
        return buttonObject.GetComponent<Button>();
    }

    private TMP_Text Label(Transform parent, string objectName, string value, UITextColorRole colorRole)
    {
        return ui.Text(UIKitPrefabFactory.TextSmallName, parent, objectName, value,
            UITextStyleRole.Small, colorRole, TextAlignmentOptions.MidlineLeft);
    }

    /// <summary>Kit look and selection feedback for an existing button, keeping its click listeners.</summary>
    private void RestyleButton(Button button, UITextStyleRole labelRole)
    {
        foreach (SelectedOnPointerEnter old in button.GetComponents<SelectedOnPointerEnter>()) Object.DestroyImmediate(old);
        ui.ThemeButton(button);

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            ui.Stretch(label.transform, 0f, 0f, 0f, 0f);
            label.alignment = TextAlignmentOptions.Center;
            ui.ThemeText(label, labelRole, UITextColorRole.Primary, true);
        }

        polish.AddSelectionFeedback(button.gameObject, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Size, GrowPixels = new Vector2(2f, 2f), LiftPixels = 0f, PressPixels = 1f
        });
    }

    private void MoveOldObjectsToLegacy(AttributePanelParts parts)
    {
        GameObject legacy = ui.Empty(LegacyName, parts.Root);
        legacy.SetActive(false);
        parts.OldTitleBar.SetParent(legacy.transform, false);
        parts.OldAttributes.SetParent(legacy.transform, false);
        report.Add($"Moved the old title bar and stat list into '{LegacyName}' (disabled). Delete it by hand once you're happy.");
    }

    private void Wire(AttributePanelParts parts, StatCatalog catalog)
    {
        SerializedObject attributeUI = new SerializedObject(parts.AttributeUI);
        writer.SetObject(attributeUI, "attributePoints", parts.AttributePoints);
        writer.SetObject(attributeUI, "txt_PlayerName", nameText);
        writer.SetObject(attributeUI, "txt_PlayerLevel", levelText);
        writer.SetObject(attributeUI, "txt_PlayerClass", classText);
        writer.SetObject(attributeUI, "img_classIcon", classIcon);
        writer.SetObject(attributeUI, "txt_PlayerAP", pointsText);
        writer.SetObjectArray(attributeUI, "rows", rows.ToArray());
        attributeUI.ApplyModifiedPropertiesWithoutUndo();

        GameObject firstRow = rows.Count > 0 ? rows[0].gameObject : applyButton.gameObject;
        SerializedObject points = new SerializedObject(parts.AttributePoints);
        writer.SetObject(points, "applyButton", applyButton);
        writer.SetObject(points, "resetButton", resetButton);
        writer.SetObject(points, "buttonToSelect", firstRow);
        points.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject stats = new SerializedObject(parts.Stats);
        writer.SetObject(stats, "statCatalog", catalog);
        stats.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject playerUI = new SerializedObject(parts.PlayerUI);
        writer.SetObject(playerUI, "attributeFirstSelected", firstRow);
        playerUI.ApplyModifiedPropertiesWithoutUndo();

        report.Add($"Wired AttributeUI ({rows.Count} rows), AttributePoints (Apply, Reset), PlayerStats (stat catalog) and PlayerUI (first selected: {firstRow.name}).");
    }
}
