using UnityEngine;

/// <summary>
/// Guesses which motion role an older, hand-tuned animation was meant to be, from its shape:
/// how it grows, which way it slides and whether it fades. Part of the one-time role assigner.
/// </summary>
public class UIMotionRoleMatcher
{
    private const float Tolerance = 0.01f;
    private const float PopMaxScale = 0.5f;
    private const float WindowMinScale = 0.85f;
    private const float WindowMaxSlide = 10f;
    // Cascades with children further apart than this read as rows; tighter ones as slots popping in.
    private const float RowsMinInterval = 0.045f;

    /// <returns>False when the shape fits no role; leave that one as Custom.</returns>
    public bool TryMatchEntrance(Vector2 fromOffset, float fromScale, bool fades, out UIEntranceRole role, out UISlideFrom slideFrom)
    {
        role = UIEntranceRole.Custom;
        slideFrom = GetSlideFrom(fromOffset);
        bool hasSlide = slideFrom != UISlideFrom.None;
        bool isDiagonal = Mathf.Abs(fromOffset.x) > Tolerance && Mathf.Abs(fromOffset.y) > Tolerance;
        bool isVertical = slideFrom == UISlideFrom.Below || slideFrom == UISlideFrom.Above;
        bool isFullSize = Mathf.Abs(fromScale - 1f) <= Tolerance;
        if (isDiagonal) return false;

        if (fromScale < PopMaxScale && !hasSlide) role = UIEntranceRole.Pop;
        else if (fromScale >= WindowMinScale && fromScale < 1f - Tolerance && (!hasSlide || (isVertical && fromOffset.magnitude <= WindowMaxSlide))) role = UIEntranceRole.Window;
        else if (isFullSize && isVertical) role = UIEntranceRole.Page;
        else if (isFullSize && hasSlide) role = UIEntranceRole.Row;
        else if (isFullSize && fades) role = UIEntranceRole.Fade;
        return role != UIEntranceRole.Custom;
    }

    public UICascadeRole MatchCascade(float interval) => interval >= RowsMinInterval ? UICascadeRole.Rows : UICascadeRole.Slots;

    private UISlideFrom GetSlideFrom(Vector2 fromOffset)
    {
        if (fromOffset.y < -Tolerance) return UISlideFrom.Below;
        if (fromOffset.y > Tolerance) return UISlideFrom.Above;
        if (fromOffset.x < -Tolerance) return UISlideFrom.Left;
        if (fromOffset.x > Tolerance) return UISlideFrom.Right;
        return UISlideFrom.None;
    }
}
