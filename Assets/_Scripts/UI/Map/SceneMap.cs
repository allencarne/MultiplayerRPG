using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Says which MapDefinition belongs to this scene. Put one in every scene that has a map.
/// While the scene is loaded it also gives the map its live markers, so moved markers and finished
/// statues or chests show up without a re-bake.
/// In the Editor it also warns on Play when the scene's map features have changed since the map was baked.
/// </summary>
public class SceneMap : MonoBehaviour
{
    [SerializeField] private MapDefinition definition;

    private readonly List<MapMarkerRecord> liveMarkers = new List<MapMarkerRecord>();
    private readonly Dictionary<string, IMapMarkerState> states = new Dictionary<string, IMapMarkerState>();
    private readonly List<MapEventBoard> eventBoards = new List<MapEventBoard>();
    private readonly Dictionary<string, NPCMapInfo> npcs = new Dictionary<string, NPCMapInfo>();
    private bool hasCollected;

    public MapDefinition Definition => definition;

    /// <summary>The scene's totem spawners' event lists: what's running anywhere on the map, for everyone.</summary>
    public IReadOnlyList<MapEventBoard> EventBoards => eventBoards;

    /// <summary>The scene's markers as they are now; the baked ones if the scene's haven't been gathered.</summary>
    public IReadOnlyList<MapMarkerRecord> Markers => hasCollected ? liveMarkers : definition.Markers;

    private void Awake()
    {
        if (definition == null)
        {
            Debug.LogWarning($"{name}: SceneMap has no MapDefinition; this scene won't have a map.", this);
            return;
        }
        CollectLiveMarkers();
#if UNITY_EDITOR
        WarnIfOutOfDate();
#endif
    }

    /// <summary>True if this map's picture covers the world position, such as where the player stands.</summary>
    public bool Covers(Vector2 worldPosition) => definition != null && definition.WorldBounds.Contains(worldPosition);

    /// <summary>The statue, chest or other finishable thing behind a marker, if it has one.</summary>
    public bool TryGetState(string markerId, out IMapMarkerState state)
    {
        state = null;
        return !string.IsNullOrEmpty(markerId) && states.TryGetValue(markerId, out state);
    }

    /// <summary>The NPC behind a marker, if it's one of the spawners' NPCs.</summary>
    public bool TryGetNPC(string markerId, out NPCMapInfo info)
    {
        info = null;
        return !string.IsNullOrEmpty(markerId) && npcs.TryGetValue(markerId, out info);
    }

    // Once, as the scene loads: markers are placed objects that don't move during play.
    private void CollectLiveMarkers()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (MapMarker marker in root.GetComponentsInChildren<MapMarker>(false))
            {
                liveMarkers.Add(marker.ToRecord());
                IMapMarkerState state = marker.GetComponentInParent<IMapMarkerState>();
                if (state == null || string.IsNullOrEmpty(marker.Id)) continue;
                if (states.ContainsKey(marker.Id))
                {
                    Debug.LogWarning($"{name}: two map markers share the Id '{marker.Id}' ('{marker.name}'). Bake the map and save the scene to fix it.", marker);
                    continue;
                }
                states.Add(marker.Id, state);
            }
            eventBoards.AddRange(root.GetComponentsInChildren<MapEventBoard>(true));
        }
        new NPCMarkerCollector().Collect(gameObject.scene, liveMarkers, npcs, true);
        hasCollected = true;
    }

#if UNITY_EDITOR
    // Editor only: scanning every tile costs a few milliseconds, which builds never need to pay.
    private void WarnIfOutOfDate()
    {
        if (!definition.IsBaked)
        {
            Debug.LogWarning($"{name}: the map '{definition.name}' has never been baked. Select this object and press Bake Map.", this);
            return;
        }
        MapSceneScan scan = new MapSceneScanner().Scan(gameObject.scene, definition.IncludesDropShadows);
        if (scan.Fingerprint == definition.BakedFingerprint) return;
        Debug.LogWarning($"{name}: the map '{definition.name}' is out of date: this scene's map features changed since " +
            $"it was baked ({definition.BakedOn}). Select this object and press Bake Map.", this);
    }
#endif
}
