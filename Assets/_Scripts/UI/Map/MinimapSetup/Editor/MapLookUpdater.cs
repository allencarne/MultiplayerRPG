using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time: paints smooth (not pixel art) map icons, then restyles the maps already in the Player
/// prefab: a plain blue dot for the player (no pulsing ring), green dots for other players, a smooth
/// orange ring around running events, and the minimap's buttons as a dark strip inside its frame.
/// Safe to run again: it skips what's already done.
/// </summary>
public class MapLookUpdater
{
    private const string IconFolder = "Assets/Art/UI/Map/Smooth";
    private const int IconSize = 64;
    private const float StripWidth = 13f;
    private const float StripButtonHeight = 11f;
    private const float StripIconSize = 8f;
    private const string StripName = "Button Strip";
    private const string OldSideBarName = "Side Bar";
    private const string OldPlayerRingName = "Ring";
    private const string EventRingName = "Event Ring";

    private readonly Color stripColor = new Color(0.04f, 0.035f, 0.03f, 0.78f);
    private readonly Color eventRingColor = new Color(1f, 0.55f, 0.12f, 0.95f);
    private readonly List<string> report;
    private readonly MapVectorIconPainter painter = new MapVectorIconPainter();

    private Sprite dot;
    private Sprite ring;
    private Sprite plus;
    private Sprite minus;
    private Sprite locate;
    private Sprite foldedMap;

    public MapLookUpdater(List<string> report) => this.report = report;

    public bool Update(GameObject playerPrefab, MapIconSet icons)
    {
        if (playerPrefab == null || icons == null) return Fail("set the Player Prefab and Icon Set on the setup asset.");
        PaintIcons();
        if (dot == null || ring == null) return Fail($"couldn't make the icons in {IconFolder}.");
        UpdateIconSet(icons);

        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (MapPlayerMarker marker in root.GetComponentsInChildren<MapPlayerMarker>(true)) UpdatePlayerMarker(marker);
            foreach (MapMarkerLayer layer in root.GetComponentsInChildren<MapMarkerLayer>(true)) UpdateEventRing(layer);
            foreach (MinimapPanel minimap in root.GetComponentsInChildren<MinimapPanel>(true)) BuildButtonStrip(minimap);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            return saved || Fail($"couldn't save {path}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private void PaintIcons()
    {
        if (!AssetDatabase.IsValidFolder(IconFolder)) AssetDatabase.CreateFolder("Assets/Art/UI/Map", "Smooth");
        dot = Save("Spr_UI_Map_Dot", painter.Dot(IconSize));
        ring = Save("Spr_UI_Map_Ring", painter.Ring(IconSize, 0.16f));
        plus = Save("Spr_UI_Map_Button_Plus", painter.Plus(IconSize));
        minus = Save("Spr_UI_Map_Button_Minus", painter.Minus(IconSize));
        locate = Save("Spr_UI_Map_Button_Locate", painter.Locate(IconSize));
        foldedMap = Save("Spr_UI_Map_Button_Map", painter.FoldedMap(IconSize));
        report.Add($"Painted smooth icons into {IconFolder}.");
    }

    // Smooth filtering with mipmaps, so a 64px icon shrunk to a few UI pixels stays round and clean.
    private Sprite Save(string fileName, Texture2D texture)
    {
        string assetPath = $"{IconFolder}/{fileName}.png";
        File.WriteAllBytes(Path.GetFullPath(assetPath), texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = IconSize;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private void UpdateIconSet(MapIconSet icons)
    {
        SerializedObject fields = new SerializedObject(icons);
        fields.FindProperty("playerIcon").objectReferenceValue = dot;
        fields.FindProperty("allyIcon").objectReferenceValue = dot;
        fields.ApplyModifiedProperties();
        EditorUtility.SetDirty(icons);
        report.Add($"{icons.name}: the player and other players now use the smooth dot (blue and green).");
    }

    // Drops the pulsing ring and adds the other players' layer just under the player's dot.
    private void UpdatePlayerMarker(MapPlayerMarker marker)
    {
        Transform visual = marker.transform.Find("Visual");
        Transform oldRing = visual != null ? visual.Find(OldPlayerRingName) : null;
        if (oldRing != null)
        {
            Object.DestroyImmediate(oldRing.gameObject);
            report.Add($"Removed the pulsing ring from the player mark under '{marker.transform.parent.name}'.");
        }
        SerializedObject fields = new SerializedObject(marker);
        SerializedProperty allies = fields.FindProperty("allies");
        if (allies.objectReferenceValue != null) return;

        GameObject layer = new GameObject("Allies", typeof(RectTransform));
        layer.layer = marker.gameObject.layer;
        RectTransform layerRect = (RectTransform)layer.transform;
        layerRect.SetParent(marker.transform.parent, false);
        layerRect.SetSiblingIndex(marker.transform.GetSiblingIndex()); // Under the player's own dot.
        layerRect.anchorMin = Vector2.zero;
        layerRect.anchorMax = Vector2.one;
        layerRect.offsetMin = layerRect.offsetMax = Vector2.zero;
        MapAllyLayer allyLayer = layer.AddComponent<MapAllyLayer>();

        GameObject template = new GameObject("Ally Template", typeof(RectTransform));
        template.layer = layer.layer;
        RectTransform templateRect = (RectTransform)template.transform;
        templateRect.SetParent(layerRect, false);
        templateRect.anchorMin = templateRect.anchorMax = new Vector2(0.5f, 0.5f);
        templateRect.sizeDelta = ((RectTransform)marker.transform).sizeDelta * 0.85f;
        Image image = template.AddComponent<Image>();
        image.sprite = dot;
        image.raycastTarget = false;
        template.SetActive(false);

        SerializedObject layerFields = new SerializedObject(allyLayer);
        layerFields.FindProperty("allyTemplate").objectReferenceValue = image;
        layerFields.ApplyModifiedPropertiesWithoutUndo();
        allies.objectReferenceValue = allyLayer;
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Added other players' dots under '{marker.transform.parent.name}'.");
    }

    // A steady, smooth orange ring, a little bigger than before: it only shows on running events.
    private void UpdateEventRing(MapMarkerLayer layer)
    {
        MapMarkerIcon eventTemplate = new SerializedObject(layer).FindProperty("eventTemplate").objectReferenceValue as MapMarkerIcon;
        if (eventTemplate == null) return;
        Transform ringObject = eventTemplate.transform.Find(EventRingName);
        if (ringObject == null) return;
        if (ringObject.TryGetComponent(out UIPulse pulse)) Object.DestroyImmediate(pulse);
        Image image = ringObject.GetComponent<Image>();
        image.sprite = ring;
        image.color = eventRingColor;
        ((RectTransform)ringObject).sizeDelta = ((RectTransform)eventTemplate.transform).sizeDelta * 2.8f;
        report.Add($"Event markers under '{layer.transform.parent.name}' now have a smooth orange ring.");
    }

    // Like GW2's: a dark column down the minimap's right edge, zoom at the top, locate and map at the bottom.
    private void BuildButtonStrip(MinimapPanel minimap)
    {
        Transform oldBar = minimap.transform.Find(OldSideBarName);
        if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);
        MinimapView view = minimap.GetComponentInChildren<MinimapView>(true);
        if (view == null || view.transform.parent.Find(StripName) != null) return;

        Transform mapParts = view.transform.parent;
        RectTransform viewRect = (RectTransform)view.transform;
        viewRect.offsetMax = new Vector2(-StripWidth, viewRect.offsetMax.y); // The map ends where the strip starts.
        Transform areaPlate = mapParts.Find("Area Plate");
        if (areaPlate != null) ((RectTransform)areaPlate).anchoredPosition += new Vector2(-StripWidth * 0.5f, 0f); // Centred over the map.

        GameObject strip = NewChild(StripName, mapParts);
        RectTransform stripRect = (RectTransform)strip.transform;
        stripRect.anchorMin = new Vector2(1f, 0f);
        stripRect.anchorMax = new Vector2(1f, 1f);
        stripRect.pivot = new Vector2(1f, 0.5f);
        stripRect.sizeDelta = new Vector2(StripWidth, 0f);
        stripRect.anchoredPosition = Vector2.zero;
        Image background = strip.AddComponent<Image>();
        background.color = stripColor;
        background.raycastTarget = true; // Clicks between buttons mustn't open the world map.

        Button zoomIn = MakeStripButton(strip.transform, "Zoom In Button", plus, true, 0);
        Button zoomOut = MakeStripButton(strip.transform, "Zoom Out Button", minus, true, 1);
        Button worldMap = MakeStripButton(strip.transform, "World Map Button", foldedMap, false, 0);
        Button center = MakeStripButton(strip.transform, "Center Button", locate, false, 1);

        SerializedObject fields = new SerializedObject(minimap);
        fields.FindProperty("centerButton").objectReferenceValue = center;
        fields.FindProperty("zoomInButton").objectReferenceValue = zoomIn;
        fields.FindProperty("zoomOutButton").objectReferenceValue = zoomOut;
        fields.FindProperty("worldMapButton").objectReferenceValue = worldMap;
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Moved the buttons of '{minimap.transform.parent.name}/{minimap.name}' into a strip inside its frame.");
    }

    /// <param name="row">Counted from the top for top buttons, from the bottom for bottom ones.</param>
    private Button MakeStripButton(Transform strip, string objectName, Sprite iconSprite, bool isAtTop, int row)
    {
        GameObject buttonObject = NewChild(objectName, strip);
        RectTransform rect = (RectTransform)buttonObject.transform;
        float edge = isAtTop ? 1f : 0f;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, edge);
        rect.pivot = new Vector2(0.5f, edge);
        float offset = 2f + row * (StripButtonHeight + 1f);
        rect.anchoredPosition = new Vector2(0f, isAtTop ? -offset : offset);
        rect.sizeDelta = new Vector2(StripWidth, StripButtonHeight);
        Image hitArea = buttonObject.AddComponent<Image>();
        hitArea.color = Color.clear; // A comfortable click area around a small icon.

        GameObject iconObject = NewChild("Icon", buttonObject.transform);
        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(StripIconSize, StripIconSize);
        Image icon = iconObject.AddComponent<Image>();
        icon.sprite = iconSprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = icon;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.82f, 0.78f, 0.7f, 1f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(1f, 0.76f, 0.28f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None; // A HUD button shouldn't steal gamepad focus.
        button.navigation = navigation;
        return button;
    }

    private GameObject NewChild(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        child.transform.SetParent(parent, false);
        return child;
    }

    private bool Fail(string reason)
    {
        report.Add("FAILED: " + reason);
        return false;
    }
}
