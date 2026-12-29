// Turns fractional amounts per tick into whole points without losing the remainder.
// 0.4 regen per second gives 1 point every 2-3 seconds instead of rounding to 0 forever.
public class ResourceTicker
{
    float buffer;

    public int Add(float amount)
    {
        if (amount <= 0f) return 0;

        buffer += amount;
        int whole = (int)buffer;
        buffer -= whole;
        return whole;
    }
}
