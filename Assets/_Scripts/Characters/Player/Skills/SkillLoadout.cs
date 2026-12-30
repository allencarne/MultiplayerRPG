using System;

/// <summary>
/// What a player has picked: the option equipped in each skill slot and the option chosen in each
/// talent node. None (-1) means nothing is picked.
/// </summary>
public class SkillLoadout
{
    public const int None = -1;

    private readonly int[] skillChoices;
    private readonly int[] talentChoices;

    public SkillLoadout(int skillSlotCount, int talentNodeCount)
    {
        skillChoices = CreateEmpty(skillSlotCount);
        talentChoices = CreateEmpty(talentNodeCount);
    }

    /// <summary>Copies the arrays, padding with None or cutting them to the given counts.</summary>
    public SkillLoadout(int[] skills, int[] talents, int skillSlotCount, int talentNodeCount)
    {
        skillChoices = CopyResized(skills, skillSlotCount);
        talentChoices = CopyResized(talents, talentNodeCount);
    }

    public int SkillSlotCount => skillChoices.Length;
    public int TalentNodeCount => talentChoices.Length;

    public int GetSkillChoice(int slot) => slot >= 0 && slot < skillChoices.Length ? skillChoices[slot] : None;
    public int GetTalentChoice(int node) => node >= 0 && node < talentChoices.Length ? talentChoices[node] : None;

    public void SetSkillChoice(int slot, int option)
    {
        if (slot >= 0 && slot < skillChoices.Length) skillChoices[slot] = option;
    }

    public void SetTalentChoice(int node, int option)
    {
        if (node >= 0 && node < talentChoices.Length) talentChoices[node] = option;
    }

    public int[] CopySkillChoices() => (int[])skillChoices.Clone();
    public int[] CopyTalentChoices() => (int[])talentChoices.Clone();

    private int[] CreateEmpty(int count)
    {
        int[] choices = new int[Math.Max(0, count)];
        for (int i = 0; i < choices.Length; i++) choices[i] = None;
        return choices;
    }

    private int[] CopyResized(int[] source, int count)
    {
        int[] choices = CreateEmpty(count);
        if (source == null) return choices;
        Array.Copy(source, choices, Math.Min(source.Length, choices.Length));
        return choices;
    }
}
