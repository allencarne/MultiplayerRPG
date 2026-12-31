using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The full-screen world map. Each time it opens it finds the map of the area the player is in,
/// centres on them, and fills in the markers and the completion card. PlayerUI opens and closes it.
/// </summary>
/// <remarks>
/// Finds the scene's SceneMap with one search per opening (not per frame), which also covers several
/// scenes loaded side by side: the one whose picture covers the player wins.
/// </remarks>
public class WorldMapPanel : MonoBehaviour
{
    [SerializeField] private PlayerUI playerUI;
    [Tooltip("The local player, whose position the map opens on.")]
    [SerializeField] private Transform player;

    [Header("Parts")]
    [SerializeField] private MapViewport viewport;
    [SerializeField] private MapMarkerLayer markers;
    [SerializeField] private MapPlayerMarker playerMarker;
    [SerializeField] private MapCompletionCard completionCard;
    [Tooltip("Shown instead of the map when this area has no baked map.")]
    [SerializeField] private GameObject noMapMessage;
    [Tooltip("Hidden when there's no map: the map itself, the card and the zoom controls.")]
    [SerializeField] private GameObject[] mapOnlyParts;

    [Header("Controls")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button zoomInButton;
    [SerializeField] private Button zoomOutButton;
    [SerializeField] private Button centerButton;
    [SerializeField] private TMP_Text controlsHint;

    [Header("Opening")]
    [Tooltip("The zoom the map opens at, in UI pixels per world unit. The map fits at about 1.4.")]
    [SerializeField, Min(0.5f)] private float openZoom = 4f;

    private SceneMap current;

    private void Awake()
    {
        AddListener(closeButton, Close);
        AddListener(zoomInButton, () => viewport.ZoomBySteps(1f));
        AddListener(zoomOutButton, () => viewport.ZoomBySteps(-1f));
        AddListener(centerButton, CenterOnPlayer);
        if (controlsHint != null)
        {
            controlsHint.text = Application.isMobilePlatform ? "Drag to move    Pinch to zoom" : "Drag to move    Scroll to zoom";
        }
    }

    private void OnEnable()
    {
        current = FindMapForPlayer();
        bool hasMap = current != null;
        SetActive(noMapMessage, !hasMap);
        if (mapOnlyParts != null) foreach (GameObject part in mapOnlyParts) SetActive(part, hasMap);
        if (!hasMap) return;

        MapDefinition definition = current.Definition;
        Vector2 focus = player != null && current.Covers(player.position) ? (Vector2)player.position : definition.WorldBounds.center;
        if (viewport != null) viewport.Open(definition, focus, openZoom);
        if (markers != null) markers.Show(current);
        if (playerMarker != null) playerMarker.Follow(definition, player, markers != null ? markers.Icons : null);
        if (completionCard != null) completionCard.Show(current, markers != null ? markers.Icons : null);
    }

    public void Close()
    {
        if (playerUI != null) playerUI._MapUI();
        else gameObject.SetActive(false);
    }

    public void CenterOnPlayer()
    {
        if (viewport == null || player == null || current == null || !current.Covers(player.position)) return;
        viewport.CenterOn(player.position);
    }

    private SceneMap FindMapForPlayer()
    {
        SceneMap fallback = null;
        foreach (SceneMap sceneMap in FindObjectsByType<SceneMap>())
        {
            if (sceneMap.Definition == null || !sceneMap.Definition.IsBaked) continue;
            if (player != null && sceneMap.Covers(player.position)) return sceneMap;
            if (fallback == null) fallback = sceneMap;
        }
        if (fallback == null) Debug.LogWarning($"{name}: no baked map in the loaded scenes. Add a SceneMap and press Bake Map.", this);
        return fallback;
    }

    private void AddListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private void SetActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive) target.SetActive(isActive);
    }
}
