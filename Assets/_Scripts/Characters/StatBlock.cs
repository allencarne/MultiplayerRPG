using System;
using System.Collections.Generic;

// Holds base values and modifiers for every StatType and works out the totals.
// Plain C# (not a MonoBehaviour) so the rules stay separate from networking.
public class StatBlock
{
    public const float MinSpeed = 0.2f;

    // Arrays are indexed by (int)StatType, so StatType values must stay contiguous from 0.
    readonly float[] baseValues;
    readonly float[] flatTotals;
    readonly float[] percentTotals;
    readonly float[] totals;
    readonly List<StatModifier> modifiers = new List<StatModifier>();

    public event Action<StatType> StatChanged;

    public IReadOnlyList<StatModifier> Modifiers => modifiers;

    public StatBlock()
    {
        int statCount = Enum.GetValues(typeof(StatType)).Length;
        baseValues = new float[statCount];
        flatTotals = new float[statCount];
        percentTotals = new float[statCount];
        totals = new float[statCount];

        for (int i = 0; i < statCount; i++)
        {
            totals[i] = ComputeTotal((StatType)i, 0f, 0f, 0f);
        }
    }

    public float GetBase(StatType stat) => baseValues[(int)stat];

    public float GetTotal(StatType stat) => totals[(int)stat];

    public void SetBase(StatType stat, float value)
    {
        int i = (int)stat;
        if (baseValues[i] == value) return;

        baseValues[i] = value;
        Recalculate(stat);
    }

    public void AddModifier(StatModifier modifier)
    {
        modifiers.Add(modifier);
        Recalculate(modifier.statType);
    }

    // Removes one matching modifier, so stacked identical buffs come off one at a time.
    public bool RemoveModifier(StatModifier modifier)
    {
        if (!modifiers.Remove(modifier)) return false;

        Recalculate(modifier.statType);
        return true;
    }

    public void ClearModifiers()
    {
        modifiers.Clear();

        for (int i = 0; i < totals.Length; i++)
        {
            Recalculate((StatType)i);
        }
    }

    public float GetFlat(StatType stat, ModSource? source = null)
    {
        if (source == null) return flatTotals[(int)stat];
        return SumModifiers(stat, ModType.Flat, source.Value);
    }

    public float GetPercent(StatType stat, ModSource? source = null)
    {
        if (source == null) return percentTotals[(int)stat];
        return SumModifiers(stat, ModType.Percent, source.Value);
    }

    /// <summary>
    /// The total counting only one source's modifiers. With Equipment it's the stat as it would be without
    /// any buffs or debuffs, which the skill bar compares against to tell if alacrity or impede is active.
    /// </summary>
    public float GetTotalFrom(StatType stat, ModSource source)
    {
        float flat = SumModifiers(stat, ModType.Flat, source);
        float percent = SumModifiers(stat, ModType.Percent, source);
        return ComputeTotal(stat, baseValues[(int)stat], flat, percent);
    }

    void Recalculate(StatType stat)
    {
        int i = (int)stat;
        float flat = 0f;
        float percent = 0f;

        foreach (StatModifier mod in modifiers)
        {
            if (mod.statType != stat) continue;

            if (mod.modType == ModType.Flat) flat += mod.value;
            else percent += mod.value;
        }

        flatTotals[i] = flat;
        percentTotals[i] = percent;

        float newTotal = ComputeTotal(stat, baseValues[i], flat, percent);
        if (newTotal == totals[i]) return;

        totals[i] = newTotal;
        StatChanged?.Invoke(stat);
    }

    // The one place per-stat rules live. These match CharacterStats' original formulas exactly.
    float ComputeTotal(StatType stat, float baseValue, float flat, float percent)
    {
        switch (stat)
        {
            // Armor and Health ignore percent modifiers (see TotalArmor and RecalculateTotalHealth).
            case StatType.Armor:
            case StatType.Health:
                return baseValue + flat;

            case StatType.Speed:
                return Math.Max((baseValue + flat) * (1f + percent), MinSpeed);

            default:
                return (baseValue + flat) * (1f + percent);
        }
    }

    float SumModifiers(StatType stat, ModType modType, ModSource source)
    {
        float sum = 0f;

        foreach (StatModifier mod in modifiers)
        {
            if (mod.statType == stat && mod.modType == modType && mod.source == source) sum += mod.value;
        }

        return sum;
    }
}
