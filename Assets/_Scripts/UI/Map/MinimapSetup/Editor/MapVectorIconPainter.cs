using UnityEngine;

/// <summary>
/// Paints smooth, anti-aliased map icons (not pixel art) as white shapes on transparent pixels, so an
/// Image's colour tints them: a dot with a dark rim for players, a ring for events, and the minimap's
/// strip buttons. Each pixel's coverage comes from its distance to the shape's edge.
/// </summary>
public class MapVectorIconPainter
{
    private readonly Color rim = new Color(0.08f, 0.07f, 0.06f, 1f);

    /// <summary>A filled circle with a thin dark rim, so a tinted dot stands out on any ground.</summary>
    public Texture2D Dot(int size)
    {
        return Paint(size, (x, y, half) =>
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            float outer = Coverage(half * 0.96f - distance);
            float fill = Coverage(half * 0.78f - distance);
            return Blend(new Color(rim.r, rim.g, rim.b, outer), Color.white, fill);
        });
    }

    /// <param name="thickness">The ring's width as a fraction of its radius.</param>
    public Texture2D Ring(int size, float thickness)
    {
        return Paint(size, (x, y, half) =>
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            float outerEdge = half * 0.96f;
            float innerEdge = outerEdge * (1f - thickness);
            return new Color(1f, 1f, 1f, Mathf.Min(Coverage(outerEdge - distance), Coverage(distance - innerEdge)));
        });
    }

    public Texture2D Plus(int size) => Paint(size, (x, y, half) => White(Mathf.Max(Bar(x, y, half), Bar(y, x, half))));

    public Texture2D Minus(int size) => Paint(size, (x, y, half) => White(Bar(x, y, half)));

    /// <summary>A target: a ring with a dot in the middle and four ticks, for "back to me".</summary>
    public Texture2D Locate(int size)
    {
        return Paint(size, (x, y, half) =>
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            float ring = Mathf.Min(Coverage(half * 0.62f - distance), Coverage(distance - half * 0.46f));
            float dot = Coverage(half * 0.2f - distance);
            float ticks = Mathf.Max(Tick(x, y, half), Tick(y, x, half));
            return White(Mathf.Max(ring, Mathf.Max(dot, ticks)));
        });
    }

    /// <summary>A folded paper map: three panels, alternately shaded.</summary>
    public Texture2D FoldedMap(int size)
    {
        return Paint(size, (x, y, half) =>
        {
            float width = half * 0.86f;
            float panel = width * 2f / 3f;
            int index = Mathf.Clamp(Mathf.FloorToInt((x + width) / panel), 0, 2);
            float skew = (index % 2 == 0 ? 1f : -1f) * half * 0.1f;
            float top = half * 0.7f + (x + width - index * panel) / panel * skew;
            float inside = Mathf.Min(Coverage(width - Mathf.Abs(x)), Coverage(top - Mathf.Abs(y)));
            float shade = index == 1 ? 0.72f : 1f;
            return new Color(shade, shade, shade, inside);
        });
    }

    private float Bar(float along, float across, float half) =>
        Mathf.Min(Coverage(half * 0.8f - Mathf.Abs(along)), Coverage(half * 0.17f - Mathf.Abs(across)));

    private float Tick(float along, float across, float half)
    {
        float distanceOut = Mathf.Abs(along);
        return Mathf.Min(Mathf.Min(Coverage(half * 0.92f - distanceOut), Coverage(distanceOut - half * 0.5f)),
            Coverage(half * 0.08f - Mathf.Abs(across)));
    }

    private Color White(float alpha) => new Color(1f, 1f, 1f, alpha);

    // Over-blends top onto bottom by the top's coverage, keeping the union's alpha.
    private Color Blend(Color bottom, Color top, float topAlpha)
    {
        Color color = Color.Lerp(bottom, top, topAlpha);
        color.a = Mathf.Max(bottom.a, topAlpha);
        return color;
    }

    // Distance inside the edge in pixels, to coverage: half a pixel either side fades smoothly.
    private float Coverage(float pixelsInside) => Mathf.Clamp01(pixelsInside + 0.5f);

    private Texture2D Paint(int size, System.Func<float, float, float, Color> shade)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = shade(x + 0.5f - half, y + 0.5f - half, half);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
