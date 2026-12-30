using System;

/// <summary>
/// The shape of a class's skill tree as plain numbers: for each skill slot and each talent node,
/// the unlock level of every option. The selection rules work on this, so they can be tested
/// without assets or a network.
/// </summary>
public class SkillTreeLayout
{
    private readonly int[][] skillUnlockLevels;
    private readonly int[][] talentUnlockLevels;

    /// <param name="skillUnlockLevels">Indexed by skill slot (the SkillType value), then option.</param>
    /// <param name="talentUnlockLevels">Indexed by talent node, then option.</param>
    public SkillTreeLayout(int[][] skillUnlockLevels, int[][] talentUnlockLevels)
    {
        this.skillUnlockLevels = skillUnlockLevels ?? Array.Empty<int[]>();
        this.talentUnlockLevels = talentUnlockLevels ?? Array.Empty<int[]>();
    }

    public int SkillSlotCount => skillUnlockLevels.Length;
    public int TalentNodeCount => talentUnlockLevels.Length;

    public int GetSkillOptionCount(int slot) => CountOptions(skillUnlockLevels, slot);
    public int GetTalentOptionCount(int node) => CountOptions(talentUnlockLevels, node);

    public int GetSkillUnlockLevel(int slot, int option) => GetUnlockLevel(skillUnlockLevels, slot, option);
    public int GetTalentUnlockLevel(int node, int option) => GetUnlockLevel(talentUnlockLevels, node, option);

    /// <returns>The lowest unlock level in the slot, or int.MaxValue if the slot has no options.</returns>
    public int GetFirstSkillUnlockLevel(int slot) => GetFirstUnlockLevel(skillUnlockLevels, slot);
    public int GetFirstTalentUnlockLevel(int node) => GetFirstUnlockLevel(talentUnlockLevels, node);

    private int CountOptions(int[][] levels, int index)
    {
        if (index < 0 || index >= levels.Length || levels[index] == null) return 0;
        return levels[index].Length;
    }

    private int GetUnlockLevel(int[][] levels, int index, int option)
    {
        if (option < 0 || option >= CountOptions(levels, index)) return int.MaxValue;
        return levels[index][option];
    }

    private int GetFirstUnlockLevel(int[][] levels, int index)
    {
        int first = int.MaxValue;
        int count = CountOptions(levels, index);
        for (int i = 0; i < count; i++) first = Math.Min(first, levels[index][i]);
        return first;
    }
}
