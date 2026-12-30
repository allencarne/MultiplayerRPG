using UnityEngine;

/// <summary>
/// Turns the overhead render into a map picture: calmer colours leaning toward a paper tone, an inked
/// coastline, lighter shallows with a wave line, fine paper grain and darkened outer edges.
/// Works pixel by pixel, so pixel art stays crisp.
/// </summary>
public class MapPictureStyler
{
    // Chamfer distances: 3 per straight step, 4 per diagonal, about 3 per pixel.
    private const int StraightStep = 3;
    private const int DiagonalStep = 4;
    private const float GrainScale = 0.012f;
    private const float EdgeFraction = 0.06f;

    /// <param name="colors">The render, bottom row first. Changed in place.</param>
    /// <param name="isSea">True where nothing was drawn.</param>
    /// <param name="pixelsPerUnit">To turn the shallow width from world units into pixels.</param>
    public void Apply(Color32[] colors, bool[] isSea, int width, int height, MapStyle style, int pixelsPerUnit)
    {
        float shallowPixels = style.ShallowWidth * pixelsPerUnit;
        int[] distance = GetDistanceToLand(isSea, width, height, Mathf.CeilToInt(shallowPixels) + 2);
        float edgePixels = Mathf.Max(1f, Mathf.Min(width, height) * EdgeFraction);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                Color color = colors[i];
                color = isSea[i] ? StyleSea(color, distance[i] / (float)StraightStep, shallowPixels, style) : StyleLand(color, style);
                color = AddPaper(color, x, y, width, height, edgePixels, style);
                colors[i] = color;
            }
        }
    }

    private Color StyleLand(Color color, MapStyle style)
    {
        float gray = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
        color = Color.Lerp(new Color(gray, gray, gray), color, style.Saturation);
        return Color.Lerp(color, color * style.PaperTint, style.PaperTintAmount * 2f);
    }

    private Color StyleSea(Color color, float pixelsFromLand, float shallowPixels, MapStyle style)
    {
        if (pixelsFromLand <= style.CoastlineWidth) return Color.Lerp(color, style.Coastline, style.Coastline.a);
        if (shallowPixels > 0f && pixelsFromLand < shallowPixels)
        {
            float nearness = 1f - pixelsFromLand / shallowPixels;
            color = Color.Lerp(color, style.ShallowWater, nearness * nearness);
            if (style.WaveLine && Mathf.Abs(pixelsFromLand - shallowPixels * 0.55f) < 0.5f) color = Color.Lerp(color, Color.white, 0.35f);
        }
        return Color.Lerp(color, color * style.PaperTint, style.PaperTintAmount);
    }

    private Color AddPaper(Color color, int x, int y, int width, int height, float edgePixels, MapStyle style)
    {
        float speckle = (Hash01(x, y) - 0.5f) * 2f * style.Grain;
        float blotch = (Mathf.PerlinNoise(x * GrainScale, y * GrainScale) - 0.5f) * style.Grain * 1.5f;
        float fromEdge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y)) / edgePixels;
        float edge = Mathf.Lerp(1f - style.EdgeDarkening, 1f, Mathf.SmoothStep(0f, 1f, fromEdge));
        float shade = (1f + speckle + blotch) * edge;
        return new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
    }

    // Same value for the same pixel every bake, so re-baking doesn't reshuffle the grain.
    private float Hash01(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }

    /// <summary>Approximate distance from each sea pixel to the nearest land, in thirds of a pixel; capped.</summary>
    private int[] GetDistanceToLand(bool[] isSea, int width, int height, int capPixels)
    {
        int cap = capPixels * StraightStep;
        int[] distance = new int[isSea.Length];
        for (int i = 0; i < distance.Length; i++) distance[i] = isSea[i] ? cap : 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++) Relax(distance, width, height, x, y, -1, -1, 0, -1, 1, -1, -1, 0);
        }
        for (int y = height - 1; y >= 0; y--)
        {
            for (int x = width - 1; x >= 0; x--) Relax(distance, width, height, x, y, 1, 1, 0, 1, -1, 1, 1, 0);
        }
        return distance;
    }

    // Takes the shortest route through the already-visited neighbours: two diagonals, then two straights.
    private void Relax(int[] distance, int width, int height, int x, int y, int ax, int ay, int bx, int by, int cx, int cy, int dx, int dy)
    {
        int i = y * width + x;
        if (distance[i] == 0) return;
        int best = distance[i];
        best = Mathf.Min(best, At(distance, width, height, x + ax, y + ay) + DiagonalStep);
        best = Mathf.Min(best, At(distance, width, height, x + cx, y + cy) + DiagonalStep);
        best = Mathf.Min(best, At(distance, width, height, x + bx, y + by) + StraightStep);
        best = Mathf.Min(best, At(distance, width, height, x + dx, y + dy) + StraightStep);
        distance[i] = best;
    }

    private int At(int[] distance, int width, int height, int x, int y) =>
        x < 0 || y < 0 || x >= width || y >= height ? int.MaxValue / 2 : distance[y * width + x];
}
