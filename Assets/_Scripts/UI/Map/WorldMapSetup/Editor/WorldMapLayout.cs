using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the world map panel from kit pieces and wires it up. Sizes are in UI pixels on the
/// 640x360 canvas. Every value here can be changed on the prefab afterwards; this only runs once.
/// </summary>
public class WorldMapLayout
{
    private const string PanelKit = "Prefab_UI_Kit_Panel";
    private const string ButtonKit = "Prefab_UI_Kit_Button";
    private const string BodyKit = "Prefab_UI_Kit_Text";
    private const string SmallKit = "Prefab_UI_Kit_Text_Small";
    private const string HeaderKit = "Prefab_UI_Kit_Text_Header";
    private const float CardWidth = 150f;
    private const float RowHeight = 14f;
    private const float FirstRowY = 42f;

    private readonly Color backdropColor = new Color(0.05f, 0.07f, 0.09f, 0.94f);
    private readonly Color plateColor = new Color(0.08f, 0.06f, 0.05f, 0.62f);
    private readonly Color barBackColor = new Color(0f, 0f, 0f, 0.45f);
    private readonly Vector2 middle = new Vector2(0.5f, 0.5f);

    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly UIThemeSettings settings;

    public WorldMapLayout(UIThemeSettings settings, UIKitElements kit, UIPolishFactory polish, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.kit = kit;
        this.polish = polish;
        this.writer = writer;
    }

    public string[] KitPrefabs => new[] { PanelKit, ButtonKit, BodyKit, SmallKit, HeaderKit };
    public GameObject Root { get; private set; }
    public GameObject FirstSelected { get; private set; }

    public void Build(Transform parent, int siblingIndex, WorldMapLinks links)
    {
        Root = kit.Empty("World Map", parent);
        kit.Stretch(Root.transform, 0f, 0f, 0f, 0f);
        Root.transform.SetSiblingIndex(siblingIndex);
        polish.AddAppear(Root, UIEntranceRole.Fade);
        WorldMapPanel panel = Root.AddComponent<WorldMapPanel>();

        MapViewport viewport = BuildViewport(out GameObject frame, out RectTransform content, out RawImage picture);
        MapMarkerLayer markers = AddMarkerLayer(content);
        MapPlayerMarker playerMarker = BuildPlayerMarker(content, links);
        MapCompletionCard card = BuildCompletionCard(links);
        GameObject controls = BuildControls(out Button zoomIn, out Button zoomOut, out Button center, out TMP_Text hint);
        Button close = MakeButton(Root.transform, "Close Button", "Close");
        kit.PlaceTopRight(close, 8f, 8f, 50f, 18f);
        GameObject noMap = BuildNoMapMessage();
        MapTooltip tooltip = BuildTooltip(); // Last of the visible parts, so it draws over everything.
        BuildTemplates(out MapMarkerIcon iconTemplate, out MapMarkerIcon nameTemplate);

        Wire(viewport, ("content", content), ("picture", picture));
        Wire(markers, ("viewport", viewport), ("icons", links.Icons), ("tooltip", tooltip),
            ("iconTemplate", iconTemplate), ("nameTemplate", nameTemplate));
        Wire(panel, ("playerUI", links.PlayerUI), ("player", links.Player), ("viewport", viewport), ("markers", markers),
            ("playerMarker", playerMarker), ("completionCard", card), ("noMapMessage", noMap), ("closeButton", close),
            ("zoomInButton", zoomIn), ("zoomOutButton", zoomOut), ("centerButton", center), ("controlsHint", hint));
        SerializedObject panelFields = new SerializedObject(panel);
        writer.SetObjectArray(panelFields, "mapOnlyParts", new Object[] { frame, card.gameObject, controls });
        panelFields.ApplyModifiedPropertiesWithoutUndo();
        FirstSelected = zoomIn != null ? zoomIn.gameObject : null;
    }

    // The backdrop takes every drag and scroll; the frame inside it carries the map's grow-in.
    private MapViewport BuildViewport(out GameObject frame, out RectTransform content, out RawImage picture)
    {
        GameObject backdrop = kit.Empty("Backdrop", Root.transform);
        kit.Stretch(backdrop.transform, 0f, 0f, 0f, 0f);
        Image backdropImage = backdrop.AddComponent<Image>();
        backdropImage.color = backdropColor;
        backdropImage.raycastTarget = true;
        MapViewport viewport = backdrop.AddComponent<MapViewport>();

        frame = kit.Empty("Map Frame", backdrop.transform);
        kit.Stretch(frame.transform, 0f, 0f, 0f, 0f);
        polish.AddAppear(frame, UIEntranceRole.Window);

        GameObject contentObject = kit.Empty("Map Content", frame.transform);
        content = kit.Place(contentObject.transform, middle, middle, Vector2.zero, new Vector2(200f, 120f));
        GameObject pictureObject = kit.Empty("Picture", contentObject.transform);
        kit.Stretch(pictureObject.transform, 0f, 0f, 0f, 0f);
        picture = pictureObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        return viewport;
    }

    private MapMarkerLayer AddMarkerLayer(RectTransform content)
    {
        GameObject layer = kit.Empty("Markers", content);
        kit.Stretch(layer.transform, 0f, 0f, 0f, 0f);
        return layer.AddComponent<MapMarkerLayer>();
    }

    private MapPlayerMarker BuildPlayerMarker(RectTransform content, WorldMapLinks links)
    {
        GameObject marker = kit.Empty("Player Marker", content);
        kit.Place(marker.transform, middle, middle, Vector2.zero, new Vector2(12f, 12f));
        MapPlayerMarker follower = marker.AddComponent<MapPlayerMarker>();
        GameObject visual = kit.Empty("Visual", marker.transform);
        kit.Stretch(visual.transform, 0f, 0f, 0f, 0f);

        Image ring = AddImage(kit.Empty("Ring", visual.transform), links.Ring, false);
        kit.Place(ring, middle, middle, Vector2.zero, new Vector2(24f, 24f));
        UIPulse pulse = ring.gameObject.AddComponent<UIPulse>();
        writer.AssignThemeSettings(pulse, settings);
        SerializedObject pulseFields = new SerializedObject(pulse);
        writer.SetObject(pulseFields, "target", ring);
        writer.SetFloat(pulseFields, "speed", 4f);
        writer.SetFloat(pulseFields, "minAlpha", 0.1f);
        writer.SetFloat(pulseFields, "maxAlpha", 0.85f);
        pulseFields.ApplyModifiedPropertiesWithoutUndo();

        Image icon = AddImage(kit.Empty("Icon", visual.transform), links.Icons.PlayerIcon, false);
        kit.Stretch(icon, 0f, 0f, 0f, 0f);
        Wire(follower, ("visual", visual));
        return follower;
    }

    private MapCompletionCard BuildCompletionCard(WorldMapLinks links)
    {
        int rowCount = CountCompletionRows(links.Icons);
        GameObject card = kit.Kit(PanelKit, Root.transform, "Completion Card");
        kit.PlaceTopLeft(card.transform, 8f, 8f, CardWidth, FirstRowY + rowCount * RowHeight + 4f);
        polish.AddAppear(card, UIEntranceRole.Page, UISlideFrom.Left, 0.1f);
        MapCompletionCard completion = card.AddComponent<MapCompletionCard>();

        TMP_Text area = kit.Text(HeaderKit, card.transform, "Area Name", "Area", UITextStyleRole.Header, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        kit.PlaceTopLeft(area, 8f, 6f, 100f, 14f);
        TMP_Text percent = kit.Text(HeaderKit, card.transform, "Percent", "0%", UITextStyleRole.Number, UITextColorRole.Accent, TextAlignmentOptions.TopRight);
        kit.PlaceTopRight(percent, 8f, 6f, 40f, 14f);
        TMP_Text level = kit.Text(SmallKit, card.transform, "Level", "Level 1-5", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopLeft);
        kit.PlaceTopLeft(level, 8f, 20f, CardWidth - 16f, 10f);
        RectTransform fill = BuildBar(card.transform);

        MapCompletionRowUI[] rows = new MapCompletionRowUI[rowCount];
        for (int i = 0; i < rowCount; i++) rows[i] = BuildRow(card.transform, i);

        Wire(completion, ("areaName", area), ("levelRange", level), ("percent", percent), ("barFill", fill),
            ("playerQuest", links.PlayerQuest), ("questList", links.QuestList), ("questIcon", links.QuestIcon));
        SerializedObject fields = new SerializedObject(completion);
        writer.SetObjectArray(fields, "rows", rows);
        fields.ApplyModifiedPropertiesWithoutUndo();
        return completion;
    }

    // One row per counted marker kind (statues, chests), plus one for quests.
    private int CountCompletionRows(MapIconSet icons)
    {
        int count = 1;
        foreach (MapIconEntry entry in icons.Entries) if (entry.CountsToCompletion) count++;
        return count;
    }

    private RectTransform BuildBar(Transform card)
    {
        Image back = AddImage(kit.Empty("Bar", card), null, false);
        back.color = barBackColor;
        kit.PlaceTopLeft(back, 8f, 32f, CardWidth - 16f, 5f);
        Image fill = AddImage(kit.Empty("Fill", back.transform), null, false);
        fill.color = kit.Theme.GetTextColor(UITextColorRole.Accent);
        RectTransform rect = kit.Stretch(fill, 0f, 0f, 0f, 0f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        return rect;
    }

    private MapCompletionRowUI BuildRow(Transform card, int index)
    {
        GameObject row = kit.Empty($"Row {index + 1}", card);
        kit.PlaceTopLeft(row.transform, 8f, FirstRowY + index * RowHeight, CardWidth - 16f, 12f);
        MapCompletionRowUI rowUI = row.AddComponent<MapCompletionRowUI>();
        Image icon = AddImage(kit.Empty("Icon", row.transform), null, false);
        icon.preserveAspect = true;
        kit.PlaceTopLeft(icon, 0f, 0f, 12f, 12f);
        TMP_Text label = kit.Text(BodyKit, row.transform, "Label", "Statues", UITextStyleRole.Body, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceTopLeft(label, 16f, 0f, 80f, 12f);
        TMP_Text count = kit.Text(BodyKit, row.transform, "Count", "0/0", UITextStyleRole.Number, UITextColorRole.Primary, TextAlignmentOptions.Right);
        kit.PlaceTopRight(count, 0f, 0f, 40f, 12f);
        Wire(rowUI, ("icon", icon), ("label", label), ("count", count));
        return rowUI;
    }

    private GameObject BuildControls(out Button zoomIn, out Button zoomOut, out Button center, out TMP_Text hint)
    {
        GameObject controls = kit.Kit(PanelKit, Root.transform, "Controls");
        kit.Place(controls.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 8f), new Vector2(220f, 26f));
        polish.AddAppear(controls, UIEntranceRole.Page, UISlideFrom.Right, 0.15f);
        hint = kit.Text(SmallKit, controls.transform, "Hint", "Drag to move    Scroll to zoom", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.Left);
        kit.PlaceMiddleLeft(hint, 8f, 110f, 12f);
        center = MakeButton(controls.transform, "Center Button", "Me");
        kit.PlaceMiddleRight(center, 56f, 34f, 18f);
        zoomOut = MakeButton(controls.transform, "Zoom Out Button", "-");
        kit.PlaceMiddleRight(zoomOut, 30f, 22f, 18f);
        zoomIn = MakeButton(controls.transform, "Zoom In Button", "+");
        kit.PlaceMiddleRight(zoomIn, 4f, 22f, 18f);
        return controls;
    }

    private GameObject BuildNoMapMessage()
    {
        TMP_Text message = kit.Text(HeaderKit, Root.transform, "No Map Message", "This area has no map yet.", UITextStyleRole.Header, UITextColorRole.Secondary, TextAlignmentOptions.Center);
        kit.Place(message, middle, middle, Vector2.zero, new Vector2(300f, 20f));
        message.gameObject.SetActive(false);
        return message.gameObject;
    }

    // On top of everything and never in the way of the pointer, so hovering doesn't flicker.
    private MapTooltip BuildTooltip()
    {
        GameObject layer = kit.Empty("Tooltip Layer", Root.transform);
        kit.Stretch(layer.transform, 0f, 0f, 0f, 0f);
        CanvasGroup group = layer.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        MapTooltip tooltip = layer.AddComponent<MapTooltip>();
        writer.AssignThemeSettings(tooltip, settings);

        GameObject card = kit.Kit(PanelKit, layer.transform, "Card");
        if (card.TryGetComponent(out Image cardImage)) cardImage.raycastTarget = false;
        kit.Place(card.transform, middle, new Vector2(0f, 1f), Vector2.zero, new Vector2(130f, 40f));
        AddFittedLayout(card, new RectOffset(7, 7, 5, 6), true);
        polish.AddAppear(card, UIEntranceRole.Pop);

        TMP_Text title = kit.Text(HeaderKit, card.transform, "Title", "Name", UITextStyleRole.Header, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        TMP_Text kind = kit.Text(SmallKit, card.transform, "Kind", "Kind", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopLeft);
        TMP_Text state = kit.Text(SmallKit, card.transform, "State", "State", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.TopLeft);
        kit.ThemeText(state, UITextStyleRole.Small, UITextColorRole.Accent, false); // The tooltip colours it: done or not.
        TMP_Text description = kit.Text(SmallKit, card.transform, "Description", "", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;
        card.SetActive(false);

        Wire(tooltip, ("card", card.transform), ("title", title), ("kind", kind), ("state", state), ("description", description));
        return tooltip;
    }

    private void BuildTemplates(out MapMarkerIcon iconTemplate, out MapMarkerIcon nameTemplate)
    {
        GameObject templates = kit.Empty("Templates (copied for each marker)", Root.transform);
        iconTemplate = BuildIconTemplate(templates.transform);
        nameTemplate = BuildNameTemplate(templates.transform);
        templates.SetActive(false);
    }

    private MapMarkerIcon BuildIconTemplate(Transform parent)
    {
        GameObject marker = kit.Empty("Marker Template", parent);
        kit.Place(marker.transform, middle, middle, Vector2.zero, new Vector2(12f, 12f));
        Image icon = AddImage(kit.Empty("Icon", marker.transform), null, true);
        icon.preserveAspect = true;
        kit.Stretch(icon, 0f, 0f, 0f, 0f);

        GameObject plate = kit.Empty("Name Plate", marker.transform);
        kit.Place(plate.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(40f, 10f));
        AddImage(plate, null, false).color = plateColor;
        AddFittedLayout(plate, new RectOffset(3, 3, 0, 1), false);
        TMP_Text label = kit.Text(SmallKit, plate.transform, "Label", "Name", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.Center);

        MapMarkerIcon markerIcon = marker.AddComponent<MapMarkerIcon>();
        UIPunch punch = polish.AddPunch(marker, null, UIPunchRole.Nudge);
        UIAppear appear = polish.AddAppear(marker, UIEntranceRole.Pop);
        Wire(markerIcon, ("icon", icon), ("label", label), ("labelRoot", plate), ("hoverPunch", punch), ("appear", appear));
        return markerIcon;
    }

    // Area names: a label on a dark plate, readable over sand and sea alike.
    private MapMarkerIcon BuildNameTemplate(Transform parent)
    {
        GameObject marker = kit.Empty("Name Template", parent);
        kit.Place(marker.transform, middle, middle, Vector2.zero, new Vector2(100f, 14f));
        AddImage(marker, null, true).color = plateColor;
        AddFittedLayout(marker, new RectOffset(5, 5, 1, 2), false);
        TMP_Text label = kit.Text(HeaderKit, marker.transform, "Label", "Area", UITextStyleRole.Header, UITextColorRole.Accent, TextAlignmentOptions.Center);

        MapMarkerIcon markerIcon = marker.AddComponent<MapMarkerIcon>();
        UIAppear appear = polish.AddAppear(marker, UIEntranceRole.Fade);
        Wire(markerIcon, ("label", label), ("appear", appear));
        return markerIcon;
    }

    private Button MakeButton(Transform parent, string objectName, string text)
    {
        GameObject buttonObject = kit.Kit(ButtonKit, parent, objectName);
        TMP_Text label = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = text;
            kit.Record(label);
        }
        Button button = buttonObject.GetComponent<Button>();
        if (button == null) Debug.LogError($"World Map Setup: the kit button '{objectName}' has no Button component.", buttonObject);
        return button;
    }

    private Image AddImage(GameObject target, Sprite sprite, bool blocksClicks)
    {
        Image image = target.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = blocksClicks;
        return image;
    }

    // Grows to fit its children, so tooltips and name plates are always the size of their text.
    private void AddFittedLayout(GameObject target, RectOffset padding, bool isVertical)
    {
        HorizontalOrVerticalLayoutGroup layout = isVertical
            ? target.AddComponent<VerticalLayoutGroup>()
            : (HorizontalOrVerticalLayoutGroup)target.AddComponent<HorizontalLayoutGroup>();
        layout.padding = padding;
        layout.spacing = 1f;
        layout.childAlignment = isVertical ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = target.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void Wire(Component target, params (string field, Object value)[] links)
    {
        SerializedObject fields = new SerializedObject(target);
        foreach ((string field, Object value) in links) writer.SetObject(fields, field, value);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
