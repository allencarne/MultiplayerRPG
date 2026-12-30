using System;

/// <summary>
/// Points the player has assigned in the Attribute panel but not applied yet. Client-side only:
/// nothing changes until Apply sends them to the server, which checks them again.
/// </summary>
public class AttributeAllocation
{
    private readonly int[] pending = new int[Enum.GetValues(typeof(StatType)).Length];

    public int TotalPending { get; private set; }

    public int GetPending(StatType stat) => pending[(int)stat];

    public int GetRemaining(int availablePoints) => Math.Max(availablePoints - TotalPending, 0);

    public bool TryAdd(StatType stat, int availablePoints)
    {
        if (TotalPending >= availablePoints) return false;
        pending[(int)stat]++;
        TotalPending++;
        return true;
    }

    public bool TryRemove(StatType stat)
    {
        if (pending[(int)stat] == 0) return false;
        pending[(int)stat]--;
        TotalPending--;
        return true;
    }

    public void Clear()
    {
        Array.Clear(pending, 0, pending.Length);
        TotalPending = 0;
    }

    /// <summary>
    /// Clears the plan if the player now has fewer points than it uses, for example after the
    /// server refused a spend. Trimming it instead would mean guessing which points to drop.
    /// </summary>
    /// <returns>True if it was cleared.</returns>
    public bool ClearIfOver(int availablePoints)
    {
        if (TotalPending <= availablePoints) return false;
        Clear();
        return true;
    }
}
