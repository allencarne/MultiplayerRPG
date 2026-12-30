using System.Collections.Generic;

/// <summary>
/// What the Skill panel is showing, shared by its rows: the viewed class, the player's picks and
/// level, and which options glow.
/// </summary>
/// <remarks>
/// A newly unlocked option glows until the player makes a pick in its slot (or talent column),
/// or until the panel closes. Settled slots are only remembered while the panel is open; closing
/// it moves the seen level up, which clears every "new" glow anyway.
/// </remarks>
public class SkillTreeViewData
{
    private readonly SkillTreeNodeStates states;
    private readonly HashSet<int> settledSkillSlots = new HashSet<int>();
    private readonly HashSet<int> settledTalentNodes = new HashSet<int>();
    private int seenLevel;

    public SkillTreeViewData(SkillTreeNodeStates states)
    {
        this.states = states;
    }

    public ClassDefinition Shown { get; private set; }
    public SkillLoadout Loadout { get; private set; }
    public int Level { get; private set; }
    public bool IsOwnClass { get; private set; }

    public void Set(ClassDefinition shown, SkillLoadout loadout, int level, int seenLevel, bool isOwnClass)
    {
        Shown = shown;
        Loadout = loadout;
        Level = level;
        this.seenLevel = seenLevel;
        IsOwnClass = isOwnClass;
    }

    public void SettleSkillSlot(int slot) => settledSkillSlots.Add(slot);
    public void SettleTalentNode(int node) => settledTalentNodes.Add(node);

    public void ClearSettled()
    {
        settledSkillSlots.Clear();
        settledTalentNodes.Clear();
    }

    // A settled slot counts as seen up to the current level, so nothing in it reads as new.
    public SkillNodeState GetSkillState(int slot, int option)
    {
        int seen = settledSkillSlots.Contains(slot) ? Level : seenLevel;
        return states.GetSkillState(Shown.Layout, Loadout, slot, option, Level, seen, IsOwnClass);
    }

    public SkillNodeState GetTalentState(int node, int option)
    {
        int seen = settledTalentNodes.Contains(node) ? Level : seenLevel;
        return states.GetTalentState(Shown.Layout, Loadout, node, option, Level, seen, IsOwnClass);
    }

    public bool IsGlowing(SkillNodeState state) => states.IsGlowing(state);
}
