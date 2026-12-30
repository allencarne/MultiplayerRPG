using System;
using UnityEngine;

/// <summary>One skill a player may equip in a skill slot, and the level it unlocks at.</summary>
[Serializable]
public class SkillOption
{
    [SerializeField] private ActiveSkillData skill;
    [SerializeField, Min(1)] private int unlockLevel = 1;

    public SkillOption(ActiveSkillData skill, int unlockLevel)
    {
        this.skill = skill;
        this.unlockLevel = unlockLevel;
    }

    public ActiveSkillData Skill => skill;
    public int UnlockLevel => unlockLevel;
}
