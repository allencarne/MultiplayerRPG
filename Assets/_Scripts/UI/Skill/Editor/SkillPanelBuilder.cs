using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time. Builds the new Skill panel inside the player prefab's old "Skill Panel" object: a kit
/// window with class tabs, a Skills section and a Talents section (talents use the diamond border). The old children are moved under
/// a disabled "Legacy UI" object, not deleted. Run again after deleting the Window to rebuild it.
/// </summary>
public class SkillPanelBuilder
{
    public const string LegacyName = "Legacy UI (old, disabled)";
    public const string WindowObjectName = "Window";

    private const float PanelWidth = 272f;
    private const float PanelHeight = 194f;
    private const float ContentWidth = 264f;
    private const float SkillSectionY = 17f;
    private const float TalentSectionY = 96f;
    private const float SectionHeight = 76f;
    private const float CenterY = 38f;
    private const float LevelLabelY = 66f;
    private const float FirstColumnX = 58f;
    private const float ColumnSpacing = 36f;
    private const float OptionSpacing = 18f;
    private const float NodeSize = 16f;
    private const float EmblemSize = 32f;
    private const float EmblemLeft = 2f;
    // The diamond border spans 28 of its 32 pixels, so at 16 UI pixels its side tips are 7 from the centre.
    private const float DiamondHalfWidth = NodeSize * 14f / 32f;

    private readonly UIThemeSettings settings;
    private readonly UITheme theme;
    private readonly SerializedFieldWriter writer;
    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    // Animations SkillPanelUI plays again when another class tab opens.
    private readonly List<Object> replayStaggers = new List<Object>();
    private readonly List<Object> replayAppears = new List<Object>();

    public SkillPanelBuilder(UIThemeSettings settings, UITheme theme, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.theme = theme;
        this.writer = writer;
        kit = new UIKitElements(settings, theme, writer);
        polish = new UIPolishFactory(settings, theme, writer);
    }

    private Sprite SquareFrame => theme.GetImageStyle(UIImageRole.Slot).Sprite;

    public string FindMissingKitPrefab() => kit.FindMissingKitPrefab(UIKitPrefabFactory.WindowName,
        UIKitPrefabFactory.TextSmallName, UIKitPrefabFactory.ButtonName, UIKitPrefabFactory.DividerName);

    /// <returns>The class emblem, the panel's first selected element for controllers.</returns>
    public GameObject Build(SkillPanelUI panel, PlayerSkillLoadout loadout, PlayerStats stats, Player player, SkillNodeShape talentShape, StringBuilder report)
    {
        Button oldClose = FindComponent<Button>(panel.transform, "_CloseButton");
        DragUI oldDrag = panel.GetComponentInChildren<DragUI>(true);
        replayStaggers.Clear();
        replayAppears.Clear();
        MoveChildrenToLegacy(panel.transform, report);
        SetUpRoot(panel, report);

        RectTransform content = BuildWindow(panel, oldClose, oldDrag, report);
        Transform templates = kit.Empty("Templates (copied at runtime)", content).transform;
        templates.gameObject.SetActive(false);

        SkillTreeNodeUI nodeTemplate = BuildNode(templates, "Node Template", NodeSize, SquareFrame, true);
        ClassTabUI tabTemplate = BuildTabTemplate(templates);
        SkillTreeConnector connectorTemplate = BuildConnectorTemplate(templates);
        TMP_Text levelTemplate = BuildLevelLabelTemplate(templates);
        ColumnTemplates columnTemplates = new ColumnTemplates(nodeTemplate, connectorTemplate, levelTemplate);

        RectTransform tabRow = BuildTabRow(content);
        polish.AddStagger(tabRow.gameObject, 0.08f, 0.03f);
        AddDivider(content, 15f);
        SkillRowView skillRow = BuildSkillSection(content, columnTemplates);
        AddDivider(content, TalentSectionY - 2f);
        (TalentLineView talentLine, TMP_Text notice) = BuildTalentSection(content, columnTemplates, talentShape);

        SerializedObject fields = new SerializedObject(panel);
        writer.SetObject(fields, "loadout", loadout);
        writer.SetObject(fields, "stats", stats);
        writer.SetObject(fields, "player", player);
        writer.SetObject(fields, "tabTemplate", tabTemplate);
        writer.SetObject(fields, "tabRow", tabRow);
        writer.SetObject(fields, "skillRow", skillRow);
        writer.SetObject(fields, "talentLine", talentLine);
        writer.SetObject(fields, "noticeText", notice);
        writer.SetObjectArray(fields, "replayStaggers", replayStaggers.ToArray());
        writer.SetObjectArray(fields, "replayAppears", replayAppears.ToArray());
        fields.ApplyModifiedPropertiesWithoutUndo();
        if (player == null) report.AppendLine("WARNING: no Player found: set SkillPanelUI's Player by hand, or tooltips won't show.");
        report.AppendLine("Built the Skill panel and wired SkillPanelUI.");
        return talentLine.Emblem.gameObject;
    }

    private void MoveChildrenToLegacy(Transform panel, StringBuilder report)
    {
        Transform legacy = panel.Find(LegacyName);
        List<Transform> children = new List<Transform>();
        foreach (Transform child in panel)
        {
            if (child != legacy) children.Add(child);
        }
        if (children.Count == 0) return;

        if (legacy == null) legacy = kit.Empty(LegacyName, panel).transform;
        foreach (Transform child in children) child.SetParent(legacy, true);
        legacy.gameObject.SetActive(false);
        report.AppendLine($"Moved {children.Count} old children under '{LegacyName}'.");
    }

    // The entrance lives on the Window, like the Inventory panel: UIZoom owns the root's scale, and an
    // entrance that scaled the root would undo the player's zoom.
    private void SetUpRoot(SkillPanelUI panel, StringBuilder report)
    {
        RectTransform rect = (RectTransform)panel.transform;
        rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        UIBounceAnimation bounce = panel.GetComponent<UIBounceAnimation>();
        if (bounce != null)
        {
            Object.DestroyImmediate(bounce, true);
            report.AppendLine("Removed UIBounceAnimation; the Window plays a UIAppear instead, like the other panels.");
        }
        RemoveRootAppear(panel.gameObject, report);

        UIZoom zoom = panel.GetComponent<UIZoom>();
        if (zoom != null)
        {
            SerializedObject zoomFields = new SerializedObject(zoom);
            writer.SetObject(zoomFields, "uiPanel", rect);
            zoomFields.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private void RemoveRootAppear(GameObject root, StringBuilder report)
    {
        if (!root.TryGetComponent(out UIAppear appear)) return;
        Object.DestroyImmediate(appear, true);
        if (root.TryGetComponent(out CanvasGroup group)) Object.DestroyImmediate(group, true);
        report.AppendLine("Moved the entrance animation from the panel root to its Window.");
    }

    private RectTransform BuildWindow(SkillPanelUI panel, Button oldClose, DragUI oldDrag, StringBuilder report)
    {
        GameObject window = kit.Kit(UIKitPrefabFactory.WindowName, panel.transform, WindowObjectName);
        kit.Stretch(window.transform, 0f, 0f, 0f, 0f);
        polish.AddAppear(window, new UIAppearSettings { FromOffset = new Vector2(0f, -6f), FromScale = 0.94f });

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

    private SkillRowView BuildSkillSection(RectTransform content, ColumnTemplates templates)
    {
        GameObject section = kit.Empty("Skills", content);
        kit.PlaceTopLeft(section.transform, 0f, SkillSectionY, ContentWidth, SectionHeight);
        AddSectionHeader(section.transform, "Skills");
        SkillTreeColumnLine line = AddColumnLine(section, templates, NodeSize * 0.5f, 0.14f);

        int slotCount = System.Enum.GetValues(typeof(ActiveSkillData.SkillType)).Length;
        Object[] labels = new Object[slotCount];
        for (int slot = 0; slot < slotCount; slot++)
        {
            TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, section.transform, $"Slot Label {(ActiveSkillData.SkillType)slot}",
                ((ActiveSkillData.SkillType)slot).ToString(), UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Center);
            kit.PlaceTopLeft(label, FirstColumnX + slot * ColumnSpacing - 17f, 1f, 34f, 9f);
            labels[slot] = label;
        }

        SkillRowView view = section.AddComponent<SkillRowView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "line", line);
        writer.SetObjectArray(fields, "slotLabels", labels);
        writer.SetFloat(fields, "firstColumnX", FirstColumnX);
        writer.SetFloat(fields, "columnSpacing", ColumnSpacing);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return view;
    }

    private (TalentLineView view, TMP_Text notice) BuildTalentSection(RectTransform content, ColumnTemplates templates, SkillNodeShape talentShape)
    {
        GameObject section = kit.Empty("Talents", content);
        kit.PlaceTopLeft(section.transform, 0f, TalentSectionY, ContentWidth, SectionHeight);
        AddSectionHeader(section.transform, "Talents");
        SkillTreeColumnLine line = AddColumnLine(section, templates, DiamondHalfWidth, 0.24f);

        SkillTreeNodeUI emblem = BuildNode(section.transform, "Class Emblem", EmblemSize, SquareFrame, false);
        kit.PlaceTopLeft(emblem.transform, EmblemLeft, CenterY - EmblemSize * 0.5f, EmblemSize, EmblemSize);
        replayAppears.Add(polish.AddAppear(emblem.gameObject, new UIAppearSettings { Delay = 0.18f, Fade = false, FromScale = 0.4f }));

        TMP_Text endCap = kit.Text(UIKitPrefabFactory.TextSmallName, section.transform, "Next Class", "Choose a class\nat level 10",
            UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(endCap, 110f, CenterY - 9f, 90f, 18f);

        // Shares the header line with "Talents", which leaves the rest of that line free.
        TMP_Text notice = kit.Text(UIKitPrefabFactory.TextSmallName, section.transform, "Notice", string.Empty,
            UITextStyleRole.Small, UITextColorRole.Warning, TextAlignmentOptions.Right);
        kit.PlaceTopRight(notice, 4f, 1f, 200f, 9f);
        notice.gameObject.SetActive(false);

        TalentLineView view = section.AddComponent<TalentLineView>();
        SerializedObject fields = new SerializedObject(view);
        writer.SetObject(fields, "emblem", emblem);
        writer.SetObject(fields, "line", line);
        writer.SetObject(fields, "endCapText", endCap);
        SerializedProperty shape = fields.FindProperty("talentShape");
        shape.FindPropertyRelative("frame").objectReferenceValue = talentShape.Frame;
        shape.FindPropertyRelative("glow").objectReferenceValue = talentShape.Glow;
        shape.FindPropertyRelative("outline").objectReferenceValue = talentShape.Outline;
        writer.SetFloat(fields, "emblemX", EmblemLeft + EmblemSize * 0.5f);
        writer.SetFloat(fields, "emblemHalfWidth", EmblemSize * 0.5f);
        writer.SetFloat(fields, "firstColumnX", FirstColumnX);
        writer.SetFloat(fields, "lastColumnX", FirstColumnX + 5f * ColumnSpacing);
        writer.SetFloat(fields, "maxColumnSpacing", ColumnSpacing);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return (view, notice);
    }

    private void AddSectionHeader(Transform section, string title)
    {
        TMP_Text header = kit.Text(UIKitPrefabFactory.TextSmallName, section, "Header", title,
            UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(header, 4f, 1f, 40f, 9f);
    }

    // Lines sit under nodes, so the "Lines" area comes first. Nodes and their level labels pop in left
    // to right (they're created column by column); the lines fade in behind them.
    private SkillTreeColumnLine AddColumnLine(GameObject section, ColumnTemplates templates, float nodeHalfWidth, float popDelay)
    {
        GameObject lines = kit.Empty("Lines", section.transform);
        kit.Stretch(lines.transform, 0f, 0f, 0f, 0f);
        replayAppears.Add(polish.AddAppear(lines, new UIAppearSettings { Delay = popDelay + 0.05f, Duration = 0.35f }));
        GameObject nodes = kit.Empty("Nodes", section.transform);
        kit.Stretch(nodes.transform, 0f, 0f, 0f, 0f);
        replayStaggers.Add(polish.AddStagger(nodes, popDelay, 0.015f));

        SkillTreeColumnLine line = section.AddComponent<SkillTreeColumnLine>();
        SerializedObject fields = new SerializedObject(line);
        writer.SetObject(fields, "nodeTemplate", templates.Node);
        writer.SetObject(fields, "nodeArea", nodes.transform);
        writer.SetObject(fields, "connectorTemplate", templates.Connector);
        writer.SetObject(fields, "connectorArea", lines.transform);
        writer.SetObject(fields, "levelLabelTemplate", templates.LevelLabel);
        writer.SetFloat(fields, "centerY", CenterY);
        writer.SetFloat(fields, "optionSpacing", OptionSpacing);
        writer.SetFloat(fields, "nodeHalfWidth", nodeHalfWidth);
        writer.SetFloat(fields, "levelLabelY", LevelLabelY);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return line;
    }

    private TMP_Text BuildLevelLabelTemplate(Transform parent)
    {
        TMP_Text label = kit.Text(UIKitPrefabFactory.TextSmallName, parent, "Level Label Template", "Lv 1",
            UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Top);
        kit.Place(label, new Vector2(0f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(30f, 9f));
        return label;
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
        Image icon = AddImage(root.transform, "Icon", null, size >= EmblemSize ? 4f : 2f, false);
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

        // Scale, not size: the rows move nodes after they're created, and size mode would snap
        // a selected node back to where it first appeared.
        UISelectionFeedback feedback = polish.AddSelectionFeedback(root, new UISelectionFeedbackSettings
        {
            GrowStyle = UIGrowStyle.Scale,
            GrowPixels = new Vector2(2f, 2f),
            LiftPixels = 0f,
            PressPixels = 1f,
            FrameOutset = 1f,
        });
        SerializedObject nodeFields = new SerializedObject(node);
        writer.SetObject(nodeFields, "selectionFrame", new SerializedObject(feedback).FindProperty("selectionFrame").objectReferenceValue);
        nodeFields.ApplyModifiedPropertiesWithoutUndo();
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

    private readonly struct ColumnTemplates
    {
        public ColumnTemplates(SkillTreeNodeUI node, SkillTreeConnector connector, TMP_Text levelLabel)
        {
            Node = node;
            Connector = connector;
            LevelLabel = levelLabel;
        }

        public SkillTreeNodeUI Node { get; }
        public SkillTreeConnector Connector { get; }
        public TMP_Text LevelLabel { get; }
    }
}
