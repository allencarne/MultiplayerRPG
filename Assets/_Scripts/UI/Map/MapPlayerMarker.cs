using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The "you are here" mark on the world map. Follows the local player while the map is open, and
/// hides when the player is off this map's picture. Its look comes from the map's icon set.
/// </summary>
public class MapPlayerMarker : MonoBehaviour
{
    private const string IconChildName = "Icon";

    [Tooltip("A child holding the icon, hidden while the player is off this map. Not this object, which keeps following.")]
    [SerializeField] private GameObject visual;
    [Tooltip("Takes the icon set's player icon and colour. Empty uses the visual's child named Icon.")]
    [SerializeField] private Image icon;
    [Tooltip("Optional: other players' dots, shown on the same map.")]
    [SerializeField] private MapAllyLayer allies;

    private RectTransform rect;
    private MapDefinition definition;
    private Transform target;

    private void Awake()
    {
        rect = (RectTransform)transform;
        // Maps built before this field existed have the icon as the visual's "Icon" child.
        if (icon == null && visual != null)
        {
            Transform child = visual.transform.Find(IconChildName);
            if (child != null) child.TryGetComponent(out icon);
        }
    }

    public void Follow(MapDefinition map, Transform player, MapIconSet icons)
    {
        if (rect == null) Awake();
        definition = map;
        target = player;
        if (icon != null && icons != null && icons.PlayerIcon != null)
        {
            icon.sprite = icons.PlayerIcon;
            icon.color = icons.PlayerColor;
        }
        if (allies != null) allies.Show(map, icons);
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
