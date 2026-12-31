using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Puts the scene's markers on a map, one group per kind, and fades each group in or out by zoom:
/// area names when zoomed out, chests and shops when zoomed in. Also shows the totems and events the
/// server lists, updating as they start, progress and end. Icons are reused between opens.
/// </summary>
public class MapMarkerLayer : MonoBehaviour
{
    // Markers ripple in from the middle of the opening.
    private const float EntranceStart = 0.15f;
    private const float EntranceSpread = 0.35f;
    private const float EventTextInterval = 1f;

    [Tooltip("The world map's viewport or a minimap's view.")]
    [SerializeField] private MapView viewport;
    [SerializeField] private MapIconSet icons;
    [SerializeField] private MapTooltip tooltip;
    [Tooltip("The shared tooltip on PlayerUI/Tooltip Layer. While empty, the old Map Tooltip above is used.")]
    [SerializeField] private TooltipPresenter presenter;
    [Tooltip("Copied for every marker with an icon. Kept turned off.")]
    [SerializeField] private MapMarkerIcon iconTemplate;
    [Tooltip("Copied for every name-only marker, such as area names. Kept turned off.")]
    [SerializeField] private MapMarkerIcon nameTemplate;
    [Tooltip("Optional: copied for running events, such as an icon with a ring. Empty uses the icon template. Idle totems always use the icon template.")]
    [SerializeField] private MapMarkerIcon eventTemplate;
    [Tooltip("Kinds this layer never shows, such as area names on a minimap that names the area itself.")]
    [SerializeField] private MapMarkerKind[] hiddenKinds = new MapMarkerKind[0];

    private readonly MapViewMath math = new MapViewMath();
    private readonly MapEventDescriber describer = new MapEventDescriber();
    private readonly List<MapMarkerIcon> iconPool = new List<MapMarkerIcon>();
    private readonly List<MapMarkerIcon> namePool = new List<MapMarkerIcon>();
    private readonly List<MapMarkerIcon> eventPool = new List<MapMarkerIcon>();
    private readonly List<MapMarkerIcon> totemPool = new List<MapMarkerIcon>();
    private readonly Dictionary<MapMarkerKind, CanvasGroup> groups = new Dictionary<MapMarkerKind, CanvasGroup>();
    private readonly List<MapMarkerIcon> shown = new List<MapMarkerIcon>();
    private readonly List<MapMarkerIcon> shownEvents = new List<MapMarkerIcon>();
    private readonly List<MapEventBoard> boards = new List<MapEventBoard>();
    private HashSet<string> knownEvents = new HashSet<string>();
    private HashSet<string> nextKnownEvents = new HashSet<string>();
    private readonly List<QuestMarkerLook> looks = new List<QuestMarkerLook>();
    private PlayerQuest questLog;
    private MapDefinition definition;
    private bool hasRunningEvents;
    private float eventTextTimer;

    public MapIconSet Icons => icons;
    public IReadOnlyList<MapMarkerIcon> Shown => shown;

    private void OnEnable()
    {
        if (viewport != null) viewport.ViewChanged += UpdateFades;
    }

    private void OnDisable()
    {
        if (viewport != null) viewport.ViewChanged -= UpdateFades;
        WatchBoards(null);
        DisposeLooks();
    }

    /// <summary>The local player's quests, so NPC markers can show the same quest icon as over their heads.</summary>
    public void SetQuestLog(PlayerQuest playerQuest) => questLog = playerQuest;

    /// <summary>Shows a scene's markers, with statues and chests marked done where the player finished them.</summary>
    public void Show(SceneMap sceneMap)
    {
        if (icons == null || iconTemplate == null || nameTemplate == null)
        {
            Debug.LogError($"{name}: MapMarkerLayer needs an icon set and both templates.", this);
            return;
        }
        HideAll();
        definition = sceneMap.Definition;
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
            marker.Bind(record, entry, definition.WorldToNormalized(record.Position), state, tooltip, presenter, MakeLook(sceneMap, record.Id));
            marker.gameObject.SetActive(!marker.IsHiddenByLook);
            shown.Add(marker);
        }
        PlayEntrances(definition);
        knownEvents.Clear();
        WatchBoards(sceneMap.EventBoards);
        ShowEvents(true);
        UpdateFades();
    }

    private void Update()
    {
        if (!hasRunningEvents) return;
        eventTextTimer -= Time.unscaledDeltaTime;
        if (eventTextTimer > 0f) return;
        ShowEvents(false); // Once a second, so the time left in a hovered event's tooltip counts down.
    }

    private void WatchBoards(IReadOnlyList<MapEventBoard> sceneBoards)
    {
        foreach (MapEventBoard board in boards) if (board != null) board.Changed -= HandleEventsChanged;
        boards.Clear();
        if (sceneBoards == null) return;
        foreach (MapEventBoard board in sceneBoards)
        {
            if (board == null) continue;
            boards.Add(board);
            board.Changed += HandleEventsChanged;
        }
    }

    private void HandleEventsChanged() => ShowEvents(true);

    /// <param name="isChange">False for the once-a-second text refresh, which doesn't pop new markers in.</param>
    private void ShowEvents(bool isChange)
    {
        eventTextTimer = EventTextInterval;
        hasRunningEvents = false;
        if (definition == null) return;
        double serverNow = NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : 0d;
        int count = 0;
        int runningCount = 0;
        int idleCount = 0;
        nextKnownEvents.Clear();
        foreach (MapEventBoard board in boards)
        {
            for (int i = 0; i < board.Count; i++)
            {
                MapEventSummary summary = board.Get(i);
                MapMarkerRecord record = describer.Describe(summary, serverNow);
                if (IsHidden(record.Kind) || !icons.TryGet(record.Kind, out MapIconEntry entry)) continue;
                hasRunningEvents |= summary.IsRunning;
                // Only running events get the ring, so a ring always means "happening now".
                MapMarkerIcon marker = summary.IsRunning
                    ? Take(eventPool, eventTemplate != null ? eventTemplate : iconTemplate, runningCount++)
                    : Take(totemPool, iconTemplate, idleCount++);
                PlaceEvent(marker, record, entry, isChange && !knownEvents.Contains(record.Id));
                if (count < shownEvents.Count) shownEvents[count] = marker;
                else shownEvents.Add(marker);
                count++;
            }
        }
        for (int i = shownEvents.Count - 1; i >= count; i--) shownEvents.RemoveAt(i);
        HideUnused(eventPool, runningCount);
        HideUnused(totemPool, idleCount);
        (knownEvents, nextKnownEvents) = (nextKnownEvents, knownEvents);
        if (isChange) UpdateFades();
    }

    private void HideUnused(List<MapMarkerIcon> pool, int usedCount)
    {
        for (int i = usedCount; i < pool.Count; i++)
        {
            if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
        }
    }

    private void PlaceEvent(MapMarkerIcon marker, MapMarkerRecord record, MapIconEntry entry, bool popsIn)
    {
        nextKnownEvents.Add(record.Id);
        marker.transform.SetParent(GetGroup(record.Kind), false);
        marker.Bind(record, entry, definition.WorldToNormalized(record.Position), null, tooltip, presenter);
        if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
        if (popsIn) marker.PlayEntrance(0f); // A totem appearing pops in.
        marker.RefreshTooltip();
    }

    // Each marker pops in a moment after the ones nearer the map's middle, like ripples spreading out.
    private void PlayEntrances(MapDefinition map)
    {
        Vector2 middle = map.WorldBounds.center;
        float farthest = map.WorldBounds.size.magnitude * 0.5f;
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
            // Faded-out markers mustn't pop tooltips, and area names lie over icons without blocking them.
            group.Value.blocksRaycasts = alpha > 0.5f && !entry.IsNameOnly;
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

    private Transform GetGroup(MapMarkerKind kind)
    {
        if (groups.TryGetValue(kind, out CanvasGroup existing)) return existing.transform;
        CanvasGroup created = CreateGroup(kind);
        OrderGroups();
        return created.transform;
    }

    // Bottom to top: icons, then totems, then running events, then area names over everything.
    private void OrderGroups()
    {
        for (int layer = 0; layer <= 3; layer++)
        {
            for (MapMarkerKind kind = 0; kind <= MapMarkerKind.Totem; kind++)
            {
                if (groups.TryGetValue(kind, out CanvasGroup group) && GetStackLayer(kind) == layer) group.transform.SetAsLastSibling();
            }
        }
    }

    private int GetStackLayer(MapMarkerKind kind)
    {
        if (icons.TryGet(kind, out MapIconEntry entry) && entry.IsNameOnly) return 3;
        if (kind == MapMarkerKind.Event) return 2;
        return kind == MapMarkerKind.Totem ? 1 : 0;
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

    private IMapMarkerLook MakeLook(SceneMap sceneMap, string markerId)
    {
        if (questLog == null || !sceneMap.TryGetNPC(markerId, out NPCMapInfo info)) return null;
        QuestMarkerLook look = new QuestMarkerLook(questLog, info);
        looks.Add(look);
        return look;
    }

    // Pooled markers keep their last look until bound again; disposed looks never fire, so they stay hidden.
    private void DisposeLooks()
    {
        foreach (QuestMarkerLook look in looks) look.Dispose();
        looks.Clear();
    }

    private void HideAll()
    {
        DisposeLooks();
        foreach (MapMarkerIcon marker in shown) marker.gameObject.SetActive(false);
        shown.Clear();
        foreach (MapMarkerIcon marker in shownEvents) marker.gameObject.SetActive(false);
        shownEvents.Clear();
    }
}
