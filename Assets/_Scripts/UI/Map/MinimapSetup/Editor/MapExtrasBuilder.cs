using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time, after the minimaps are built: adds each minimap's side bar (Me, +, -, Map), gives every
/// map's marker layer a pulsing event marker, and puts the event list on the totem spawner prefab so
/// every player's map can see every event.
/// </summary>
public class MapExtrasBuilder
{
    private const string PanelKit = "Prefab_UI_Kit_Panel";
    private const string ButtonKit = "Prefab_UI_Kit_Button";
    private const string RingSpritePath = "Assets/Art/UI/Map/Spr_UI_Map_Player_Ring.png";
    private const float BarWidth = 24f;
    private const float ButtonHeight = 13f;
    private const float Gap = 2f;

    private readonly Color eventRingColor = new Color(1f, 0.55f, 0.15f, 1f);
    private readonly UIThemeSettings settings;
    private readonly List<string> report;

    public MapExtrasBuilder(UIThemeSettings settings, List<string> report)
    {
        this.settings = settings;
        this.report = report;
    }

    public bool Build(GameObject playerPrefab, GameObject totemSpawnerPrefab)
    {
        SerializedFieldWriter writer = new SerializedFieldWriter();
        UIKitElements kit = new UIKitElements(settings, settings.CurrentTheme, writer);
        string missing = kit.FindMissingKitPrefab(PanelKit, ButtonKit);
        if (missing != null) return Fail($"the kit prefab {missing} is missing from {UIKitElements.KitFolder}.");
        Sprite ring = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
        if (!BuildIntoPlayer(playerPrefab, kit, writer, ring)) return false;
        AddEventBoard(totemSpawnerPrefab);
        return true;
    }

    private bool BuildIntoPlayer(GameObject playerPrefab, UIKitElements kit, SerializedFieldWriter writer, Sprite ring)
    {
        string path = AssetDatabase.GetAssetPath(playerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            MinimapPanel[] minimaps = root.GetComponentsInChildren<MinimapPanel>(true);
            if (minimaps.Length == 0) return Fail("the Player prefab has no new Minimap yet. Press Build Minimaps first.");
            foreach (MinimapPanel minimap in minimaps) AddSideBar(minimap, kit, writer);
            foreach (MapMarkerLayer layer in root.GetComponentsInChildren<MapMarkerLayer>(true)) AddEventTemplate(layer, writer, ring);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            return saved || Fail($"couldn't save {path}.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Beside the minimap on the side facing the middle of the screen, so it never runs off the edge.
    private void AddSideBar(MinimapPanel minimap, UIKitElements kit, SerializedFieldWriter writer)
    {
        Transform existing = minimap.transform.Find("Side Bar");
        if (existing != null)
        {
            report.Add($"'{minimap.transform.parent.name}/{minimap.name}' already has a side bar; left it as it is.");
            return;
        }
        RectTransform rect = (RectTransform)minimap.transform;
        bool isOnLeft = (rect.anchorMin.x + rect.anchorMax.x) * 0.5f < 0.5f;
        GameObject bar = kit.Kit(PanelKit, minimap.transform, "Side Bar");
        float height = 4f * ButtonHeight + 3f * Gap + 2f * Gap;
        kit.Place(bar.transform, new Vector2(isOnLeft ? 1f : 0f, 1f), new Vector2(isOnLeft ? 0f : 1f, 1f),
            new Vector2(isOnLeft ? Gap : -Gap, 0f), new Vector2(BarWidth, height));

        Button center = MakeButton(kit, bar.transform, "Center Button", "Me", 0);
        Button zoomIn = MakeButton(kit, bar.transform, "Zoom In Button", "+", 1);
        Button zoomOut = MakeButton(kit, bar.transform, "Zoom Out Button", "-", 2);
        Button worldMap = MakeButton(kit, bar.transform, "World Map Button", "Map", 3);

        SerializedObject fields = new SerializedObject(minimap);
        writer.SetObject(fields, "centerButton", center);
        writer.SetObject(fields, "zoomInButton", zoomIn);
        writer.SetObject(fields, "zoomOutButton", zoomOut);
        writer.SetObject(fields, "worldMapButton", worldMap);
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Added a side bar to the {(isOnLeft ? "right" : "left")} of '{minimap.transform.parent.name}/{minimap.name}'.");
    }

    private Button MakeButton(UIKitElements kit, Transform bar, string objectName, string text, int row)
    {
        GameObject buttonObject = kit.Kit(ButtonKit, bar, objectName);
        kit.Place(buttonObject.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -Gap - row * (ButtonHeight + Gap)), new Vector2(BarWidth - 2f * Gap, ButtonHeight));
        TMP_Text label = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = text;
            kit.ThemeText(label, UITextStyleRole.Small, UITextColorRole.Primary, true);
        }
        return buttonObject.GetComponent<Button>();
    }

    // The icon template plus an orange ring that pulses behind the icon, like a beacon.
    private void AddEventTemplate(MapMarkerLayer layer, SerializedFieldWriter writer, Sprite ring)
    {
        SerializedObject fields = new SerializedObject(layer);
        SerializedProperty eventTemplate = fields.FindProperty("eventTemplate");
        MapMarkerIcon iconTemplate = fields.FindProperty("iconTemplate").objectReferenceValue as MapMarkerIcon;
        if (eventTemplate.objectReferenceValue != null || iconTemplate == null) return;

        GameObject copy = Object.Instantiate(iconTemplate.gameObject, iconTemplate.transform.parent);
        copy.name = "Event Template";
        GameObject ringObject = new GameObject("Event Ring", typeof(RectTransform));
        ringObject.layer = copy.layer;
        RectTransform ringRect = (RectTransform)ringObject.transform;
        ringRect.SetParent(copy.transform, false);
        ringRect.SetAsFirstSibling(); // Behind the icon.
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(0.5f, 0.5f);
        ringRect.sizeDelta = ((RectTransform)copy.transform).sizeDelta * 2.4f;
        Image ringImage = ringObject.AddComponent<Image>();
        ringImage.sprite = ring;
        ringImage.color = eventRingColor;
        ringImage.raycastTarget = false;

        UIPulse pulse = ringObject.AddComponent<UIPulse>();
        writer.AssignThemeSettings(pulse, settings);
        SerializedObject pulseFields = new SerializedObject(pulse);
        writer.SetObject(pulseFields, "target", ringImage);
        writer.SetFloat(pulseFields, "speed", 3f);
        writer.SetFloat(pulseFields, "minAlpha", 0.15f);
        writer.SetFloat(pulseFields, "maxAlpha", 0.9f);
        pulseFields.ApplyModifiedPropertiesWithoutUndo();

        eventTemplate.objectReferenceValue = copy.GetComponent<MapMarkerIcon>();
        fields.ApplyModifiedPropertiesWithoutUndo();
        report.Add($"Gave the markers under '{layer.transform.parent.name}' a pulsing event marker.");
    }

    private void AddEventBoard(GameObject totemSpawnerPrefab)
    {
        if (totemSpawnerPrefab == null)
        {
            report.Add("No totem spawner prefab set, so events won't show on the map yet. Set it and press Add Map Extras again.");
            return;
        }
        string path = AssetDatabase.GetAssetPath(totemSpawnerPrefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<TotemManager>() == null)
            {
                report.Add($"FAILED: {totemSpawnerPrefab.name} has no TotemManager, so it can't list events.");
                return;
            }
            if (root.GetComponent<MapEventBoard>() != null)
            {
                report.Add($"{totemSpawnerPrefab.name} already lists its events for the map.");
                return;
            }
            root.AddComponent<MapEventBoard>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            report.Add($"Added Map Event Board to {totemSpawnerPrefab.name}; its Coconut, Hermit, Mako, Pig and Snail versions get it too.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private bool Fail(string reason)
    {
        report.Add("FAILED: " + reason);
        return false;
    }
}
