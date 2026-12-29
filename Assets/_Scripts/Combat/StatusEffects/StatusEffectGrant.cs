using System;
using UnityEngine;

// "Hold this many stacks of this effect while this condition is true." No condition = always.
[Serializable]
public struct StatusEffectGrant
{
    [SerializeField] StatusEffectDefinition definition;
    [SerializeField, Min(1)] int stacks;
    [Tooltip("Leave empty to hold the stacks for as long as the passive is equipped.")]
    [SerializeField] StatusCondition condition;

    public StatusEffectDefinition Definition => definition;
    public int Stacks => stacks;
    public StatusCondition Condition => condition;
}
