using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// A HUD minimap: the baked map around the player with the area's markers, the name of the area the
/// player is in, and a click (or tap) that opens the world map. Finds the player's map again when a
/// scene loads or the player walks off the current one.
/// </summary>
public class MinimapPanel : MonoBehaviour
{
    [SerializeField] private PlayerUI playerUI;
    [Tooltip("The local player, kept in the middle of the minimap.")]
    [SerializeField] private Transform player;

    [Header("Parts")]
    [SerializeField] private MinimapView view;
    [SerializeField] private MapMarkerLayer markers;
    [SerializeField] private MapPlayerMarker playerMarker;
    [Tooltip("Hidden when the area has no baked map.")]
    [SerializeField] private GameObject mapParts;
    [SerializeField] private TMP_Text areaName;
    [Tooltip("Optional: nudges the area name when it changes.")]
    [SerializeField] private UIPunch areaPunch;

    [Header("Side bar (optional)")]
    [SerializeField] private Button centerButton;
    [SerializeField] private Button zoomInButton;
    [SerializeField] private Button zoomOutButton;
    [SerializeField] private Button worldMapButton;
    [Tooltip("Puts the minimap back to its default size, through the Resize Handle.")]
    [SerializeField] private Button resetSizeButton;
    [SerializeField] private UIResizeHandle resizeHandle;

    [Header("Timing (seconds)")]
    [Tooltip("How often it checks which area the player is in.")]
    [SerializeField, Min(0.05f)] private float areaCheckInterval = 0.5f;
    [Tooltip("How often it looks for a map while the player is off every map.")]
    [SerializeField, Min(0.5f)] private float searchInterval = 2f;

    private readonly SceneMapFinder finder = new SceneMapFinder();
    private readonly MapAreaLocator locator = new MapAreaLocator();
    private SceneMap current;
    private string currentArea;
    private float areaTimer;
    private float searchTimer;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        if (view != null) view.Clicked += OpenWorldMap;
        Listen(centerButton, Recenter);
        Listen(zoomInButton, ZoomIn);
        Listen(zoomOutButton, ZoomOut);
        Listen(worldMapButton, OpenWorldMap);
        Listen(resetSizeButton, ResetSize);
        Refresh();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (view != null) view.Clicked -= OpenWorldMap;
        StopListening(centerButton, Recenter);
        StopListening(zoomInButton, ZoomIn);
        StopListening(zoomOutButton, ZoomOut);
        StopListening(worldMapButton, OpenWorldMap);
        StopListening(resetSizeButton, ResetSize);
    }

    private void Listen(Button button, UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private void StopListening(Button button, UnityAction action)
    {
        if (button != null) button.onClick.RemoveListener(action);
    }

    private void Recenter()
    {
        if (view != null) view.Recenter();
    }

    private void ZoomIn()
    {
        if (view != null) view.ZoomBySteps(1f);
    }

    private void ZoomOut()
    {
        if (view != null) view.ZoomBySteps(-1f);
    }

    private void ResetSize()
    {
        if (resizeHandle != null) resizeHandle.ResetSize();
        else Debug.LogWarning($"{name}: MinimapPanel has a reset size button but no Resize Handle to reset.", this);
    }

    private void Update()
    {
        if (!IsPlayerOnCurrentMap())
        {
            searchTimer -= Time.unscaledDeltaTime;
            if (searchTimer <= 0f) Refresh();
            return;
        }
        areaTimer -= Time.unscaledDeltaTime;
        if (areaTimer > 0f) return;
        areaTimer = areaCheckInterval;
        UpdateArea();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

    private bool IsPlayerOnCurrentMap() => current != null && player != null && current.Covers(player.position);

    private void Refresh()
    {
        searchTimer = searchInterval;
        current = finder.Find(player != null ? (Vector2)player.position : Vector2.zero, player != null);
        bool hasMap = current != null;
        if (mapParts != null && mapParts.activeSelf != hasMap) mapParts.SetActive(hasMap);
        if (!hasMap)
        {
            if (view != null) view.Clear();
            SetArea("");
            return;
        }
        MapDefinition definition = current.Definition;
        if (view != null) view.Show(definition, player);
        if (markers != null)
        {
            markers.SetQuestLog(player != null ? player.GetComponent<PlayerQuest>() : null);
            markers.Show(current);
        }
        if (playerMarker != null) playerMarker.Follow(definition, player, markers != null ? markers.Icons : null);
        currentArea = null;
        UpdateArea();
    }

    private void UpdateArea()
    {
        if (current == null || player == null) return;
        string area = locator.FindArea(current.Markers, player.position);
        SetArea(string.IsNullOrEmpty(area) ? current.Definition.DisplayName : area);
    }

    private void SetArea(string area)
    {
        if (area == currentArea) return;
        bool isFirst = string.IsNullOrEmpty(currentArea);
        currentArea = area;
        if (areaName != null) areaName.text = area;
        if (!isFirst && areaPunch != null) areaPunch.Play();
    }

    private void OpenWorldMap()
    {
        if (playerUI != null) playerUI.OpenMapUI();
        else Debug.LogWarning($"{name}: MinimapPanel has no PlayerUI to open the world map with.", this);
    }
}
