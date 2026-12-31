using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A minimap's picture: keeps the player in the middle, zooms with the scroll wheel (eased), and
/// reports clicks so the panel can open the world map. Markers are children of the content.
/// </summary>
/// <remarks>Put it on the masked view area, with a raycast-target graphic (the sea behind the map).</remarks>
public class MinimapView : MapView, IScrollHandler, IPointerClickHandler
{
    private const float SettledZoom = 0.001f;

    [SerializeField] private RectTransform content;
    [SerializeField] private RawImage picture;
    [Tooltip("Shown until a map loads; takes the map's sea colour. Past the map's edges, the picture's own sea carries on.")]
    [SerializeField] private Graphic sea;

    [Header("Zoom (UI pixels per world unit)")]
    [SerializeField, Min(0.1f)] private float minZoom = 1f;
    [SerializeField, Min(0.1f)] private float maxZoom = 6f;
    [Tooltip("Chests show from 2.2 and landmarks from 3.5, as set in the map's icon set.")]
    [SerializeField, Min(0.1f)] private float startZoom = 2.5f;
    [SerializeField, Range(1.05f, 2f)] private float zoomStep = 1.25f;
    [SerializeField] private float zoomEase = 14f;

    private readonly MapViewMath math = new MapViewMath();
    private readonly MapSeaExtender seaExtender = new MapSeaExtender();
    private Rect worldBounds;
    private Transform target;
    private float zoom;
    private float targetZoom;
    private bool hasMap;

    /// <summary>Raised on a left click or tap.</summary>
    public event Action Clicked;

    public override float Zoom => zoom;

    private void Awake()
    {
        zoom = targetZoom = Mathf.Clamp(startZoom, minZoom, maxZoom);
        if (content == null) Debug.LogError($"{name}: MinimapView has no Content to move.", this);
    }

    public void Show(MapDefinition definition, Transform followTarget)
    {
        worldBounds = definition.WorldBounds;
        target = followTarget;
        if (picture != null) picture.texture = definition.MapTexture;
        if (sea != null)
        {
            Color seaColor = definition.BackgroundColor;
            seaColor.a = 1f;
            sea.color = seaColor;
        }
        hasMap = true;
        UpdateContent();
        RaiseViewChanged();
    }

    public void Clear()
    {
        hasMap = false;
        if (picture != null) picture.texture = null;
    }

    public void OnScroll(PointerEventData eventData)
    {
        float notches = Mathf.Clamp(eventData.scrollDelta.y, -3f, 3f);
        targetZoom = Mathf.Clamp(targetZoom * Mathf.Pow(zoomStep, notches), minZoom, maxZoom);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging) Clicked?.Invoke();
    }

    private void LateUpdate()
    {
        if (!hasMap) return;
        if (Mathf.Abs(targetZoom - zoom) > SettledZoom * zoom)
        {
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
            zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomEase * deltaTime));
            RaiseViewChanged();
        }
        UpdateContent();
    }

    // One rectangle moved per frame: the markers and player mark ride along as its children.
    private void UpdateContent()
    {
        if (content == null) return;
        content.sizeDelta = worldBounds.size * zoom;
        Vector2 focus = target != null ? (Vector2)target.position : worldBounds.center;
        content.anchoredPosition = math.PanToCenter(focus, worldBounds, zoom);
        seaExtender.Fit(picture, content.sizeDelta, ((RectTransform)transform).rect.size);
    }
}
