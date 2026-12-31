using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Puts the scene's markers on the world map, one group per kind, and fades each group in or out by
/// zoom: area names when zoomed out, chests and shops when zoomed in. Icons are reused between opens.
/// </summary>
public class MapMarkerLayer : MonoBehaviour
{
    // Markers ripple in from the middle of the opening.
    private const float EntranceStart = 0.15f;
    private const float EntranceSpread = 0.35f;

    [Tooltip("The world map's viewport or a minimap's view.")]
    [SerializeField] private MapView viewport;
    [SerializeField] private MapIconSet icons;
    [SerializeField] private MapTooltip tooltip;
    [Tooltip("Copied for every marker with an icon. Kept turned off.")]
    [SerializeField] private MapMarkerIcon iconTemplate;
    [Tooltip("Copied for every name-only marker, such as area names. Kept turned off.")]
    [SerializeField] private MapMarkerIcon nameTemplate;
    [Tooltip("Kinds this layer never shows, such as area names on a minimap that names the area itself.")]
    [SerializeField] private MapMarkerKind[] hiddenKinds = new MapMarkerKind[0];

    private readonly MapViewMath math = new MapViewMath();
    private readonly List<MapMarkerIcon> iconPool = new List<MapMarkerIcon>();
    private readonly List<MapMarkerIcon> namePool = new List<MapMarkerIcon>();
    private readonly Dictionary<MapMarkerKind, CanvasGroup> groups = new Dictionary<MapMarkerKind, CanvasGroup>();
    private readonly List<MapMarkerIcon> shown = new List<MapMarkerIcon>();

    public MapIconSet Icons => icons;
    public IReadOnlyList<MapMarkerIcon> Shown => shown;

    private void OnEnable()
    {
        if (viewport != null) viewport.ViewChanged += UpdateFades;
    }

    private void OnDisable()
    {
        if (viewport != null) viewport.ViewChanged -= UpdateFades;
    }

    /// <summary>Shows a scene's markers, with statues and chests marked done where the player finished them.</summary>
    public void Show(SceneMap sceneMap)
    {
        if (icons == null || iconTemplate == null || nameTemplate == null)
        {
            Debug.LogError($"{name}: MapMarkerLayer needs an icon set and both templates.", this);
            return;
        }
        HideAll();
        MapDefinition definition = sceneMap.Definition;
        IReadOnlyList<MapMarkerRecord> markers = sceneMap.Markers;
        int iconCount = 0;
        int nameCount = 0;
        for (int i = 0; i < markers.Count; i++)
        {
            MapMarkerRecord record = markers[i];
            if (IsHidden(record.Kind) || !icons.TryGet(record.Kind, out MapIconEntry entry)) continue;
            MapMarkerIcon marker = entry.IsNameOnly ? Take(namePool, nameTemplate, nameCount++) : Take(iconPool, iconTemplate, iconCount++);
            marker.transform.SetParent(GetGroup(record.Kind), false);
            sceneMap.TryGetState(record.Id, out IMapMarkerState state);
            marker.Bind(record, entry, definition.WorldToNormalized(record.Position), state, tooltip);
            marker.gameObject.SetActive(true);
            shown.Add(marker);
        }
        PlayEntrances(definition);
        UpdateFades();
    }

    // Each marker pops in a moment after the ones nearer the map's middle, like ripples spreading out.
    private void PlayEntrances(MapDefinition definition)
    {
        Vector2 middle = definition.WorldBounds.center;
        float farthest = definition.WorldBounds.size.magnitude * 0.5f;
        foreach (MapMarkerIcon marker in shown)
        {
            float distance = Vector2.Distance(marker.Record.Position, middle) / Mathf.Max(farthest, 1f);
            marker.PlayEntrance(EntranceStart + distance * EntranceSpread);
        }
    }

    private void UpdateFades()
    {
        if (viewport == null || icons == null) return;
        foreach (KeyValuePair<MapMarkerKind, CanvasGroup> group in groups)
        {
            if (!icons.TryGet(group.Key, out MapIconEntry entry)) continue;
            float alpha = math.Visibility(viewport.Zoom, entry.ShownZoom, icons.ZoomFade);
            group.Value.alpha = alpha;
            group.Value.blocksRaycasts = alpha > 0.5f; // Faded-out markers mustn't pop tooltips.
        }
    }

    private bool IsHidden(MapMarkerKind kind)
    {
        if (hiddenKinds == null) return false;
        for (int i = 0; i < hiddenKinds.Length; i++) if (hiddenKinds[i] == kind) return true;
        return false;
    }

    private MapMarkerIcon Take(List<MapMarkerIcon> pool, MapMarkerIcon template, int index)
    {
        if (index < pool.Count) return pool[index];
        MapMarkerIcon created = Instantiate(template, transform);
        created.name = template.name.Replace("Template", "").Trim();
        pool.Add(created);
        return created;
    }

    // Groups are made in the order kinds are listed, so area names sit under the icons.
    private Transform GetGroup(MapMarkerKind kind)
    {
        if (groups.TryGetValue(kind, out CanvasGroup existing)) return existing.transform;
        for (MapMarkerKind earlier = 0; earlier < kind; earlier++)
        {
            if (!groups.ContainsKey(earlier)) CreateGroup(earlier);
        }
        return CreateGroup(kind).transform;
    }

    private CanvasGroup CreateGroup(MapMarkerKind kind)
    {
        GameObject group = new GameObject(kind + " Markers", typeof(RectTransform), typeof(CanvasGroup));
        group.layer = gameObject.layer;
        RectTransform rect = (RectTransform)group.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        CanvasGroup canvasGroup = group.GetComponent<CanvasGroup>();
        groups.Add(kind, canvasGroup);
        return canvasGroup;
    }

    private void HideAll()
    {
        foreach (MapMarkerIcon marker in shown) marker.gameObject.SetActive(false);
        shown.Clear();
    }
}
