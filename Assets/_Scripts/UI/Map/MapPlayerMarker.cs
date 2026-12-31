using UnityEngine;

/// <summary>
/// The "you are here" mark on the world map. Follows the local player while the map is open, and
/// hides when the player is off this map's picture.
/// </summary>
public class MapPlayerMarker : MonoBehaviour
{
    [Tooltip("A child holding the icon, hidden while the player is off this map. Not this object, which keeps following.")]
    [SerializeField] private GameObject visual;

    private RectTransform rect;
    private MapDefinition definition;
    private Transform target;

    private void Awake() => rect = (RectTransform)transform;

    public void Follow(MapDefinition map, Transform player)
    {
        definition = map;
        target = player;
        UpdatePosition();
    }

    private void LateUpdate() => UpdatePosition();

    private void UpdatePosition()
    {
        if (rect == null) Awake();
        bool isOnMap = definition != null && target != null && definition.WorldBounds.Contains(target.position);
        if (visual != null && visual.activeSelf != isOnMap) visual.SetActive(isOnMap);
        if (!isOnMap) return;
        Vector2 normalized = definition.WorldToNormalized(target.position);
        rect.anchorMin = normalized;
        rect.anchorMax = normalized;
        rect.anchoredPosition = Vector2.zero;
    }
}
