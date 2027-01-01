using NUnit.Framework;

public class SkillTreeNodeStatesTests
{
    // Basic: one option at 1. Offensive: options at 4 and 8. Talents: single at 1, choice of 3 at 6.
    SkillTreeLayout layout;
    SkillTreeNodeStates states;

    [SetUp]
    public void SetUp()
    {
        states = new SkillTreeNodeStates(new SkillLoadoutRules());
        layout = new SkillTreeLayout(
            new[] { new[] { 1 }, new[] { 4, 8 } },
            new[] { new[] { 1 }, new[] { 6, 6, 6 } });
    }

    [Test]
    public void SkillState_FollowsLevelPickAndSeenLevel()
    {
        SkillLoadout loadout = new SkillLoadout(new[] { 0, 0 }, new[] { 0, -1 }, 2, 2);

        Assert.AreEqual(SkillNodeState.Equipped, states.GetSkillState(layout, loadout, 1, 0, 8, 7, true));
        Assert.AreEqual(SkillNodeState.New, states.GetSkillState(layout, loadout, 1, 1, 8, 7, true));
        Assert.AreEqual(SkillNodeState.Unequipped, states.GetSkillState(layout, loadout, 1, 1, 8, 8, true));
        Assert.AreEqual(SkillNodeState.Locked, states.GetSkillState(layout, loadout, 1, 1, 7, 7, true));
        Assert.AreEqual(SkillNodeState.Preview, states.GetSkillState(layout, loadout, 1, 1, 8, 7, false));
    }

    [Test]
    public void SkillState_AvailableWhileSlotIsEmpty()
    {
        SkillLoadout loadout = new SkillLoadout(new[] { 0, -1 }, new[] { 0, -1 }, 2, 2);

        Assert.AreEqual(SkillNodeState.Available, states.GetSkillState(layout, loadout, 1, 0, 4, 4, true));
        Assert.AreEqual(SkillNodeState.Locked, states.GetSkillState(layout, loadout, 1, 1, 4, 4, true));
    }

    [Test]
    public void TalentState_AvailableUntilPickedThenUnequipped()
    {
        SkillLoadout loadout = new SkillLoadout(new[] { 0, 0 }, new[] { 0, -1 }, 2, 2);

        Assert.AreEqual(SkillNodeState.Equipped, states.GetTalentState(layout, loadout, 0, 0, 6, 6, true));
        Assert.AreEqual(SkillNodeState.Available, states.GetTalentState(layout, loadout, 1, 2, 6, 6, true));

        loadout.SetTalentChoice(1, 0);
        Assert.AreEqual(SkillNodeState.Equipped, states.GetTalentState(layout, loadout, 1, 0, 6, 6, true));
        Assert.AreEqual(SkillNodeState.Unequipped, states.GetTalentState(layout, loadout, 1, 2, 6, 6, true));
    }

    [Test]
    public void GlowAndPick_OnlyForUsefulStates()
    {
        Assert.IsTrue(states.IsGlowing(SkillNodeState.Available));
        Assert.IsTrue(states.IsGlowing(SkillNodeState.New));
        Assert.IsFalse(states.IsGlowing(SkillNodeState.Equipped));
        Assert.IsTrue(states.CanPick(SkillNodeState.Unequipped));
        Assert.IsFalse(states.CanPick(SkillNodeState.Locked));
        Assert.IsFalse(states.CanPick(SkillNodeState.Preview));
        Assert.IsFalse(states.CanPick(SkillNodeState.Equipped));
    }
}
