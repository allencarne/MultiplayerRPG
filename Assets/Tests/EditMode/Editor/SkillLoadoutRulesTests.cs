using NUnit.Framework;

public class SkillLoadoutRulesTests
{
    // Slots: Basic (1 option at 1), Offensive (3 options at 4, 6, 9), Mobility (none).
    // Talents: single at 1, choice of 3 at 6, single at 9.
    SkillTreeLayout layout;
    SkillLoadoutRules rules;

    [SetUp]
    public void SetUp()
    {
        rules = new SkillLoadoutRules();
        layout = new SkillTreeLayout(
            new[] { new[] { 1 }, new[] { 4, 6, 9 }, new int[0] },
            new[] { new[] { 1 }, new[] { 6, 6, 6 }, new[] { 9 } });
    }

    [Test]
    public void CanChooseSkill_RefusesLockedMissingAndInCombat()
    {
        Assert.IsTrue(rules.CanChooseSkill(layout, 1, 1, 6, false, out _));
        Assert.IsFalse(rules.CanChooseSkill(layout, 1, 2, 6, false, out string locked));
        StringAssert.Contains("9", locked);
        Assert.IsFalse(rules.CanChooseSkill(layout, 1, 3, 20, false, out _));
        Assert.IsFalse(rules.CanChooseSkill(layout, 2, 0, 20, false, out _));
        Assert.IsFalse(rules.CanChooseSkill(layout, 1, 0, 20, true, out string combat));
        StringAssert.Contains("combat", combat);
    }

    [Test]
    public void CanChooseTalent_RefusesLockedAndMissing()
    {
        Assert.IsFalse(rules.CanChooseTalent(layout, 1, 0, 5, false, out _));
        Assert.IsTrue(rules.CanChooseTalent(layout, 1, 2, 6, false, out _));
        Assert.IsFalse(rules.CanChooseTalent(layout, 1, -1, 6, false, out _));
        Assert.IsFalse(rules.CanChooseTalent(layout, 5, 0, 6, false, out _));
    }

    [Test]
    public void Sanitize_EquipsOnlySingleSkillsAndSingleTalents()
    {
        SkillLoadout result = rules.Sanitize(layout, null, 6);

        Assert.AreEqual(0, result.GetSkillChoice(0));
        Assert.AreEqual(SkillLoadout.None, result.GetSkillChoice(1), "Skill choices are the player's to make.");
        Assert.AreEqual(SkillLoadout.None, result.GetSkillChoice(2));
        Assert.AreEqual(0, result.GetTalentChoice(0));
        Assert.AreEqual(SkillLoadout.None, result.GetTalentChoice(1), "Talent choices are the player's to make.");
        Assert.AreEqual(SkillLoadout.None, result.GetTalentChoice(2), "Still locked.");
    }

    [Test]
    public void Sanitize_KeepsValidPicksAndDropsLockedOrMissingOnes()
    {
        SkillLoadout saved = new SkillLoadout(new[] { 0, 2, 0 }, new[] { 0, 1, 0, 2 }, 3, 4);

        SkillLoadout result = rules.Sanitize(layout, saved, 6);

        Assert.AreEqual(SkillLoadout.None, result.GetSkillChoice(1), "Option 2 unlocks at 9, so the slot is left for the player.");
        Assert.AreEqual(0, result.GetSkillChoice(0));
        Assert.AreEqual(SkillLoadout.None, result.GetSkillChoice(2), "Mobility has no options.");
        Assert.AreEqual(1, result.GetTalentChoice(1));
        Assert.AreEqual(SkillLoadout.None, result.GetTalentChoice(2));
        Assert.AreEqual(3, result.TalentNodeCount, "Extra saved nodes are dropped.");
    }

    [Test]
    public void CountTalentChoicesToMake_CountsOnlyUnlockedEmptyChoices()
    {
        SkillLoadout loadout = rules.Sanitize(layout, null, 9);
        Assert.AreEqual(1, rules.CountTalentChoicesToMake(layout, loadout, 9));

        loadout.SetTalentChoice(1, 2);
        Assert.AreEqual(0, rules.CountTalentChoicesToMake(layout, loadout, 9));
        Assert.AreEqual(0, rules.CountTalentChoicesToMake(layout, rules.Sanitize(layout, null, 5), 5));
    }

    [Test]
    public void Sanitize_KeepsAValidSkillPick()
    {
        SkillLoadout saved = new SkillLoadout(new[] { 0, 1, -1 }, new int[0], 3, 3);

        SkillLoadout result = rules.Sanitize(layout, saved, 6);

        Assert.AreEqual(1, result.GetSkillChoice(1));
    }

    [Test]
    public void Sanitize_LeavesSkillChoiceEmptyOnLevelUp()
    {
        SkillLoadout atThree = rules.Sanitize(layout, null, 3);

        SkillLoadout atFour = rules.Sanitize(layout, atThree, 4);

        Assert.AreEqual(SkillLoadout.None, atFour.GetSkillChoice(1));
        Assert.AreEqual(0, atFour.GetSkillChoice(0), "The basic attack has no choice, so it's equipped.");
    }

    [Test]
    public void CountSkillChoicesToMake_CountsOnlyUnlockedEmptyChoiceSlots()
    {
        Assert.AreEqual(0, rules.CountSkillChoicesToMake(layout, rules.Sanitize(layout, null, 3), 3), "Still locked.");

        SkillLoadout loadout = rules.Sanitize(layout, null, 4);
        Assert.AreEqual(1, rules.CountSkillChoicesToMake(layout, loadout, 4), "Basic has one option and Mobility none.");

        loadout.SetSkillChoice(1, 0);
        Assert.AreEqual(0, rules.CountSkillChoicesToMake(layout, loadout, 4));
    }

    [Test]
    public void HasNewUnlocks_LooksBetweenSeenLevelAndLevel()
    {
        Assert.IsTrue(rules.HasNewUnlocks(layout, 5, 6));
        Assert.IsFalse(rules.HasNewUnlocks(layout, 6, 8));
        Assert.IsTrue(rules.HasNewUnlocks(layout, 8, 9));
    }

    [Test]
    public void IsTalentActive_NeedsAnUnlockedPick()
    {
        SkillLoadout loadout = new SkillLoadout(new int[0], new[] { 0, 1, 0 }, 3, 3);
        Assert.IsTrue(rules.IsTalentActive(layout, loadout, 1, 6));
        Assert.IsFalse(rules.IsTalentActive(layout, loadout, 2, 6));
    }
}
