using System.Globalization;
using UnityEngine;

/// <summary>
/// The maths of resizing a window from one corner: the size a drag asks for, the caps it's held to,
/// and where the window moves so its opposite corner stays put. Sizes are in the parent's UI pixels.
/// </summary>
public class UIResizeRules
{
    private const char SizeSeparator = ',';

    /// <summary>A corner as a point in the window: (0, 0) bottom-left to (1, 1) top-right.</summary>
    public Vector2 ToPoint(UIResizeCorner corner)
    {
        switch (corner)
        {
            case UIResizeCorner.TopLeft: return new Vector2(0f, 1f);
            case UIResizeCorner.TopRight: return new Vector2(1f, 1f);
            case UIResizeCorner.BottomLeft: return new Vector2(0f, 0f);
            default: return new Vector2(1f, 0f);
        }
    }

    /// <summary>The size a drag asks for: dragging the grip away from the window grows it.</summary>
    /// <param name="drag">How far the pointer moved since the drag began.</param>
    public Vector2 SizeFromDrag(Vector2 startSize, Vector2 drag, UIResizeCorner grip)
    {
        Vector2 outward = ToPoint(grip) * 2f - Vector2.one;
        return startSize + Vector2.Scale(drag, outward);
    }

    /// <summary>
    /// Holds a size between min and max, and inside room (the space to the parent's edges). When
    /// there's less room than min, min wins: the window may poke out, but it never shrinks too far.
    /// </summary>
    public Vector2 ClampSize(Vector2 size, Vector2 min, Vector2 max, Vector2 room)
    {
        return new Vector2(Clamp(size.x, min.x, max.x, room.x), Clamp(size.y, min.y, max.y, room.y));
    }

    /// <summary>The space from the fixed corner to the parent's edges, in the direction the grip grows.</summary>
    /// <param name="fixedCorner">The fixed corner's position in the parent's space.</param>
    public Vector2 RoomToGrow(Rect parent, Vector2 fixedCorner, UIResizeCorner grip)
    {
        Vector2 point = ToPoint(grip);
        float x = point.x > 0.5f ? parent.xMax - fixedCorner.x : fixedCorner.x - parent.xMin;
        float y = point.y > 0.5f ? parent.yMax - fixedCorner.y : fixedCorner.y - parent.yMin;
        return new Vector2(Mathf.Max(0f, x), Mathf.Max(0f, y));
    }

    /// <summary>The anchored position after a size change that keeps the corner opposite the grip where it was.</summary>
    public Vector2 PositionKeepingFixedCorner(Vector2 position, Vector2 pivot, UIResizeCorner grip, Vector2 oldSize, Vector2 newSize)
    {
        Vector2 fixedPoint = Vector2.one - ToPoint(grip);
        return position + Vector2.Scale(fixedPoint - pivot, oldSize - newSize);
    }

    public string FormatSize(Vector2 size)
    {
        return size.x.ToString("0.##", CultureInfo.InvariantCulture) + SizeSeparator + size.y.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <returns>False for no save or a damaged one, which then reads as the window's default size.</returns>
    public bool TryParseSize(string text, out Vector2 size)
    {
        size = Vector2.zero;
        if (string.IsNullOrEmpty(text)) return false;
        string[] parts = text.Split(SizeSeparator);
        if (parts.Length != 2) return false;
        bool isValid = TryParsePositive(parts[0], out float width) & TryParsePositive(parts[1], out float height);
        if (isValid) size = new Vector2(width, height);
        return isValid;
    }

    private float Clamp(float value, float min, float max, float room)
    {
        float cap = Mathf.Max(min, Mathf.Min(max, room));
        return Mathf.Clamp(value, min, cap);
    }

    private bool TryParsePositive(string text, out float value)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0f && !float.IsInfinity(value);
    }
}
