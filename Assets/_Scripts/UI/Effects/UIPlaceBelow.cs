using UnityEngine;

/// <summary>
/// Keeps another panel tucked under this one, so it follows when this panel is resized (the mobile
/// chat preview under the minimap as the minimap steps through its sizes or is dragged bigger).
/// </summary>
/// <remarks>
/// Only moves on a size change, never per frame. Put it on the panel that changes size; the follower
/// can live anywhere under the same canvas, even inside another prefab.
/// </remarks>
public class UIPlaceBelow : MonoBehaviour
{
    [Tooltip("The panel kept under this one. Its top-left corner is placed at this panel's bottom-left corner.")]
    [SerializeField] private RectTransform follower;
    [Tooltip("Nudge from this panel's bottom-left corner, in UI pixels. Negative y is further down.")]
    [SerializeField] private Vector2 offset = new Vector2(2f, -4f);

    private readonly Vector3[] corners = new Vector3[4];
    private RectTransform rect;

    private void Awake()
    {
        rect = (RectTransform)transform;
        if (follower == null) Debug.LogWarning($"{name}: UIPlaceBelow has no Follower to place.", this);
    }

    private void OnEnable() => Place();

    private void OnRectTransformDimensionsChange() => Place();

    public void Place()
    {
        if (follower == null || !(follower.parent is RectTransform followerParent)) return;
        if (rect == null) rect = (RectTransform)transform;

        rect.GetWorldCorners(corners); // 0 is the bottom-left corner.
        Vector2 topLeft = (Vector2)followerParent.InverseTransformPoint(corners[0]) + offset;
        Vector2 size = follower.rect.size;
        Vector2 pivotPoint = topLeft + new Vector2(follower.pivot.x * size.x, (follower.pivot.y - 1f) * size.y);
        follower.localPosition = new Vector3(pivotPoint.x, pivotPoint.y, follower.localPosition.z);
    }
}
