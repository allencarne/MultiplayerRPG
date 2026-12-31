using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows a tooltip while the mouse is over this object or a controller has it selected. Put it next to
/// a component that implements ITooltipSource, which says what the tooltip shows.
/// </summary>
/// <remarks>
/// The mouse places the tooltip by the cursor; controller or keyboard selection places it beside this
/// object. A selection the mouse caused (hover-to-select, or a click) counts as the mouse, so the
/// tooltip still goes when the mouse leaves, even though Unity keeps the object selected.
/// It handles only enter, exit, select and deselect, never clicks: a click handler here could take the
/// click away from a button on a parent.
/// </remarks>
public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private TooltipPresenter presenter;
    [Tooltip("Optional. The ITooltipSource to show. Empty uses the first one on this object.")]
    [SerializeField] private MonoBehaviour source;
    [Tooltip("Place beside this object even for the mouse, such as rows whose buttons the tooltip mustn't cover.")]
    [SerializeField] private bool alwaysBesideTarget;

    private ITooltipSource tooltipSource;
    private RectTransform rect;
    private bool isHovered;
    private bool isNavigationSelected;

    private void Awake()
    {
        rect = transform as RectTransform;
        tooltipSource = source != null ? source as ITooltipSource : GetComponent<ITooltipSource>();
        if (tooltipSource == null) Debug.LogError($"{name}: TooltipTrigger has no ITooltipSource to show.", this);
        if (presenter == null) Debug.LogError($"{name}: TooltipTrigger has no TooltipPresenter.", this);
    }

    private void OnDisable()
    {
        isHovered = false;
        isNavigationSelected = false;
        Hide();
    }

    /// <summary>Re-reads the source while its tooltip shows, for data that changed.</summary>
    public void Refresh()
    {
        if (CanShow()) presenter.Refresh(tooltipSource);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        isNavigationSelected = false;
        Show(alwaysBesideTarget ? TooltipAnchor.Target : TooltipAnchor.Pointer);
    }

    // Moving onto a child, such as a button inside a row, isn't leaving.
    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        isHovered = false;
        if (!isNavigationSelected) Hide();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (isHovered) return; // The mouse selected it, and is already showing the tooltip.
        isNavigationSelected = true;
        Show(TooltipAnchor.Target);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isNavigationSelected = false;
        if (!isHovered) Hide();
    }

    private void Show(TooltipAnchor anchor)
    {
        if (CanShow()) presenter.Show(tooltipSource, rect, anchor);
    }

    private void Hide()
    {
        if (CanShow()) presenter.Hide(tooltipSource);
    }

    private bool CanShow() => presenter != null && tooltipSource != null;
}
