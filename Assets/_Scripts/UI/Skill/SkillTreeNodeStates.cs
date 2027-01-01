/// <summary>Decides how each option in the Skill panel looks, from the player's picks and level.</summary>
public class SkillTreeNodeStates
{
    private readonly SkillLoadoutRules rules;

    public SkillTreeNodeStates(SkillLoadoutRules rules)
    {
        this.rules = rules;
    }

    public SkillNodeState GetSkillState(SkillTreeLayout layout, SkillLoadout loadout, int slot, int option, int level, int seenLevel, bool isOwnClass)
    {
        if (!isOwnClass) return SkillNodeState.Preview;
        if (!rules.IsSkillUnlocked(layout, slot, option, level)) return SkillNodeState.Locked;
        int choice = loadout.GetSkillChoice(slot);
        if (choice == option) return SkillNodeState.Equipped;
        if (choice == SkillLoadout.None) return SkillNodeState.Available;
        return rules.IsNew(layout.GetSkillUnlockLevel(slot, option), seenLevel, level) ? SkillNodeState.New : SkillNodeState.Unequipped;
    }

    public SkillNodeState GetTalentState(SkillTreeLayout layout, SkillLoadout loadout, int node, int option, int level, int seenLevel, bool isOwnClass)
    {
        if (!isOwnClass) return SkillNodeState.Preview;
        if (!rules.IsTalentUnlocked(layout, node, option, level)) return SkillNodeState.Locked;

        int choice = loadout.GetTalentChoice(node);
        if (choice == option) return SkillNodeState.Equipped;
        if (choice == SkillLoadout.None) return SkillNodeState.Available;
        return rules.IsNew(layout.GetTalentUnlockLevel(node, option), seenLevel, level) ? SkillNodeState.New : SkillNodeState.Unequipped;
    }

    public bool IsGlowing(SkillNodeState state) => state == SkillNodeState.Available || state == SkillNodeState.New;

    public bool CanPick(SkillNodeState state) => state == SkillNodeState.Available || state == SkillNodeState.New || state == SkillNodeState.Unequipped;
}
