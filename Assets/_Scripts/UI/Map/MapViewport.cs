using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The world map's moving part: drag (or swipe) to pan, scroll (or pinch) to zoom toward the pointer.
/// Zoom eases, a flung map glides to a stop, and the map can't leave the screen, so every corner of
/// it can be reached. Markers are children of the content, placed by anchors, so they follow for free.
/// </summary>
/// <remarks>
/// Put it on a full-size object with a raycast-target graphic (the map's backdrop) so it gets the
/// pointer. Uses unscaled time, so it works while the game is paused.
/// </remarks>
public class MapViewport : MapView, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler,
    IPointerDownHandler, IPointerUpHandler
{
    private const float SettledZoom = 0.001f;
    private const float SettledSpeed = 4f;

    [SerializeField] private RectTransform content;
    [SerializeField] private RawImage picture;

    [Header("Zoom (UI pixels per world unit)")]
    [Tooltip("The closest zoom. The farthest is always the zoom that fits the whole map.")]
    [SerializeField, Min(1f)] private float maxZoom = 12f;
    [Tooltip("How much one scroll notch or zoom button press zooms.")]
    [SerializeField, Range(1.05f, 2f)] private float zoomStep = 1.3f;
    [Tooltip("How quickly the zoom catches up. Higher is snappier.")]
    [SerializeField] private float zoomEase = 14f;

    [Header("Pan")]
    [Tooltip("How quickly a flung map slows down. Higher stops sooner.")]
    [SerializeField] private float glideDamping = 5f;
    [Tooltip("How quickly Center On glides there.")]
    [SerializeField] private float centerEase = 9f;

    private readonly MapViewMath math = new MapViewMath();
    private readonly MapSeaExtender seaExtender = new MapSeaExtender();
    private readonly Dictionary<int, Vector2> pointers = new Dictionary<int, Vector2>();
    private RectTransform view;
    private Canvas canvas;
    private Rect worldBounds;
    private float zoom = 1f;
    private float targetZoom = 1f;
    private Vector2 zoomFocus;
    private Vector2 pan;
    private Vector2 velocity;
    private Vector2 centerTarget;
    private bool isCentering;
    private float lastPinchDistance;
    private Vector2 lastPinchMiddle;


    public override float Zoom => zoom;
    public float MinZoom => math.FitZoom(ViewSize, worldBounds.size);
    public float MaxZoom => Mathf.Max(maxZoom, MinZoom);
    public RectTransform Content => content;
    public Rect WorldBounds => worldBounds;

    private Vector2 ViewSize => view != null ? view.rect.size : Vector2.zero;

    private void Awake()
    {
        view = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        if (content == null) Debug.LogError($"{name}: MapViewport has no Content to move.", this);
    }

    private void OnDisable()
    {
        pointers.Clear();
        velocity = Vector2.zero;
    }

    /// <summary>Shows a map, centred on a world position, gliding in from a little farther out.</summary>
    public void Open(MapDefinition definition, Vector2 focusWorld, float zoomLevel)
    {
        if (view == null) Awake();
        worldBounds = definition.WorldBounds;
        if (picture != null) picture.texture = definition.MapTexture;
        targetZoom = ClampZoom(zoomLevel);
        zoom = ClampZoom(targetZoom / zoomStep);
        zoomFocus = Vector2.zero;
        pan = math.PanToCenter(focusWorld, worldBounds, zoom);
        velocity = Vector2.zero;
        isCentering = false;
        Apply();
    }

    /// <summary>Zooms in (above 1) or out (below 1) by steps, around the middle of the view.</summary>
    public void ZoomBySteps(float steps) => SetTargetZoom(targetZoom * Mathf.Pow(zoomStep, steps), Vector2.zero);

    /// <summary>Glides so a world position ends up in the middle of the view.</summary>
    public void CenterOn(Vector2 worldPosition)
    {
        centerTarget = worldPosition;
        isCentering = true;
        velocity = Vector2.zero;
    }

    /// <summary>A world position's place in the view, in UI pixels from its middle.</summary>
    public Vector2 WorldToView(Vector2 worldPosition) => (worldPosition - worldBounds.center) * zoom + pan;

    public void OnScroll(PointerEventData eventData)
    {
        float notches = Mathf.Clamp(eventData.scrollDelta.y, -3f, 3f);
        if (Mathf.Approximately(notches, 0f)) return;
        SetTargetZoom(targetZoom * Mathf.Pow(zoomStep, notches), ToView(eventData.position));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointers[eventData.pointerId] = eventData.position;
        velocity = Vector2.zero;
        isCentering = false;
        if (pointers.Count == 2) StartPinch();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pointers.Remove(eventData.pointerId);
        if (pointers.Count == 1) velocity = Vector2.zero; // Lifting one finger of a pinch shouldn't fling the map.
    }

    public void OnBeginDrag(PointerEventData eventData) => pointers[eventData.pointerId] = eventData.position;

    public void OnDrag(PointerEventData eventData)
    {
        if (pointers.Count >= 2)
        {
            pointers[eventData.pointerId] = eventData.position;
            UpdatePinch();
            return;
        }
        Vector2 delta = ToView(eventData.position) - ToView(eventData.position - eventData.delta);
        pointers[eventData.pointerId] = eventData.position;
        pan += delta;
        float deltaTime = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
        velocity = Vector2.Lerp(velocity, delta / deltaTime, 0.5f);
        Apply();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (pointers.Count > 1) velocity = Vector2.zero;
    }

    private void LateUpdate()
    {
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, UIMotionProfile.MaxFrameStep);
        bool hasMoved = EaseZoom(deltaTime);
        hasMoved |= EaseCenter(deltaTime);
        hasMoved |= Glide(deltaTime);
        if (hasMoved) Apply();
    }

    private bool EaseZoom(float deltaTime)
    {
        if (Mathf.Abs(targetZoom - zoom) < SettledZoom * zoom) return false;
        float newZoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomEase * deltaTime));
        if (!isCentering) pan = math.ZoomAbout(pan, zoom, newZoom, zoomFocus);
        zoom = newZoom;
        return true;
    }

    private bool EaseCenter(float deltaTime)
    {
        if (!isCentering) return false;
        Vector2 goal = math.ClampPan(math.PanToCenter(centerTarget, worldBounds, zoom), worldBounds.size * zoom, ViewSize);
        pan = Vector2.Lerp(pan, goal, 1f - Mathf.Exp(-centerEase * deltaTime));
        if ((goal - pan).sqrMagnitude < 0.25f) isCentering = false;
        return true;
    }

    private bool Glide(float deltaTime)
    {
        if (pointers.Count > 0 || velocity.sqrMagnitude < SettledSpeed * SettledSpeed) return false;
        pan += velocity * deltaTime;
        velocity *= Mathf.Exp(-glideDamping * deltaTime);
        return true;
    }

    private void StartPinch()
    {
        GetPinch(out lastPinchDistance, out lastPinchMiddle);
        targetZoom = zoom;
    }

    // Two fingers: spreading zooms around the point between them, moving them together pans.
    private void UpdatePinch()
    {
        GetPinch(out float distance, out Vector2 middle);
        if (lastPinchDistance > 1f)
        {
            float newZoom = ClampZoom(zoom * distance / lastPinchDistance);
            pan = math.ZoomAbout(pan, zoom, newZoom, middle) + (middle - lastPinchMiddle);
            zoom = targetZoom = newZoom;
            Apply();
        }
        lastPinchDistance = distance;
        lastPinchMiddle = middle;
    }

    private void GetPinch(out float distance, out Vector2 middle)
    {
        Vector2 first = Vector2.zero;
        Vector2 second = Vector2.zero;
        int found = 0;
        foreach (Vector2 position in pointers.Values)
        {
            if (found == 0) first = ToView(position);
            else if (found == 1) second = ToView(position);
            found++;
        }
        distance = Vector2.Distance(first, second);
        middle = (first + second) * 0.5f;
    }

    private void SetTargetZoom(float wanted, Vector2 focus)
    {
        targetZoom = ClampZoom(wanted);
        zoomFocus = focus;
        isCentering = false;
    }

    private float ClampZoom(float wanted) => Mathf.Clamp(wanted, MinZoom, MaxZoom);

    private void Apply()
    {
        if (content == null) return;
        Vector2 mapSize = worldBounds.size * zoom;
        Vector2 clamped = math.ClampPan(pan, mapSize, ViewSize);
        if (clamped.x != pan.x) velocity.x = 0f; // Stop gliding into a wall.
        if (clamped.y != pan.y) velocity.y = 0f;
        pan = clamped;
        content.sizeDelta = mapSize;
        content.anchoredPosition = pan;
        seaExtender.Fit(picture, mapSize, ViewSize); // No visible picture edge on wide screens.
        RaiseViewChanged();
    }

    // Screen pixels to UI pixels from the middle of the view.
    private Vector2 ToView(Vector2 screenPosition)
    {
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(view, screenPosition, eventCamera, out Vector2 local);
        return local - view.rect.center;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (view == null || content == null || worldBounds.width <= 0f) return;
        zoom = ClampZoom(zoom);
        targetZoom = ClampZoom(targetZoom);
        Apply();
    }
}
