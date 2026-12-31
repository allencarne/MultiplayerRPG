using UnityEngine;

/// <summary>
/// Works out where a tooltip goes so it stays fully on screen: beside the mouse, or beside the
/// selected object for a controller. It tries the preferred side, flips to the other side if that
/// would leave the screen, then clamps inside the edges.
/// </summary>
/// <remarks>
/// All positions are in the tooltip's parent space (UI pixels, y up), and the result is the
/// tooltip's top-left corner, rounded to whole pixels so pixel art never sits between pixels.
/// No Unity objects are used, so the math can be tested without a scene.
/// </remarks>
public class TooltipPlacer
{
    private readonly Vector2 pointerOffset;
    private readonly float targetGap;
    private readonly float edgePadding;

    /// <param name="pointerOffset">How far right and down from the cursor the tooltip starts, clearing the cursor's art.</param>
    /// <param name="targetGap">Space between a selected object and the tooltip beside it.</param>
    /// <param name="edgePadding">Space kept between the tooltip and the screen's edges.</param>
    public TooltipPlacer(Vector2 pointerOffset, float targetGap, float edgePadding)
    {
        this.pointerOffset = pointerOffset;
        this.targetGap = targetGap;
        this.edgePadding = edgePadding;
    }

    /// <summary>Below and to the right of the cursor; above or to the left when there's no room.</summary>
    public Vector2 PlaceAtPointer(Vector2 pointer, Vector2 size, Rect bounds)
    {
        Rect safe = Shrink(bounds);

        float left = pointer.x + pointerOffset.x;
        if (left + size.x > safe.xMax) left = pointer.x - pointerOffset.x - size.x;

        float top = pointer.y - pointerOffset.y;
        if (top - size.y < safe.yMin) top = pointer.y + pointerOffset.y + size.y;

        return Clamp(left, top, size, safe);
    }

    /// <summary>To the right of the target with tops level; to the left when there's no room.</summary>
    public Vector2 PlaceBesideTarget(Rect target, Vector2 size, Rect bounds)
    {
        Rect safe = Shrink(bounds);

        float rightSide = target.xMax + targetGap;
        float leftSide = target.xMin - targetGap - size.x;
        bool fitsRight = rightSide + size.x <= safe.xMax;
        bool fitsLeft = leftSide >= safe.xMin;
        // When neither side fits, the side with more room hides less of the tooltip.
        bool useRight = fitsRight || (!fitsLeft && safe.xMax - target.xMax >= target.xMin - safe.xMin);

        return Clamp(useRight ? rightSide : leftSide, target.yMax, size, safe);
    }

    // Keeps the top-left corner on screen even when the tooltip is bigger than the screen.
    private Vector2 Clamp(float left, float top, Vector2 size, Rect safe)
    {
        left = Mathf.Max(Mathf.Min(left, safe.xMax - size.x), safe.xMin);
        top = Mathf.Min(Mathf.Max(top, safe.yMin + size.y), safe.yMax);
        return new Vector2(Mathf.Round(left), Mathf.Round(top));
    }

    private Rect Shrink(Rect bounds)
    {
        return Rect.MinMaxRect(bounds.xMin + edgePadding, bounds.yMin + edgePadding,
            bounds.xMax - edgePadding, bounds.yMax - edgePadding);
    }
}
