using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the new settings window inside the player prefab's Settings Panel: category tabs
/// down the left, a scrolling page of settings on the right, and a footer with the hovered setting's
/// description, Restore Defaults and Leave Game. Wires SettingsPanelUI and SettingsStore.
/// </summary>
public class SettingsPanelBuilder
{
    private const float TabColumnWidth = 78f;
    private const float FooterHeight = 30f;
    private const float ButtonHeight = 13f;
    private readonly Vector2 panelSize = new Vector2(320f, 230f);

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly SettingsPanelShell shell;

    public SettingsPanelBuilder(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer, UIKitElements kit, UIPolishFactory polish, SettingsPanelShell shell)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        this.kit = kit;
        this.polish = polish;
        this.shell = shell;
    }

    /// <returns>The first tab, the window's first selected element for controllers.</returns>
    public GameObject Build(RectTransform panel, SettingsCategory[] categories, StringBuilder report)
    {
        Button oldLeave = FindOldLeaveButton(panel);
        (RectTransform content, TMP_Text _, Button _) = shell.Rebuild(panel, panelSize, "Settings", report);

        SettingsTabUI firstTab = BuildTabs(content);
        (ScrollRect scroll, Transform rows) = BuildPage(content);
        SettingsRowBuilder.Templates templates = new SettingsRowBuilder(writer, kit, polish, shell).Build(rows);
        (TMP_Text description, Button restore) = BuildFooter(content, oldLeave, report);

        SettingsStore store = panel.GetComponent<SettingsStore>();
        if (store == null) store = panel.gameObject.AddComponent<SettingsStore>();
        SettingsPanelUI view = panel.gameObject.AddComponent<SettingsPanelUI>();
        writer.AssignThemeSettings(view, settings);
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "store", store);
        writer.SetObjectArray(fields, "categories", categories);
        writer.SetObject(fields, "tabTemplate", firstTab);
        writer.SetObject(fields, "pageScroll", scroll);
        writer.SetObject(fields, "sectionTemplate", templates.Section);
        writer.SetObject(fields, "sliderTemplate", templates.Slider);
        writer.SetObject(fields, "toggleTemplate", templates.Toggle);
        writer.SetObject(fields, "choiceTemplate", templates.Choice);
        writer.SetObject(fields, "keyBindingTemplate", templates.KeyBinding);
        writer.SetObject(fields, "descriptionText", description);
        writer.SetObject(fields, "restoreButton", restore);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine($"Built the settings window with {categories.Length} tabs, and wired SettingsPanelUI and SettingsStore.");
        return firstTab.SelectableObject;
    }

    // Found before the old children are parked, while it's still easy to tell apart.
    private Button FindOldLeaveButton(Transform panel)
    {
        LeaveSession leave = panel.GetComponentInChildren<LeaveSession>(true);
        return leave != null ? leave.GetComponent<Button>() : null;
    }

    private SettingsTabUI BuildTabs(RectTransform content)
    {
        GameObject column = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Tabs");
        RectTransform rect = (RectTransform)column.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = new Vector2(0f, FooterHeight + 2f);
        rect.offsetMax = new Vector2(TabColumnWidth, 0f);
        kit.Record(rect);
        VerticalLayoutGroup layout = shell.AddColumn(column, 2f, new RectOffset(3, 3, 3, 3));
        layout.childControlHeight = true;

        GameObject tab = kit.Kit(UIKitPrefabFactory.TabName, column.transform, "Tab");
        shell.SetLayout(tab, 15f);
        MoveOpenMarkToTheSide(tab.transform);

        Image icon = shell.AddImage(tab.transform, "Icon", null, Color.white, false);
        icon.preserveAspect = true;
        icon.enabled = false; // Shown once the category has an icon.
        kit.PlaceMiddleLeft(icon, 4f, 9f, 9f);

        TMP_Text label = shell.Find<TMP_Text>(tab.transform, "Label");
        if (label != null)
        {
            kit.Stretch(label, 16f, 2f, 0f, 0f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.text = "Category";
            kit.Record(label);
        }

        SettingsTabUI view = tab.AddComponent<SettingsTabUI>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "button", tab.GetComponent<Button>());
        writer.SetObject(fields, "labelText", label);
        writer.SetObject(fields, "icon", icon);
        Transform openMark = tab.transform.Find("Open Mark");
        writer.SetObject(fields, "openMark", openMark != null ? openMark.gameObject : null);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    // The kit tab marks the open tab with a line under it; stacked tabs would cover it, so it goes on the left edge.
    private void MoveOpenMarkToTheSide(Transform tab)
    {
        Transform mark = tab.Find("Open Mark");
        if (mark == null) return;
        RectTransform rect = (RectTransform)mark;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = new Vector2(1f, 3f);
        rect.offsetMax = new Vector2(3f, -3f);
        kit.Record(rect);
    }

    private (ScrollRect scroll, Transform rows) BuildPage(RectTransform content)
    {
        GameObject page = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Page");
        kit.Stretch(page.transform, TabColumnWidth + 3f, 0f, 0f, FooterHeight + 2f);

        RectTransform viewport = (RectTransform)kit.Empty("Viewport", page.transform).transform;
        kit.Stretch(viewport, 3f, 8f, 2f, 2f);
        viewport.gameObject.AddComponent<RectMask2D>();
        // Invisible, so the mouse wheel scrolls anywhere over the page.
        Image wheelTarget = viewport.gameObject.AddComponent<Image>();
        wheelTarget.color = Color.clear;

        GameObject rows = kit.Empty("Rows", viewport);
        RectTransform rowsRect = (RectTransform)rows.transform;
        rowsRect.anchorMin = new Vector2(0f, 1f);
        rowsRect.anchorMax = new Vector2(1f, 1f);
        rowsRect.pivot = new Vector2(0.5f, 1f);
        rowsRect.anchoredPosition = Vector2.zero;
        rowsRect.sizeDelta = Vector2.zero;
        shell.AddColumn(rows, 1f, new RectOffset(0, 0, 0, 4));
        ContentSizeFitter fitter = rows.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        polish.AddStagger(rows, UICascadeRole.Rows);

        ScrollRect scroll = page.AddComponent<ScrollRect>();
        scroll.content = rowsRect;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 10f;
        scroll.verticalScrollbar = BuildScrollbar(page.transform);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (scroll, rows.transform);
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
        bar.AddComponent<Image>().color = trackColor;

        GameObject area = kit.Empty("Sliding Area", bar.transform);
        kit.Stretch(area.transform, 0f, 0f, 0f, 0f);
        Image handle = shell.AddImage(area.transform, "Handle", null, Color.white, true);
        kit.Stretch(handle.transform, 0f, 0f, 0f, 0f);

        Scrollbar scrollbar = bar.AddComponent<Scrollbar>();
        scrollbar.handleRect = (RectTransform)handle.transform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        ColorBlock colors = theme.ButtonColors;
        colors.normalColor = shell.Accent * new Color(1f, 1f, 1f, 0.6f);
        scrollbar.colors = colors;
        // Controllers move between rows, not onto the scrollbar.
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    private (TMP_Text description, Button restore) BuildFooter(RectTransform content, Button oldLeave, StringBuilder report)
    {
        GameObject footer = kit.Empty("Footer", content);
        RectTransform rect = (RectTransform)footer.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = new Vector2(0f, FooterHeight);

        GameObject line = kit.Kit(UIKitPrefabFactory.DividerName, footer.transform, "Line");
        RectTransform lineRect = (RectTransform)line.transform;
        lineRect.anchorMin = new Vector2(0f, 1f);
        lineRect.anchorMax = Vector2.one;
        lineRect.pivot = new Vector2(0.5f, 1f);
        lineRect.offsetMin = new Vector2(0f, -1f);
        lineRect.offsetMax = Vector2.zero;

        // Its colour is set by SettingsPanelUI (quiet for descriptions, accent for confirmations).
        TMP_Text description = kit.Text(UIKitPrefabFactory.TextSmallName, footer.transform, "Description", "Hover a setting to read what it does.",
            UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.MidlineLeft);
        kit.ThemeText(description, UITextStyleRole.Small, UITextColorRole.Secondary, false);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(description);
        kit.Stretch(description, 2f, 2f, 2f, ButtonHeight + 2f);

        Button restore = BuildFooterButton(footer.transform, "Restore Button", "Restore Defaults", 0f, 80f);
        Button leave = BuildFooterButton(footer.transform, "Leave Button", "Leave Game", 1f, 64f);
        WireLeave(leave, oldLeave, report);
        return (description, restore);
    }

    private Button BuildFooterButton(Transform parent, string objectName, string label, float side, float width)
    {
        GameObject button = kit.Kit(UIKitPrefabFactory.ButtonName, parent, objectName);
        kit.Place(button.transform, new Vector2(side, 0f), new Vector2(side, 0f), Vector2.zero, new Vector2(width, ButtonHeight));
        shell.SetButtonLabel(button, label);
        return button.GetComponent<Button>();
    }

    // Leave Game keeps the old button's LeaveSession, so leaving works exactly as before.
    private void WireLeave(Button leave, Button oldLeave, StringBuilder report)
    {
        TMP_Text label = shell.Find<TMP_Text>(leave.transform, "Label");
        if (label != null) kit.ThemeText(label, UITextStyleRole.Body, UITextColorRole.Warning, true);

        LeaveSession session = leave.gameObject.AddComponent<LeaveSession>();
        UnityEventTools.AddPersistentListener(leave.onClick, session.LeaveButton);
        kit.Record(leave);
        report.AppendLine(oldLeave != null
            ? "Leave Game: added LeaveSession to the new button, wired like the old one."
            : "Leave Game: added LeaveSession to the new button (no old leave button was found to compare).");
    }
}
