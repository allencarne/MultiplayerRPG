using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds one HUD minimap from kit pieces where the old one was, and wires it up. Sizes are UI pixels.
/// </summary>
public class MinimapLayout
{
    private const string PanelKit = "Prefab_UI_Kit_Panel";
    private const string SmallKit = "Prefab_UI_Kit_Text_Small";
    private const string HeaderKit = "Prefab_UI_Kit_Text_Header";
    private const float Inset = 3f;
    private const float IconSize = 10f;

    private readonly Color plateColor = new Color(0.08f, 0.06f, 0.05f, 0.62f);
    private readonly Vector2 middle = new Vector2(0.5f, 0.5f);

    private readonly UIKitElements kit;
    private readonly UIPolishFactory polish;
    private readonly SerializedFieldWriter writer;
    private readonly UIThemeSettings settings;

    public MinimapLayout(UIThemeSettings settings, UIKitElements kit, UIPolishFactory polish, SerializedFieldWriter writer)
    {
        this.settings = settings;
        this.kit = kit;
        this.polish = polish;
        this.writer = writer;
    }

    public string[] KitPrefabs => new[] { PanelKit, SmallKit, HeaderKit };

    /// <summary>A hover card for a HUD's minimap icons, on top of the whole HUD and never in the pointer's way.</summary>
    public MapTooltip BuildTooltip(Transform hud)
    {
        GameObject layer = kit.Empty("Minimap Tooltip Layer", hud);
        kit.Stretch(layer.transform, 0f, 0f, 0f, 0f);
        layer.transform.SetAsLastSibling();
        CanvasGroup group = layer.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        MapTooltip tooltip = layer.AddComponent<MapTooltip>();
        writer.AssignThemeSettings(tooltip, settings);

        GameObject card = kit.Kit(PanelKit, layer.transform, "Card");
        if (card.TryGetComponent(out Image cardImage)) cardImage.raycastTarget = false;
        kit.Place(card.transform, middle, new Vector2(0f, 1f), Vector2.zero, new Vector2(120f, 36f));
        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(6, 6, 4, 5);
        layout.spacing = 1f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = card.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        polish.AddAppear(card, UIEntranceRole.Pop);

        TMP_Text title = kit.Text(HeaderKit, card.transform, "Title", "Name", UITextStyleRole.Header, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        TMP_Text kind = kit.Text(SmallKit, card.transform, "Kind", "Kind", UITextStyleRole.Small, UITextColorRole.Secondary, TextAlignmentOptions.TopLeft);
        TMP_Text state = kit.Text(SmallKit, card.transform, "State", "State", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.TopLeft);
        kit.ThemeText(state, UITextStyleRole.Small, UITextColorRole.Accent, false); // The tooltip colours it: done or not.
        TMP_Text description = kit.Text(SmallKit, card.transform, "Description", "", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.gameObject.AddComponent<LayoutElement>().preferredWidth = 130f;
        card.SetActive(false);

        Wire(tooltip, ("card", card.transform), ("title", title), ("kind", kind), ("state", state), ("description", description));
        return tooltip;
    }

    /// <param name="placement">The old minimap, whose spot and size the new one takes.</param>
    /// <param name="tooltip">Null for touch screens, where hovering isn't possible.</param>
    public GameObject Build(RectTransform placement, MinimapLinks links, MapTooltip tooltip)
    {
        GameObject root = kit.Empty("Minimap", placement.parent);
        CopyPlacement(placement, (RectTransform)root.transform);
        root.transform.SetSiblingIndex(placement.GetSiblingIndex());
        MinimapPanel panel = root.AddComponent<MinimapPanel>();

        GameObject frame = kit.Kit(PanelKit, root.transform, "Frame");
        kit.Stretch(frame.transform, 0f, 0f, 0f, 0f);

        GameObject mapParts = kit.Empty("Map Parts", root.transform);
        kit.Stretch(mapParts.transform, Inset, Inset, Inset, Inset);
        MinimapView view = BuildView(mapParts.transform, out RectTransform content, out RawImage picture, out Image sea);
        MapMarkerLayer markers = AddMarkerLayer(content);
        MapPlayerMarker playerMarker = BuildPlayerMarker(content, links);
        TMP_Text areaName = BuildAreaPlate(mapParts.transform, out UIPunch areaPunch);
        BuildTemplates(root.transform, out MapMarkerIcon iconTemplate, out MapMarkerIcon nameTemplate);

        Wire(view, ("content", content), ("picture", picture), ("sea", sea));
        Wire(markers, ("viewport", view), ("icons", links.Icons), ("tooltip", tooltip),
            ("iconTemplate", iconTemplate), ("nameTemplate", nameTemplate));
        SerializedObject markerFields = new SerializedObject(markers);
        SerializedProperty hidden = markerFields.FindProperty("hiddenKinds");
        hidden.arraySize = 1;
        hidden.GetArrayElementAtIndex(0).enumValueIndex = (int)MapMarkerKind.Area; // The plate names the area instead.
        markerFields.ApplyModifiedPropertiesWithoutUndo();
        Wire(panel, ("playerUI", links.PlayerUI), ("player", links.Player), ("view", view), ("markers", markers),
            ("playerMarker", playerMarker), ("mapParts", mapParts), ("areaName", areaName), ("areaPunch", areaPunch));
        return root;
    }

    private void CopyPlacement(RectTransform from, RectTransform to)
    {
        to.anchorMin = from.anchorMin;
        to.anchorMax = from.anchorMax;
        to.pivot = from.pivot;
        to.anchoredPosition = from.anchoredPosition;
        to.sizeDelta = from.sizeDelta;
        to.localScale = Vector3.one;
    }

    // Clipped to the frame; the sea behind the picture shows past the map's edges and takes clicks.
    private MinimapView BuildView(Transform parent, out RectTransform content, out RawImage picture, out Image sea)
    {
        GameObject viewObject = kit.Empty("View", parent);
        kit.Stretch(viewObject.transform, 0f, 0f, 0f, 0f);
        sea = viewObject.AddComponent<Image>();
        sea.raycastTarget = true;
        viewObject.AddComponent<RectMask2D>();
        MinimapView view = viewObject.AddComponent<MinimapView>();

        GameObject contentObject = kit.Empty("Map Content", viewObject.transform);
        content = kit.Place(contentObject.transform, middle, middle, Vector2.zero, new Vector2(200f, 120f));
        GameObject pictureObject = kit.Empty("Picture", contentObject.transform);
        kit.Stretch(pictureObject.transform, 0f, 0f, 0f, 0f);
        picture = pictureObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        return view;
    }

    private MapMarkerLayer AddMarkerLayer(RectTransform content)
    {
        GameObject layer = kit.Empty("Markers", content);
        kit.Stretch(layer.transform, 0f, 0f, 0f, 0f);
        return layer.AddComponent<MapMarkerLayer>();
    }

    private MapPlayerMarker BuildPlayerMarker(RectTransform content, MinimapLinks links)
    {
        GameObject marker = kit.Empty("Player Marker", content);
        kit.Place(marker.transform, middle, middle, Vector2.zero, new Vector2(IconSize, IconSize));
        MapPlayerMarker follower = marker.AddComponent<MapPlayerMarker>();
        GameObject visual = kit.Empty("Visual", marker.transform);
        kit.Stretch(visual.transform, 0f, 0f, 0f, 0f);

        Image ring = AddImage(kit.Empty("Ring", visual.transform), links.Ring, false);
        kit.Place(ring, middle, middle, Vector2.zero, new Vector2(IconSize * 2f, IconSize * 2f));
        UIPulse pulse = ring.gameObject.AddComponent<UIPulse>();
        writer.AssignThemeSettings(pulse, settings);
        SerializedObject pulseFields = new SerializedObject(pulse);
        writer.SetObject(pulseFields, "target", ring);
        writer.SetFloat(pulseFields, "speed", 4f);
        writer.SetFloat(pulseFields, "minAlpha", 0.1f);
        writer.SetFloat(pulseFields, "maxAlpha", 0.85f);
        pulseFields.ApplyModifiedPropertiesWithoutUndo();

        Image icon = AddImage(kit.Empty("Icon", visual.transform), links.Icons.PlayerIcon, false);
        icon.color = links.Icons.PlayerColor;
        kit.Stretch(icon, 0f, 0f, 0f, 0f);
        Wire(follower, ("visual", visual), ("icon", icon));
        return follower;
    }

    // The area's name on a small plate at the top, nudged when the player walks into a new area.
    private TMP_Text BuildAreaPlate(Transform parent, out UIPunch punch)
    {
        GameObject plate = kit.Empty("Area Plate", parent);
        kit.Place(plate.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(60f, 10f));
        AddImage(plate, null, false).color = plateColor;
        AddFittedLayout(plate, new RectOffset(4, 4, 0, 1));
        TMP_Text label = kit.Text(SmallKit, plate.transform, "Area Name", "Area", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Center);
        punch = polish.AddPunch(plate, null, UIPunchRole.Nudge);
        return label;
    }

    private void BuildTemplates(Transform root, out MapMarkerIcon iconTemplate, out MapMarkerIcon nameTemplate)
    {
        GameObject templates = kit.Empty("Templates (copied for each marker)", root);
        iconTemplate = BuildIconTemplate(templates.transform);
        nameTemplate = BuildNameTemplate(templates.transform);
        templates.SetActive(false);
    }

    private MapMarkerIcon BuildIconTemplate(Transform parent)
    {
        GameObject marker = kit.Empty("Marker Template", parent);
        kit.Place(marker.transform, middle, middle, Vector2.zero, new Vector2(IconSize, IconSize));
        Image icon = AddImage(kit.Empty("Icon", marker.transform), null, true);
        icon.preserveAspect = true;
        kit.Stretch(icon, 0f, 0f, 0f, 0f);

        GameObject plate = kit.Empty("Name Plate", marker.transform);
        kit.Place(plate.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(40f, 10f));
        AddImage(plate, null, false).color = plateColor;
        AddFittedLayout(plate, new RectOffset(3, 3, 0, 1));
        TMP_Text label = kit.Text(SmallKit, plate.transform, "Label", "Name", UITextStyleRole.Small, UITextColorRole.Primary, TextAlignmentOptions.Center);

        MapMarkerIcon markerIcon = marker.AddComponent<MapMarkerIcon>();
        UIPunch punch = polish.AddPunch(marker, null, UIPunchRole.Nudge);
        UIAppear appear = polish.AddAppear(marker, UIEntranceRole.Pop);
        Wire(markerIcon, ("icon", icon), ("label", label), ("labelRoot", plate), ("hoverPunch", punch), ("appear", appear));
        return markerIcon;
    }

    // Unused while areas are hidden, but the layer needs one if Area is ever taken off Hidden Kinds.
    private MapMarkerIcon BuildNameTemplate(Transform parent)
    {
        GameObject marker = kit.Empty("Name Template", parent);
        kit.Place(marker.transform, middle, middle, Vector2.zero, new Vector2(60f, 10f));
        AddImage(marker, null, false).color = plateColor;
        AddFittedLayout(marker, new RectOffset(3, 3, 0, 1));
        TMP_Text label = kit.Text(SmallKit, marker.transform, "Label", "Area", UITextStyleRole.Small, UITextColorRole.Accent, TextAlignmentOptions.Center);
        MapMarkerIcon markerIcon = marker.AddComponent<MapMarkerIcon>();
        Wire(markerIcon, ("label", label));
        return markerIcon;
    }

    private Image AddImage(GameObject target, Sprite sprite, bool blocksClicks)
    {
        Image image = target.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = blocksClicks;
        return image;
    }

    private void AddFittedLayout(GameObject target, RectOffset padding)
    {
        HorizontalLayoutGroup layout = target.AddComponent<HorizontalLayoutGroup>();
        layout.padding = padding;
        layout.childAlignment = TextAnchor.MiddleCenter;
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
