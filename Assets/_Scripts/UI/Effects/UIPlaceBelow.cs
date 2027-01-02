using UnityEngine;

/// <summary>
/// Keeps another panel tucked against this one, under it or to its right, so it follows when this
/// panel is resized (the mobile chat preview under the minimap, the loot log beside it, as the
/// minimap steps through its sizes or is dragged bigger).
/// </summary>
/// <remarks>
/// Only moves on a size change, never per frame. Put it on the panel that changes size; the follower
/// can live anywhere under the same canvas, even inside another prefab. One follower per component:
/// add it twice for two followers.
/// </remarks>
public class UIPlaceBelow : MonoBehaviour
{
    public enum Side
    {
        Below,
        Right,
    }

    [Tooltip("The panel to keep against this one.")]
    [SerializeField] private RectTransform follower;
    [Tooltip("Below: the follower's top-left corner goes at this panel's bottom-left corner. Right: at its top-right corner.")]
    [SerializeField] private Side side = Side.Below;
    [Tooltip("Nudge from that corner, in UI pixels. Negative y is further down.")]
    [SerializeField] private Vector2 offset = new Vector2(2f, -4f);
    [Tooltip("Also make the follower as wide as this panel (less the x nudge), so their edges line up.")]
    [SerializeField] private bool matchWidth;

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

        rect.GetWorldCorners(corners); // Bottom-left, top-left, top-right, bottom-right.
        Vector2 bottomLeft = followerParent.InverseTransformPoint(corners[0]);
        Vector2 topRight = followerParent.InverseTransformPoint(corners[2]);
        if (matchWidth)
        {
            float width = Mathf.Max(0f, topRight.x - bottomLeft.x - offset.x);
            follower.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        Vector2 corner = side == Side.Below ? bottomLeft : topRight;
        Vector2 topLeft = corner + offset;
        Vector2 size = follower.rect.size;
        Vector2 pivotPoint = topLeft + new Vector2(follower.pivot.x * size.x, (follower.pivot.y - 1f) * size.y);
        follower.localPosition = new Vector3(pivotPoint.x, pivotPoint.y, follower.localPosition.z);
    }
}
