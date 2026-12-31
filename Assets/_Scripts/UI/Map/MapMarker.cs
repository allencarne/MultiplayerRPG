using UnityEngine;

/// <summary>
/// Puts this object on the world map and minimap: a statue, a waypoint, a quest giver, an area name.
/// The map baker records every marker in the scene, so the map can show them even when the scene
/// isn't loaded; in the loaded scene the live marker is used, so moving the object needs no re-bake.
/// </summary>
/// <remarks>
/// Id must be unique within the scene and must not change once players can save progress against it
/// (unlocked waypoints, for example). A new marker gets a random one; the baker gives copies (such as
/// placed prefabs) their own, after which the scene needs saving.
/// </remarks>
[DisallowMultipleComponent]
public class MapMarker : MonoBehaviour
{
    private const float GizmoSize = 1.2f;

    [SerializeField] private MapMarkerKind kind = MapMarkerKind.Landmark;
    [Tooltip("Shown on the map and in its tooltip. Empty uses the object's name.")]
    [SerializeField] private string displayName;
    [SerializeField, TextArea(1, 3)] private string description;
    [Tooltip("Unique in this scene, and never changed once players can save progress against it.")]
    [SerializeField] private string markerId;

    public MapMarkerKind Kind => kind;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public string Description => description;
    public string Id => markerId;
    public Vector2 Position => transform.position;

    public MapMarkerRecord ToRecord() => new MapMarkerRecord
    {
        Id = markerId,
        Kind = kind,
        DisplayName = DisplayName,
        Description = description,
        Position = Position,
    };

    /// <summary>For editor tools that make markers, such as the area importer.</summary>
    public void Configure(MapMarkerKind newKind, string newDisplayName)
    {
        kind = newKind;
        displayName = newDisplayName;
        if (string.IsNullOrEmpty(markerId)) AssignNewId();
    }

    // Reset runs when the component is added in the Editor, so every new marker starts with its own id.
    private void Reset() => AssignNewId();

    /// <summary>For editor tools: copies of a prefab share its id until each is given its own.</summary>
    public void AssignNewId() => markerId = System.Guid.NewGuid().ToString("N").Substring(0, 10);

    private void OnDrawGizmos()
    {
        Gizmos.color = kind == MapMarkerKind.Area ? new Color(1f, 0.93f, 0.74f) : new Color(1f, 0.76f, 0.28f);
        Gizmos.DrawWireCube(transform.position, new Vector3(GizmoSize, GizmoSize, 0f));
#if UNITY_EDITOR
        if (kind == MapMarkerKind.Area) UnityEditor.Handles.Label(transform.position, DisplayName);
#endif
    }
}
