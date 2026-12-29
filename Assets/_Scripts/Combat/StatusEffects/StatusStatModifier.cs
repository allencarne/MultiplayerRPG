using System;
using UnityEngine;

// One stat bonus that a status effect gives per stack. Use negative values for debuffs.
[Serializable]
public struct StatusStatModifier
{
    [SerializeField] StatType stat;
    [SerializeField] StatusModifierMode mode;
    [Tooltip("Per stack. Flat: +5 = five points. Percent / Percent Of Base: 0.1 = 10%. Negative for debuffs.")]
    [SerializeField] float valuePerStack;

    public StatType Stat => stat;
    public StatusModifierMode Mode => mode;
    public float ValuePerStack => valuePerStack;

    // One combined modifier for all stacks, so 9 Might is one entry in CharacterStats, not nine.
    public StatModifier ToStatModifier(int stacks, float baseValue, ModSource source)
    {
        float total = valuePerStack * stacks;

        return new StatModifier
        {
            statType = stat,
            source = source,
            modType = mode == StatusModifierMode.Percent ? ModType.Percent : ModType.Flat,
            value = mode == StatusModifierMode.PercentOfBase ? baseValue * total : total
        };
    }
}
