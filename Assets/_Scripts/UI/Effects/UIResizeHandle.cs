using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A corner grip that resizes a window by dragging, between a min and max size and never past the
/// edge of its parent. The opposite corner stays put. Double-click the grip to go back to the default
/// size. The size is saved on this computer, so it's the same next time.
/// </summary>
/// <remarks>
/// Put it on a small raycast-target graphic in the window's corner, drawn above the window's other
/// parts so it gets the drag first. The default size is the window's size in the prefab.
/// </remarks>
public class UIResizeHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    private const string SaveKeyPrefix = "UISize_";

    [SerializeField] private RectTransform target;
    [Tooltip("The corner this grip sits on. The opposite corner stays where it is.")]
    [SerializeField] private UIResizeCorner corner = UIResizeCorner.BottomRight;
    [SerializeField] private Vector2 minSize = new Vector2(80f, 50f);
    [SerializeField] private Vector2 maxSize = new Vector2(300f, 200f);

    [Tooltip("The size is saved under this. Empty = not saved. Keep it unique per window.")]
    [SerializeField] private string saveKey;

    [Header("Look")]
    [Tooltip("Optional: the grip's mark, faint until hovered or dragged.")]
    [SerializeField] private CanvasGroup mark;
    [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.4f;
    [SerializeField, Range(0f, 1f)] private float activeAlpha = 1f;

    private readonly UIResizeRules rules = new UIResizeRules();
    private RectTransform parent;
    private Vector2 defaultSize;
    private Vector2 dragStartSize;
    private Vector2 dragStartPointer;
    private bool hasDefaultSize;
    private bool isDragging;
    private bool isHovered;

    /// <summary>Raised with the new size whenever the window's size changes.</summary>
    public event Action<Vector2> Resized;

    public Vector2 MinSize => minSize;
    public Vector2 MaxSize => maxSize;

    private void Awake()
    {
        if (target == null)
        {
            Debug.LogError($"{name}: UIResizeHandle has no Target window to resize.", this);
            enabled = false;
            return;
        }
        parent = target.parent as RectTransform;
        RememberDefaultSize();
        ShowMark();
    }

    private void Start() => LoadSavedSize();

    /// <summary>Back to the size the window has in its prefab, and forgets the saved size.</summary>
    public void ResetSize()
    {
        if (target == null) return;
        if (HasSaveKey()) PlayerPrefs.DeleteKey(SaveKeyPrefix + saveKey);
        ApplySize(defaultSize);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (target == null || !TryGetPointer(eventData, out dragStartPointer)) return;
        dragStartSize = target.rect.size;
        isDragging = true;
        ShowMark();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !TryGetPointer(eventData, out Vector2 pointer)) return;
        // Measured from where the drag began, so a capped size doesn't make the grip drift from the pointer.
        ApplySize(rules.SizeFromDrag(dragStartSize, pointer - dragStartPointer, corner));
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;
        ShowMark();
        SaveSize();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && eventData.clickCount >= 2 && !eventData.dragging) ResetSize();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        ShowMark();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        ShowMark();
    }

    private void RememberDefaultSize()
    {
        if (hasDefaultSize) return;
        defaultSize = target.rect.size;
        hasDefaultSize = true;
    }

    private void LoadSavedSize()
    {
        if (target == null || !HasSaveKey()) return;
        if (rules.TryParseSize(PlayerPrefs.GetString(SaveKeyPrefix + saveKey, string.Empty), out Vector2 saved)) ApplySize(saved);
    }

    private void SaveSize()
    {
        if (!HasSaveKey()) return;
        PlayerPrefs.SetString(SaveKeyPrefix + saveKey, rules.FormatSize(target.rect.size));
        PlayerPrefs.Save();
    }

    private void ApplySize(Vector2 wanted)
    {
        Vector2 oldSize = target.rect.size;
        Vector2 size = rules.ClampSize(wanted, minSize, maxSize, RoomToGrow(oldSize));
        if (size == oldSize) return;

        target.anchoredPosition = rules.PositionKeepingFixedCorner(target.anchoredPosition, target.pivot, corner, oldSize, size);
        // sizeDelta grows the rect by the same amount whatever the anchors are, stretched or not.
        target.sizeDelta += size - oldSize;
        Resized?.Invoke(size);
    }

    private Vector2 RoomToGrow(Vector2 size)
    {
        if (parent == null) return maxSize;
        Vector2 fixedPoint = Vector2.one - rules.ToPoint(corner);
        Vector2 fixedCorner = (Vector2)target.localPosition + Vector2.Scale(fixedPoint - target.pivot, size);
        return rules.RoomToGrow(parent.rect, fixedCorner, corner);
    }

    // The pointer in the parent's space, where the window's size and position are measured.
    private bool TryGetPointer(PointerEventData eventData, out Vector2 pointer)
    {
        RectTransform space = parent != null ? parent : target;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(space, eventData.position, eventData.pressEventCamera, out pointer);
    }

    private void ShowMark()
    {
        if (mark != null) mark.alpha = isDragging || isHovered ? activeAlpha : idleAlpha;
    }

    private bool HasSaveKey() => !string.IsNullOrEmpty(saveKey);
}
