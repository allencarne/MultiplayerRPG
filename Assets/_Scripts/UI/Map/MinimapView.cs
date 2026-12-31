using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A minimap's picture: follows the player, zooms with the scroll wheel (eased), drags to look around,
/// and reports clicks so the panel can open the world map. After a drag it glides back to the player
/// on its own a few seconds later, or straight away with Recenter. Markers are children of the content.
/// </summary>
/// <remarks>Put it on the masked view area, with a raycast-target graphic (the sea behind the map).</remarks>
public class MinimapView : MapView, IScrollHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float SettledZoom = 0.001f;
    private const float SettledOffset = 0.05f;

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

    [Header("Looking around")]
    [Tooltip("Seconds after a drag before it glides back to the player. 0 = stays until Recenter.")]
    [SerializeField, Min(0f)] private float returnDelay = 6f;
    [SerializeField] private float returnEase = 6f;

    private readonly MapViewMath math = new MapViewMath();
    private readonly MapSeaExtender seaExtender = new MapSeaExtender();
    private RectTransform view;
    private Canvas canvas;
    private Rect worldBounds;
    private Transform target;
    private float zoom;
    private float targetZoom;
    private Vector2 lookOffset;
    private float returnTimer;
    private bool isDragging;
    private bool isReturning;
    private bool hasMap;

    /// <summary>Raised on a left click or tap (not at the end of a drag).</summary>
    public event Action Clicked;

    public override float Zoom => zoom;

    /// <summary>True while it shows somewhere other than the player, after a drag.</summary>
    public bool IsLookingAway => lookOffset.sqrMagnitude > SettledOffset * SettledOffset;

    private void Awake()
    {
        view = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        zoom = targetZoom = Mathf.Clamp(startZoom, minZoom, maxZoom);
        if (content == null) Debug.LogError($"{name}: MinimapView has no Content to move.", this);
    }

    public void Show(MapDefinition definition, Transform followTarget)
    {
        if (view == null) Awake();
        worldBounds = definition.WorldBounds;
        target = followTarget;
        lookOffset = Vector2.zero;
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

    /// <summary>Zooms in (above 0) or out (below 0) by steps.</summary>
    public void ZoomBySteps(float steps) => targetZoom = Mathf.Clamp(targetZoom * Mathf.Pow(zoomStep, steps), minZoom, maxZoom);

    /// <summary>Glides back to the player after looking around.</summary>
    public void Recenter() => isReturning = true;

    public void OnScroll(PointerEventData eventData) => ZoomBySteps(Mathf.Clamp(eventData.scrollDelta.y, -3f, 3f));

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging) Clicked?.Invoke();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
        isReturning = false;
    }

    // Dragging the map right shows what's to the left: the look point moves against the pointer.
    public void OnDrag(PointerEventData eventData)
    {
        if (!hasMap || zoom <= 0f) return;
        Vector2 delta = ToView(eventData.position) - ToView(eventData.position - eventData.delta);
        lookOffset = ClampLook(lookOffset - delta / zoom);
        UpdateContent();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
        returnTimer = returnDelay;
    }

    private void LateUpdate()
    {
        if (!hasMap) return;
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        if (Mathf.Abs(targetZoom - zoom) > SettledZoom * zoom)
        {
            zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomEase * deltaTime));
            RaiseViewChanged();
        }
        UpdateReturn(deltaTime);
        UpdateContent();
    }

    private void UpdateReturn(float deltaTime)
    {
        if (isDragging || !IsLookingAway) return;
        if (!isReturning && returnDelay > 0f)
        {
            returnTimer -= deltaTime;
            isReturning = returnTimer <= 0f;
        }
        if (!isReturning) return;
        lookOffset = Vector2.Lerp(lookOffset, Vector2.zero, 1f - Mathf.Exp(-returnEase * deltaTime));
        if (IsLookingAway) return;
        lookOffset = Vector2.zero;
        isReturning = false;
    }

    // The look point stays on the map, so dragging can't lose it in the open sea.
    private Vector2 ClampLook(Vector2 offset)
    {
        Vector2 focus = Focus() + offset;
        focus.x = Mathf.Clamp(focus.x, worldBounds.xMin, worldBounds.xMax);
        focus.y = Mathf.Clamp(focus.y, worldBounds.yMin, worldBounds.yMax);
        return focus - Focus();
    }

    private Vector2 Focus() => target != null ? (Vector2)target.position : worldBounds.center;

    // One rectangle moved per frame: the markers and player mark ride along as its children.
    private void UpdateContent()
    {
        if (content == null) return;
        content.sizeDelta = worldBounds.size * zoom;
        content.anchoredPosition = math.PanToCenter(Focus() + lookOffset, worldBounds, zoom);
        seaExtender.Fit(picture, content.sizeDelta, view.rect.size);
    }

    // Screen pixels to UI pixels in this view.
    private Vector2 ToView(Vector2 screenPosition)
    {
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(view, screenPosition, eventCamera, out Vector2 local);
        return local;
    }
}
