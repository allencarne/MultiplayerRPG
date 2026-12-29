using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Skill/Skill Data/Passive Skill")]
public class PassiveSkillData : SkillData
{
    [Header("Trigger")]
    public PassiveTrigger Trigger;

    [Header("Effects")]
    public SkillEffect[] OnActivateEffects;

    [Header("Status Effects While Equipped")]
    [Tooltip("Held while this passive is equipped and each grant's condition is true.")]
    [SerializeField] StatusEffectGrant[] statusGrants;

    public IReadOnlyList<StatusEffectGrant> StatusGrants => statusGrants;

    public override DamageEffect FindDamageEffect()
    {
        if (OnActivateEffects == null) return null;

        foreach (SkillEffect effect in OnActivateEffects)
        {
            if (effect == null) continue;
            DamageEffect found = effect.FindDamageEffect();
            if (found != null) return found;
        }
        return null;
    }
}
