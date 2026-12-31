using UnityEngine;

/// <summary>
/// The sums behind panning and zooming the world map. Zoom is UI pixels per world unit; pan is where
/// the map's centre sits, in UI pixels from the middle of the view.
/// </summary>
public class MapViewMath
{
    /// <summary>The zoom that fits the whole map in the view.</summary>
    public float FitZoom(Vector2 viewSize, Vector2 worldSize)
    {
        if (worldSize.x <= 0f || worldSize.y <= 0f) return 1f;
        return Mathf.Min(viewSize.x / worldSize.x, viewSize.y / worldSize.y);
    }

    /// <summary>
    /// Keeps the map on screen: a side bigger than the view can't be dragged past its edge, and a side
    /// smaller than the view stays centred. This is what lets every corner of the map be reached.
    /// </summary>
    public Vector2 ClampPan(Vector2 pan, Vector2 mapSize, Vector2 viewSize) =>
        new Vector2(ClampAxis(pan.x, mapSize.x, viewSize.x), ClampAxis(pan.y, mapSize.y, viewSize.y));

    /// <summary>The pan that keeps the map point under focus in place while the zoom changes.</summary>
    /// <param name="focus">A point in the view, in UI pixels from its middle, such as the mouse.</param>
    public Vector2 ZoomAbout(Vector2 pan, float oldZoom, float newZoom, Vector2 focus)
    {
        if (oldZoom <= 0f) return pan;
        Vector2 pointOnMap = (focus - pan) / oldZoom;
        return focus - pointOnMap * newZoom;
    }

    /// <summary>The pan that puts a world position in the middle of the view.</summary>
    public Vector2 PanToCenter(Vector2 worldPosition, Rect worldBounds, float zoom) =>
        -(worldPosition - worldBounds.center) * zoom;

    /// <summary>The world position at a point in the view, in UI pixels from its middle.</summary>
    public Vector2 ViewToWorld(Vector2 viewPoint, Vector2 pan, float zoom, Rect worldBounds) =>
        worldBounds.center + (viewPoint - pan) / zoom;

    /// <summary>How visible something is at this zoom: 1 inside the range, fading to 0 over fade on each side.</summary>
    /// <param name="range">Zoom where it's fully shown; a max of 0 means no upper limit.</param>
    public float Visibility(float zoom, Vector2 range, float fade)
    {
        float fromMin = fade > 0f ? Mathf.Clamp01((zoom - range.x) / fade + 1f) : (zoom >= range.x ? 1f : 0f);
        if (range.y <= 0f) return fromMin;
        float fromMax = fade > 0f ? Mathf.Clamp01((range.y - zoom) / fade + 1f) : (zoom <= range.y ? 1f : 0f);
        return Mathf.Min(fromMin, fromMax);
    }

    private float ClampAxis(float pan, float mapSize, float viewSize)
    {
        if (mapSize <= viewSize) return 0f;
        float limit = (mapSize - viewSize) * 0.5f;
        return Mathf.Clamp(pan, -limit, limit);
    }
}
