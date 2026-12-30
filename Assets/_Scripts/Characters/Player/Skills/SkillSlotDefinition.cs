using System;
using UnityEngine;

/// <summary>
/// The skills a class offers for one skill bar slot (Basic, Offensive...). The player equips one.
/// Options can unlock at different levels, so a slot keeps giving the player something new to try.
/// </summary>
[Serializable]
public class SkillSlotDefinition
{
    [SerializeField] private ActiveSkillData.SkillType slot;
    [SerializeField] private SkillOption[] options = new SkillOption[0];

    public SkillSlotDefinition(ActiveSkillData.SkillType slot, SkillOption[] options)
    {
        this.slot = slot;
        this.options = options;
    }

    public ActiveSkillData.SkillType Slot => slot;
    public SkillOption[] Options => options ?? Array.Empty<SkillOption>();
}
