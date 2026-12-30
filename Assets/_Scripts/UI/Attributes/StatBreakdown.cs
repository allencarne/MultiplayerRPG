/// <summary>One stat's numbers, split by where they come from, for display.</summary>
public readonly struct StatBreakdown
{
    public readonly float Total;
    public readonly float Base;
    public readonly float GearFlat;
    public readonly float GearPercent;
    public readonly float BuffFlat;
    public readonly float BuffPercent;
    public readonly float DebuffFlat;
    public readonly float DebuffPercent;

    public StatBreakdown(float total, float baseValue, float gearFlat, float gearPercent, float buffFlat,
        float buffPercent, float debuffFlat, float debuffPercent)
    {
        Total = total;
        Base = baseValue;
        GearFlat = gearFlat;
        GearPercent = gearPercent;
        BuffFlat = buffFlat;
        BuffPercent = buffPercent;
        DebuffFlat = debuffFlat;
        DebuffPercent = debuffPercent;
    }

    /// <summary>Reads the character's current values. Works on clients: it only reads synced state.</summary>
    public StatBreakdown(CharacterStats stats, StatType stat) : this(
        stats.GetTotalValue(stat),
        stats.GetBaseValue(stat),
        stats.GetModifier(stat, ModSource.Equipment),
        stats.GetPercentModifier(stat, ModSource.Equipment),
        stats.GetModifier(stat, ModSource.Buff),
        stats.GetPercentModifier(stat, ModSource.Buff),
        stats.GetModifier(stat, ModSource.Debuff),
        stats.GetPercentModifier(stat, ModSource.Debuff))
    {
    }
}
