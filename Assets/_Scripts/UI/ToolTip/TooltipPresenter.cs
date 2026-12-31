using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shows the one tooltip for this player's UI: asks the hovered or selected source what to show, waits
/// a moment for the mouse, places it beside the mouse or the object, and keeps it on screen.
/// </summary>
/// <remarks>
/// Lives on its own layer at the top of the HUD canvas (a nested Canvas with a high sort order), so it
/// draws above every panel without reordering them.
/// Only the source that showed the tooltip can hide it, so moving from one slot to the next can't hide
/// the new one. A hide waits until LateUpdate: moving between neighbours sends the exit and the enter in
/// the same frame, and the tooltip then just changes instead of fading out and back in.
/// Purely local UI: it reads what sources give it and sends nothing over the network.
/// </remarks>
public class TooltipPresenter : MonoBehaviour
{
    [SerializeField] private TooltipView view;
    [Tooltip("The view's fade. Optional; without it the tooltip just appears.")]
    [SerializeField] private UIAppear appear;

    [Header("Timing")]
    [Tooltip("Seconds the mouse rests on something before its tooltip shows. Controller selection, and moving between things while one shows, are instant.")]
    [SerializeField] private float pointerDelay = 0.15f;

    [Header("Placement (UI pixels)")]
    [Tooltip("How far right and down from the cursor the tooltip starts, so the cursor doesn't cover it.")]
    [SerializeField] private Vector2 pointerOffset = new Vector2(8f, 8f);
    [Tooltip("Space between a selected object and the tooltip beside it.")]
    [SerializeField] private float targetGap = 3f;
    [Tooltip("Space kept clear between the tooltip and the screen edges.")]
    [SerializeField] private float edgePadding = 2f;

    private readonly TooltipContent content = new TooltipContent();
    private readonly Vector3[] corners = new Vector3[4];
    private TooltipPlacer placer;
    private RectTransform area;
    private Canvas rootCanvas;
    private ITooltipSource source;
    private RectTransform target;
    private Camera targetCamera;
    private TooltipAnchor anchor;
    private float showTime;
    private bool isWaiting;
    private bool isShowing;
    private bool isHidePending;
    private bool isResetPending;
    private bool isReady;

    private bool IsViewVisible => view.gameObject.activeSelf && (appear == null || !appear.IsHiding);

    private void Awake()
    {
        area = (RectTransform)transform;
        placer = new TooltipPlacer(pointerOffset, targetGap, edgePadding);
        Canvas canvas = GetComponentInParent<Canvas>(true);
        rootCanvas = canvas != null ? canvas.rootCanvas : null;
        isReady = view != null && rootCanvas != null;
        if (!isReady)
        {
            Debug.LogError($"{name}: TooltipPresenter needs its TooltipView and must be inside a Canvas.", this);
            return;
        }
        isResetPending = true;
    }

    // Unity refuses SetActive on a child while its parent is turning on or off, so the view is reset
    // in the next LateUpdate instead.
    private void OnDisable()
    {
        ClearOwner();
        isResetPending = true;
    }

    /// <summary>Shows this source's tooltip, taking over from whatever showed before.</summary>
    /// <param name="sourceTarget">What it's about, for placing beside it. Also hides the tooltip when it turns off.</param>
    public void Show(ITooltipSource requester, RectTransform sourceTarget, TooltipAnchor requestedAnchor)
    {
        if (!isReady || requester == null) return;

        // Still showing another source's tooltip (even one about to hide): change it at once.
        bool wasVisible = IsViewVisible && isShowing;
        source = requester;
        target = sourceTarget;
        targetCamera = FindCamera(sourceTarget);
        anchor = requestedAnchor;
        isHidePending = false;

        bool waits = anchor == TooltipAnchor.Pointer && !wasVisible && pointerDelay > 0f;
        if (!waits)
        {
            ShowNow();
            return;
        }
        isShowing = false;
        isWaiting = true;
        showTime = Time.unscaledTime + pointerDelay;
    }

    /// <summary>Hides the tooltip, but only if this source is the one showing it.</summary>
    public void Hide(ITooltipSource requester)
    {
        if (requester != null && requester == source) isHidePending = true;
    }

    /// <summary>Asks the source again, for something that changed while shown, such as a level-up or a timer.</summary>
    public void Refresh(ITooltipSource requester)
    {
        if (!isReady || requester == null || requester != source || isWaiting || isHidePending) return;
        ShowNow();
    }

    private void LateUpdate()
    {
        if (!isReady) return;
        if (isResetPending) ResetView();
        if (isHidePending || (source != null && IsSourceGone()))
        {
            isHidePending = false;
            ClearOwner();
            HideView();
            return;
        }
        if (isWaiting && Time.unscaledTime >= showTime)
        {
            isWaiting = false;
            ShowNow();
        }
        else if (isShowing) Place(); // Every frame, to follow the mouse or a scrolling list.
    }

    private void ShowNow()
    {
        isWaiting = false;
        content.Clear();
        if (!source.FillTooltip(content) || content.IsEmpty)
        {
            // Keeps ownership, so a Refresh can show it once there is something, such as a slot filling.
            HideView();
            return;
        }

        if (!view.gameObject.activeSelf) view.gameObject.SetActive(true); // Its UIAppear fades it in.
        else if (appear != null && appear.IsHiding) appear.Play();
        view.Show(content);
        isShowing = true;
        Place();
    }

    private void HideView()
    {
        isShowing = false;
        isWaiting = false;
        if (!view.gameObject.activeSelf) return;
        if (appear != null && appear.isActiveAndEnabled) appear.Hide();
        else view.gameObject.SetActive(false);
    }

    // Turns the view off at once, with no fade: for a stale tooltip left from before the UI was disabled.
    private void ResetView()
    {
        isResetPending = false;
        if (!isShowing && view.gameObject.activeSelf) view.gameObject.SetActive(false);
    }

    private void ClearOwner()
    {
        source = null;
        target = null;
        targetCamera = null;
        isShowing = false;
        isWaiting = false;
    }

    // A destroyed source, or a target that was hidden (a panel closing), takes its tooltip with it.
    private bool IsSourceGone()
    {
        if (source is Object unityObject && unityObject == null) return true;
        return target != null && !target.gameObject.activeInHierarchy;
    }

    private void Place()
    {
        Vector2 size = view.Rect.rect.size;
        Rect bounds = area.rect;
        Vector2 topLeft;
        if (anchor == TooltipAnchor.Pointer && TryGetPointer(out Vector2 pointer)) topLeft = placer.PlaceAtPointer(pointer, size, bounds);
        else if (target != null) topLeft = placer.PlaceBesideTarget(GetTargetRect(), size, bounds);
        else return;
        view.Rect.localPosition = new Vector3(topLeft.x, topLeft.y, 0f);
    }

    private bool TryGetPointer(out Vector2 local)
    {
        local = Vector2.zero;
        Pointer pointer = Pointer.current;
        if (pointer == null) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pointer.position.ReadValue(), UiCamera(rootCanvas), out local);
    }

    // Through screen space, so a target on another canvas (such as the world map) still lines up.
    private Rect GetTargetRect()
    {
        target.GetWorldCorners(corners);
        Vector2 min = ToAreaPoint(corners[0]);
        Vector2 max = ToAreaPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Vector2 ToAreaPoint(Vector3 world)
    {
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(targetCamera, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, UiCamera(rootCanvas), out Vector2 local);
        return local;
    }

    private Camera FindCamera(RectTransform sourceTarget)
    {
        if (sourceTarget == null) return null;
        Canvas canvas = sourceTarget.GetComponentInParent<Canvas>();
        return canvas != null ? UiCamera(canvas.rootCanvas) : null;
    }

    private Camera UiCamera(Canvas canvas) => canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
}
