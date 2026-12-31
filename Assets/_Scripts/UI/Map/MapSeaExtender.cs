using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lets a map picture's sea run on past its edges, so on wide screens or at the map's edge there's no
/// visible end to the picture. The picture is drawn larger than the map, and because the texture
/// clamps, everything outside it repeats the picture's own edge pixels: open sea, colour-exact.
/// </summary>
/// <remarks>
/// Needs the picture's outer edge to be plain sea (the baker's padding, with Edge Darkening at 0) and
/// the texture's Wrap Mode on Clamp, as the baker sets it.
/// </remarks>
public class MapSeaExtender
{
    private Vector2 lastContentSize;
    private Vector2 lastViewSize;

    /// <param name="picture">A stretched child of the map content.</param>
    /// <param name="contentSize">The map's size on screen, in UI pixels.</param>
    /// <param name="viewSize">The view's size: the most sea that can ever show past one edge.</param>
    public void Fit(RawImage picture, Vector2 contentSize, Vector2 viewSize)
    {
        if (picture == null || contentSize.x <= 0f || contentSize.y <= 0f) return;
        if (contentSize == lastContentSize && viewSize == lastViewSize) return; // Unchanged: don't rebuild the picture's mesh.
        lastContentSize = contentSize;
        lastViewSize = viewSize;

        RectTransform rect = picture.rectTransform;
        rect.offsetMin = -viewSize;
        rect.offsetMax = viewSize;
        Vector2 uvMargin = new Vector2(viewSize.x / contentSize.x, viewSize.y / contentSize.y);
        picture.uvRect = new Rect(-uvMargin.x, -uvMargin.y, 1f + 2f * uvMargin.x, 1f + 2f * uvMargin.y);
    }
}
