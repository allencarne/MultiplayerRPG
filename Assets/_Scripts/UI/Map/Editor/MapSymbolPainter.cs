using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Paints map symbols into the picture where features stand: leafy canopies for trees, faceted stones
/// for rocks and ridged roofs for buildings, each with a small shadow and a dark outline. Hard-edged
/// pixels only, so they sit with the pixel art. Painted before styling, so they get the same paper look.
/// </summary>
public class MapSymbolPainter
{
    private const float OutlinePixels = 1.1f;
    // The light comes from the top-left, as on most maps.
    private const float LightX = -0.6f;
    private const float LightY = 0.8f;

    // Used when a map asset saved before these colours existed reads them back as transparent.
    private readonly Color fallbackTree = new Color(0.30f, 0.50f, 0.25f);
    private readonly Color fallbackRock = new Color(0.60f, 0.57f, 0.52f);
    private readonly Color fallbackRoof = new Color(0.66f, 0.40f, 0.27f);
    private readonly List<MapSymbol> ordered = new List<MapSymbol>();
    private readonly MapPixelNoise noise = new MapPixelNoise();

    private Color32[] colors;
    private bool[] isSea;
    private int width;
    private int height;

    /// <param name="bounds">The world area the picture covers.</param>
    public void Paint(Color32[] pictureColors, bool[] seaMask, int pictureWidth, int pictureHeight,
        Rect bounds, int pixelsPerUnit, IReadOnlyList<MapSymbol> symbols, MapStyle style)
    {
        colors = pictureColors;
        isSea = seaMask;
        width = pictureWidth;
        height = pictureHeight;
        ordered.Clear();
        ordered.AddRange(symbols);
        // Back to front: things higher up the map are further away, so nearer ones overlap them.
        ordered.Sort((a, b) => b.Center.y.CompareTo(a.Center.y));

        foreach (MapSymbol symbol in ordered)
        {
            Vector2 center = (symbol.Center - bounds.min) * pixelsPerUnit;
            Vector2 radius = symbol.Size * 0.5f * pixelsPerUnit;
            if (radius.x < 1f || radius.y < 1f) continue;
            if (style.SymbolShadow > 0f) PaintShadow(center, radius, symbol.Look, style.SymbolShadow);
            switch (symbol.Look)
            {
                case MapFeatureLook.Tree: PaintBlob(center, radius, Pick(style.TreeColor, fallbackTree), 7, 0.1f, 0f, 0.1f); break;
                case MapFeatureLook.Rock: PaintBlob(center, radius, Pick(style.RockColor, fallbackRock), 5, 0.12f, 0.07f, 0.03f); break;
                case MapFeatureLook.Building: PaintRoof(center, radius, Pick(style.RoofColor, fallbackRoof)); break;
            }
        }
    }

    private Color Pick(Color chosen, Color fallback) => chosen.a > 0f ? chosen : fallback;

    private void PaintShadow(Vector2 center, Vector2 radius, MapFeatureLook look, float darkness)
    {
        Vector2 offset = new Vector2(radius.x * 0.25f, -radius.y * 0.35f);
        ForEachPixel(center + offset, radius, (x, y, nx, ny) =>
        {
            bool inside = look == MapFeatureLook.Building ? Mathf.Abs(nx) <= 1f && Mathf.Abs(ny) <= 1f : nx * nx + ny * ny <= 1f;
            if (!inside) return;
            int i = y * width + x;
            colors[i] = Color.Lerp(colors[i], Color.black, darkness);
        });
    }

    /// <param name="lobes">Bumps around the edge: many small ones read as leaves, few as stone.</param>
    /// <param name="facets">A second, coarser wobble that gives rocks flat-ish faces.</param>
    /// <param name="speckle">Random light and dark pixels inside, like leaves or grit.</param>
    private void PaintBlob(Vector2 center, Vector2 radius, Color baseColor, int lobes, float lump, float facets, float speckle)
    {
        float phase = noise.At(Mathf.RoundToInt(center.x), Mathf.RoundToInt(center.y)) * Mathf.PI * 2f;
        float outline = OutlinePixels / Mathf.Min(radius.x, radius.y);
        ForEachPixel(center, radius * (1f + lump + facets), (x, y, nx, ny) =>
        {
            float px = nx * (1f + lump + facets);
            float py = ny * (1f + lump + facets);
            float angle = Mathf.Atan2(py, px);
            float edge = 1f + lump * Mathf.Sin(angle * lobes + phase) + facets * Mathf.Sin(angle * 3f + phase * 2f);
            float distance = Mathf.Sqrt(px * px + py * py);
            if (distance > edge) return;
            Color color = distance > edge - outline ? baseColor * 0.45f : Shade(baseColor, px, py, distance / edge);
            color *= 1f + (noise.At(x, y) - 0.5f) * 2f * speckle;
            Set(x, y, color);
        });
    }

    // Lit on the side facing the light, darker on the far side, so a flat blob reads as round.
    private Color Shade(Color baseColor, float px, float py, float depth)
    {
        float facing = (px * LightX + py * LightY) * depth;
        if (facing > 0.35f) return baseColor * 1.22f;
        if (facing < -0.3f) return baseColor * 0.78f;
        return baseColor;
    }

    // A two-sided roof: a light ridge across the middle, the near slope a little darker.
    private void PaintRoof(Vector2 center, Vector2 radius, Color baseColor)
    {
        float ridge = 1.2f / radius.y;
        float outlineX = OutlinePixels / radius.x;
        float outlineY = OutlinePixels / radius.y;
        ForEachPixel(center, radius, (x, y, nx, ny) =>
        {
            if (Mathf.Abs(nx) > 1f || Mathf.Abs(ny) > 1f) return;
            Color color;
            if (Mathf.Abs(nx) > 1f - outlineX || Mathf.Abs(ny) > 1f - outlineY) color = baseColor * 0.45f;
            else if (Mathf.Abs(ny) < ridge) color = baseColor * 1.25f;
            else color = ny > 0f ? baseColor * 1.08f : baseColor * 0.85f;
            Set(x, y, color);
        });
    }

    private void Set(int x, int y, Color color)
    {
        int i = y * width + x;
        color.a = 1f;
        colors[i] = color;
        isSea[i] = false;
    }

    /// <summary>Visits every pixel in the box around an ellipse, passing its position scaled so the ellipse edge is 1.</summary>
    private void ForEachPixel(Vector2 center, Vector2 radius, System.Action<int, int, float, float> visit)
    {
        int xMin = Mathf.Max(0, Mathf.FloorToInt(center.x - radius.x));
        int xMax = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + radius.x));
        int yMin = Mathf.Max(0, Mathf.FloorToInt(center.y - radius.y));
        int yMax = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + radius.y));
        for (int y = yMin; y <= yMax; y++)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                visit(x, y, (x + 0.5f - center.x) / radius.x, (y + 0.5f - center.y) / radius.y);
            }
        }
    }

}
