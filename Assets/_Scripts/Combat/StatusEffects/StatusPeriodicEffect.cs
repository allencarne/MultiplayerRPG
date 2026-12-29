using System;
using UnityEngine;

// "Every second, per stack": restores Health, Mana or Endurance, or deals Damage (Bleed).
// Amount = stacks × (flat + scaling × stat total).
// Regeneration: Health, flat 0, scaling 1 × Health Regen. Bleed: Damage, flat 1.
[Serializable]
public struct StatusPeriodicEffect
{
    [SerializeField] PeriodicResource resource;
    [Tooltip("Flat amount per stack, every second.")]
    [SerializeField] float flatPerStack;
    [Tooltip("Stat the amount scales with (only used when Scaling Per Stack isn't 0).")]
    [SerializeField] StatType scalingStat;
    [Tooltip("Fraction of the stat's total per stack, every second. 1 = the full stat.")]
    [SerializeField] float scalingPerStack;

    public StatusPeriodicEffect(PeriodicResource resource, float flatPerStack, StatType scalingStat, float scalingPerStack)
    {
        this.resource = resource;
        this.flatPerStack = flatPerStack;
        this.scalingStat = scalingStat;
        this.scalingPerStack = scalingPerStack;
    }

    public PeriodicResource Resource => resource;
    public StatType ScalingStat => scalingStat;
    public bool UsesScaling => scalingPerStack != 0f;

    public float GetAmount(int stacks, float scalingStatTotal) =>
        stacks * (flatPerStack + scalingPerStack * scalingStatTotal);
}
