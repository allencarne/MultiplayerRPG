using UnityEngine;

/// <summary>
/// A 64-bit FNV-1a hash that gives the same result in every session and on every machine,
/// unlike GetHashCode or instance ids. Used to tell whether a scene changed since its map was baked.
/// </summary>
public class StableHash
{
    private const ulong OffsetBasis = 14695981039346656037UL;
    private const ulong Prime = 1099511628211UL;
    // Positions are compared to a hundredth of a unit, so float noise doesn't count as a change.
    private const float FloatPrecision = 100f;

    private ulong value = OffsetBasis;

    public ulong Value => value;

    public void Add(int number)
    {
        unchecked
        {
            for (int shift = 0; shift < 32; shift += 8)
            {
                value ^= (byte)(number >> shift);
                value *= Prime;
            }
        }
    }

    public void Add(float number) => Add(Mathf.RoundToInt(number * FloatPrecision));

    public void Add(Vector3 vector)
    {
        Add(vector.x);
        Add(vector.y);
        Add(vector.z);
    }

    public void Add(Color color)
    {
        Add(color.r);
        Add(color.g);
        Add(color.b);
        Add(color.a);
    }

    public void Add(string text)
    {
        if (text == null)
        {
            Add(-1);
            return;
        }
        Add(text.Length);
        for (int i = 0; i < text.Length; i++) Add(text[i]);
    }

    public override string ToString() => value.ToString("x16");
}
