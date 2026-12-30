using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the new Skill panel inside the player prefab's old "Skill Panel" object: a kit
/// window with class tabs, the skill row, the talent line and an info strip. The old children are
/// moved under a disabled "Legacy UI" object, not deleted.
/// </summary>
public class SkillPanelBuilder
{
    public const string LegacyName = "Legacy UI (old, disabled)";
    public const string WindowObjectName = "Window";

    private const float PanelWidth = 272f;
    private const float PanelHeight = 216f;
    private const float ContentWidth = 264f;
    private const float SkillRowY = 17f;
    private const float TalentLineY = 88f;
    private const float InfoY = 160f;
    private const float FirstColumnX = 58f;
    private const float ColumnSpacing = 36f;
    private const float NodeSize = 16f;
    private const float EmblemSize = 32f;

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;

    public SkillPanelBuilder(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        kit = new UIKitElements(settings, theme, writer);
        polish = new UIPolishFactory(settings, theme, writer);
    }

    public string FindMissingKitPrefab() => kit.FindMissingKitPrefab(UIKitPrefabFactory.WindowName, UIKitPrefabFactory.TextName,
        UIKitPrefabFactory.TextSmallName, UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.PanelInsetName, UIKitPrefabFactory.DividerName);

    /// <returns>The class emblem, the panel's first selected element for controllers.</returns>
    public GameObject Build(SkillPanelUI panel, PlayerSkillLoadout loadout, PlayerStats stats, Sprite hexSprite, Sprite emblemSprite, StringBuilder report)
    {
        Button oldClose = FindComponent<Button>(panel.transform, "_CloseButton");
        DragUI oldDrag = panel.GetComponentInChildren<DragUI>(true);
        MoveChildrenToLegacy(panel.transform, report);
        SetUpRoot(panel, report);

        RectTransform content = BuildWindow(panel, oldClose, oldDrag, report);
        Transform templates = kit.Empty("Templates (copied at runtime)", content).transform;
        templates.gameObject.SetActive(false);

        SkillTreeNodeUI nodeTemplate = BuildNode(templates, "Node Template", NodeSize, theme.GetImageStyle(UIImageRole.Slot).Sprite, true);
        ClassTabUI tabTemplate = BuildTabTemplate(templates);
        SkillTreeConnector connectorTemplate = BuildConnectorTemplate(templates);

        RectTransform tabRow = BuildTabRow(content);
        AddDivider(content, 15f);
        SkillRowView skillRow = BuildSkillRow(content, nodeTemplate);
        AddDivider(content, TalentLineY - 3f);
        TalentLineView talentLine = BuildTalentLine(content, nodeTemplate, connectorTemplate, hexSprite, emblemSprite);
        AddDivider(content, InfoY - 2f);
        (TMP_Text title, TMP_Text status, TMP_Text description) = BuildInfoStrip(content);

        SerializedObject fields = new SerializedObject(panel);
        writer.SetObject(fields, "loadout", loadout);
        writer.SetObject(fields, "stats", stats);
        writer.SetObject(fields, "tabTemplate", tabTemplate);
        writer.SetObject(fields, "tabRow", tabRow);
        writer.SetObject(fields, "skillRow", skillRow);
        writer.SetObject(fields, "talentLine", talentLine);
        writer.SetObject(fields, "infoTitle", title);
        writer.SetObject(fields, "infoStatus", status);
        writer.SetObject(fields, "infoDescription", description);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.AppendLine("Built the new Skill panel and wired SkillPanelUI.");
        return talentLine.Emblem.gameObject;
    }

    private void MoveChildrenToLegacy(Transform panel, StringBuilder report)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in panel) children.Add(child);

        Transform legacy = kit.Empty(LegacyName, panel).transform;
        foreach (Transform child in children) child.SetParent(legacy, true);
        legacy.gameObject.SetActive(false);
        report.AppendLine($"Moved {children.Count} old children under '{LegacyName}'.");
    }

    // UIAppear fades and slides only, so it doesn't fight UIZoom's scale the way the bounce did.
    private void SetUpRoot(SkillPanelUI panel, StringBuilder report)
    {
        RectTransform rect = (RectTransform)panel.transform;
        rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        UIBounceAnimation bounce = panel.GetComponent<UIBounceAnimation>();
        if (bounce != null)
        {
            Object.DestroyImmediate(bounce, true);
            report.AppendLine("Replaced UIBounceAnimation with UIAppear, like the other panels.");
        }
        polish.AddAppear(panel.gameObject, new UIAppearSettings { FromOffset = new Vector2(0f, -6f) });

        UIZoom zoom = panel.GetComponent<UIZoom>();
        if (zoom != null)
        {
            SerializedObject zoomFields = new SerializedObject(zoom);
            writer.SetObject(zoomFields, "uiPanel", rect);
            zoomFields.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private RectTransform BuildWindow(SkillPanelUI panel, Button oldClose, DragUI oldDrag, StringBuilder report)
    {
        GameObject window = kit.Kit(UIKitPrefabFactory.WindowName, panel.transform, WindowObjectName);
        kit.Stretch(window.transform, 0f, 0f, 0f, 0f);

        TMP_Text title = FindComponent<TMP_Text>(window.transform, "Title");
        if (title != null)
        {
            title.text = "Skills";
            kit.Record(title);
        }

        CopyCloseClick(oldClose, FindComponent<Button>(window.transform, "CloseButton"), report);
        AddDrag(panel, FindComponent<RectTransform>(window.transform, "HeaderBar"), oldDrag, report);
        return FindComponent<RectTransform>(window.transform, "Content");
    }

    private void CopyCloseClick(Button oldClose, Button newClose, StringBuilder report)
    {
        if (oldClose == null || newClose == null)
        {
            report.AppendLine("WARNING: couldn't copy the close button's click: wire the new CloseButton by hand.");
            return;
        }
        SerializedObject from = new SerializedObject(oldClose);
        SerializedObject to = new SerializedObject(newClose);
        to.CopyFromSerializedProperty(from.FindProperty("m_OnClick"));
        to.ApplyModifiedPropertiesWithoutUndo();
        kit.Record(newClose);
        report.AppendLine("Copied the old close button's click to the new one.");
    }

    private void AddDrag(SkillPanelUI panel, RectTransform headerBar, DragUI oldDrag, StringBuilder report)
    {
        if (headerBar == null) return;
        DragUI drag = headerBar.gameObject.AddComponent<DragUI>();
        SerializedObject fields = new SerializedObject(drag);
        writer.SetObject(fields, "rect", panel.transform);
        if (oldDrag != null) writer.SetObject(fields, "canvas", new SerializedObject(oldDrag).FindProperty("canvas").objectReferenceValue);
        fields.ApplyModifiedPropertiesWithoutUndo();
        if (oldDrag == null) report.AppendLine("WARNING: no old DragUI found: set the canvas on the HeaderBar's DragUI by hand.");
    }

    private RectTransform BuildTabRow(RectTransform content)
    {
        GameObject row = kit.Empty("Class Tabs", content);
        kit.PlaceTopLeft(row.transform, 0f, 0f, ContentWidth, 14f);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 2f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        return (RectTransform)row.transform;
    }

    private ClassTabUI BuildTabTemplate(Transform parent)
    {
        GameObject tab = kit.Kit(UIKitPrefabFactory.ButtonName, parent, "Tab Template");
        kit.PlaceTopLeft(tab.transform, 0f, 0f, 50f, 14f);
        TMP_Text label = FindComponent<TMP_Text>(tab.transform, "Label");
        if (label != null)
        {
            label.text = "Class";
            kit.ThemeText(label, UITextStyleRole.Small, UITextColorRole.Primary, false);
        }

        GameObject marker = kit.Empty("Viewed Marker", tab.transform);
        kit.Place(marker.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(30f, 1f));
        Image markerImage = marker.AddComponent<Image>();
        markerImage.color = theme.GetTextColor(UITextColorRole.Accent);
        markerImage.raycastTarget = false;
        marker.SetActive(false);

        ClassTabUI tabUI = tab.AddComponent<ClassTabUI>();
        SerializedObject fields = new SerializedObject(tabUI);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "button", tab.GetComponent<Button>());
        writer.SetObject(fields, "label", label);
        writer.SetObject(fields, "viewedMarker", marker);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return tabUI;
    }

    private SkillRowView BuildSkillRow(RectTransform content, SkillTreeNodeUI nodeTemplate)
    {
        GameObject row = kit.Empty("Skill Row", content);
        kit.PlaceTopLeft(row.transform, 0f, SkillRowY, ContentWidth, 66f);
        TMP_Text rowLabel = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, "Row Label", "Skills", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(rowLabel, 4f, 32f, 36f, 9f);

        int slotCount = System.Enum.GetValues(typeof(ActiveSkillData.SkillType)).Length;
        Object[] labels = new Object[slotCount];
        for (int slot = 0; slot < slotCount; slot++)
        {
            TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, row.transform, $"Slot Label {(ActiveSkillData.SkillType)slot}",
                ((ActiveSkillData.SkillType)slot).ToString(), UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Center);
            kit.PlaceTopLeft(label, FirstColumnX + slot * ColumnSpacing - 17f, 0f, 34f, 9f);
            labels[slot] = label;
        }

        SkillRowView view = row.AddComponent<SkillRowView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "nodeTemplate", nodeTemplate);
        writer.SetObject(fields, "nodeArea", row.transform);
        writer.SetObjectArray(fields, "slotLabels", labels);
        writer.SetFloat(fields, "firstColumnX", FirstColumnX);
        writer.SetFloat(fields, "columnSpacing", ColumnSpacing);
        writer.SetFloat(fields, "firstRowY", 19f);
        writer.SetFloat(fields, "rowSpacing", 18f);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private TalentLineView BuildTalentLine(RectTransform content, SkillTreeNodeUI nodeTemplate, SkillTreeConnector connectorTemplate, Sprite hexSprite, Sprite emblemSprite)
    {
        GameObject line = kit.Empty("Talent Line", content);
        kit.PlaceTopLeft(line.transform, 0f, TalentLineY, ContentWidth, 68f);

        GameObject connectorArea = kit.Empty("Lines", line.transform);
        kit.Stretch(connectorArea.transform, 0f, 0f, 0f, 0f);
        GameObject nodeArea = kit.Empty("Talents", line.transform);
        kit.Stretch(nodeArea.transform, 0f, 0f, 0f, 0f);

        SkillTreeNodeUI emblem = BuildNode(line.transform, "Class Emblem", EmblemSize, emblemSprite, false);
        kit.PlaceTopLeft(emblem.transform, 2f, 17f, EmblemSize, EmblemSize);

        TMP_Text endCap = kit.Text(UIKitPrefabFactory.TextSmallName, line.transform, "Next Class", "Choose a class\nat level 10",
            UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(endCap, 110f, 25f, 90f, 18f);

        TalentLineView view = line.AddComponent<TalentLineView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "emblem", emblem);
        writer.SetObject(fields, "nodeTemplate", nodeTemplate);
        writer.SetObject(fields, "nodeArea", nodeArea.transform);
        writer.SetObject(fields, "connectorTemplate", connectorTemplate);
        writer.SetObject(fields, "connectorArea", connectorArea.transform);
        writer.SetObject(fields, "endCapText", endCap);
        writer.SetObject(fields, "singleFrame", hexSprite);
        writer.SetObject(fields, "choiceFrame", theme.GetImageStyle(UIImageRole.Slot).Sprite);
        writer.SetFloat(fields, "emblemX", 2f + EmblemSize * 0.5f);
        writer.SetFloat(fields, "emblemHalfWidth", EmblemSize * 0.5f);
        writer.SetFloat(fields, "centerY", 33f);
        writer.SetFloat(fields, "firstColumnX", FirstColumnX);
        writer.SetFloat(fields, "lastColumnX", FirstColumnX + 5f * ColumnSpacing);
        writer.SetFloat(fields, "maxColumnSpacing", ColumnSpacing);
        writer.SetFloat(fields, "optionSpacing", 18f);
        writer.SetFloat(fields, "nodeHalfWidth", NodeSize * 0.5f);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private (TMP_Text title, TMP_Text status, TMP_Text description) BuildInfoStrip(RectTransform content)
    {
        GameObject strip = kit.Kit(UIKitPrefabFactory.PanelInsetName, content, "Info");
        kit.PlaceTopLeft(strip.transform, 0f, InfoY, ContentWidth, 34f);

        TMP_Text title = kit.Text(UIKitPrefabFactory.TextName, strip.transform, "Name", "Skills", UITextStyleRole.Body, UITextColorRole.Accent, TextAlignmentOptions.TopLeft);
        kit.PlaceTopLeft(title, 4f, 2f, 150f, 11f);
        TMP_Text status = kit.Text(UIKitPrefabFactory.TextSmallName, strip.transform, "Status", string.Empty, UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopRight);
        kit.PlaceTopRight(status, 4f, 3f, 120f, 9f);

        TMP_Text description = kit.Text(UIKitPrefabFactory.TextSmallName, strip.transform, "Description", string.Empty, UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        kit.PlaceTopLeft(description, 4f, 14f, ContentWidth - 8f, 18f);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Ellipsis;
        kit.Record(description);
        return (title, status, description);
    }

    private SkillTreeNodeUI BuildNode(Transform parent, string objectName, float size, Sprite frameSprite, bool hasLevelText)
    {
        GameObject root = kit.Empty(objectName, parent);
        kit.Place(root.transform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));

        Image glow = AddImage(root.transform, "Glow", frameSprite, -2f, false);
        glow.color = theme.GetTextColor(UITextColorRole.Accent);
        AddPulse(glow);
        glow.gameObject.SetActive(false);

        Image frame = AddImage(root.transform, "Frame", frameSprite, 0f, true);
        Image icon = AddImage(root.transform, "Icon", null, size >= EmblemSize ? 5f : 2f, false);
        icon.preserveAspect = true;
        icon.enabled = false;

        TMP_Text level = null;
        if (hasLevelText)
        {
            level = kit.Text(UIKitPrefabFactory.TextSmallName, root.transform, "Level", "1", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.Center);
            kit.Stretch(level, 0f, 0f, 0f, 0f);
        }

        Button button = root.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = frame;

        SkillTreeNodeUI node = root.AddComponent<SkillTreeNodeUI>();
        SerializedObject fields = new SerializedObject(node);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "button", button);
        writer.SetObject(fields, "frame", frame);
        writer.SetObject(fields, "icon", icon);
        writer.SetObject(fields, "glow", glow);
        writer.SetObject(fields, "levelText", level);
        fields.ApplyModifiedPropertiesWithoutUndo();

        // Scale, not size: the views move nodes after they're created, and size mode would snap
        // a selected node back to where it first appeared.
        polish.AddSelectionFeedback(root, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Scale,
            GrowPixels = new Vector2(2f, 2f),
            LiftPixels = 0f,
            PressPixels = 1f,
            FrameOutset = 1f,
        });
        return node;
    }

    private Image AddImage(Transform parent, string objectName, Sprite sprite, float inset, bool blocksClicks)
    {
        GameObject child = kit.Empty(objectName, parent);
        kit.Stretch(child.transform, inset, inset, inset, inset);
        Image image = child.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = blocksClicks;
        return image;
    }

    private void AddPulse(Image glow)
    {
        UIPulse pulse = glow.gameObject.AddComponent<UIPulse>();
        SerializedObject fields = new SerializedObject(pulse);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObject(fields, "target", glow);
        writer.SetEnum(fields, "colorRole", (int)UITextColorRole.Accent);
        writer.SetFloat(fields, "speed", 4f);
        writer.SetFloat(fields, "minAlpha", 0.15f);
        writer.SetFloat(fields, "maxAlpha", 0.7f);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    private SkillTreeConnector BuildConnectorTemplate(Transform parent)
    {
        GameObject connector = kit.Empty("Line Template", parent);
        kit.Stretch(connector.transform, 0f, 0f, 0f, 0f);

        Object[] segments = new Object[3];
        for (int i = 0; i < segments.Length; i++)
        {
            GameObject segment = kit.Empty($"Segment {i}", connector.transform);
            Image image = segment.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = theme.GetTextColor(UITextColorRole.Disabled);
            segments[i] = image;
        }

        SkillTreeConnector line = connector.AddComponent<SkillTreeConnector>();
        SerializedObject fields = new SerializedObject(line);
        writer.SetObject(fields, "themeSettings", settings);
        writer.SetObjectArray(fields, "segments", segments);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return line;
    }

    private void AddDivider(RectTransform content, float y)
    {
        GameObject divider = kit.Kit(UIKitPrefabFactory.DividerName, content, "Divider");
        float height = Mathf.Max(1f, ((RectTransform)divider.transform).sizeDelta.y);
        kit.PlaceTopLeft(divider.transform, 4f, y, ContentWidth - 8f, height);
    }

    private T FindComponent<T>(Transform root, string objectName) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            if (component.name == objectName) return component;
        }
        return null;
    }
}
