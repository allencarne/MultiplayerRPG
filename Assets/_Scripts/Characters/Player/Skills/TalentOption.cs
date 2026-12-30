using System;
using UnityEngine;

/// <summary>One passive in a talent node, and the level it unlocks at.</summary>
[Serializable]
public class TalentOption
{
    [SerializeField] private PassiveSkillData passive;
    [SerializeField, Min(1)] private int unlockLevel = 1;

    public TalentOption(PassiveSkillData passive, int unlockLevel)
    {
        this.passive = passive;
        this.unlockLevel = unlockLevel;
    }

    public PassiveSkillData Passive => passive;
    public int UnlockLevel => unlockLevel;
}
