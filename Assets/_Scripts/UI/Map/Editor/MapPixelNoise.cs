/// <summary>
/// Repeatable noise per pixel: the same pixel always gets the same value, so re-baking a map doesn't
/// reshuffle its grain or speckle and only real changes show up.
/// </summary>
public class MapPixelNoise
{
    /// <returns>A value from 0 to 1.</returns>
    public float At(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
