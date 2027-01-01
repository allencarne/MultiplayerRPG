using NUnit.Framework;

public class SkillSlotRulesTests
{
    private readonly SkillSlotRules rules = new SkillSlotRules();

    private static SkillSlotFacts Facts(bool hasSkill = true, int level = 10, int unlockLevel = 1, bool isBasic = false,
        bool isDead = false, bool canCast = true, bool canAttack = true, float manaCost = 0f, float mana = 100f, float cooldown = 0f)
    {
        return new SkillSlotFacts(hasSkill, level, unlockLevel, isBasic, isDead, canCast, canAttack, manaCost, mana, cooldown);
    }

    [Test]
    public void Ready_WhenNothingStopsIt()
    {
        Assert.AreEqual(SkillSlotState.Ready, rules.Evaluate(Facts()));
    }

    [Test]
    public void Locked_BelowTheUnlockLevel_EvenWithEverythingElseWrong()
    {
        Assert.AreEqual(SkillSlotState.Locked, rules.Evaluate(Facts(hasSkill: false, level: 4, unlockLevel: 5, isDead: true)));
    }

    [Test]
    public void Locked_EndsAtExactlyTheUnlockLevel()
    {
        Assert.AreEqual(SkillSlotState.Ready, rules.Evaluate(Facts(level: 5, unlockLevel: 5)));
    }

    [Test]
    public void Empty_WhenUnlockedWithNoSkill()
    {
        Assert.AreEqual(SkillSlotState.Empty, rules.Evaluate(Facts(hasSkill: false)));
    }

    [Test]
    public void Unavailable_WhenDead()
    {
        Assert.AreEqual(SkillSlotState.Unavailable, rules.Evaluate(Facts(isDead: true, cooldown: 3f)));
    }

    [Test]
    public void Silence_BlocksSkillsButNotTheBasicAttack()
    {
        Assert.AreEqual(SkillSlotState.Unavailable, rules.Evaluate(Facts(canCast: false)));
        Assert.AreEqual(SkillSlotState.Ready, rules.Evaluate(Facts(isBasic: true, canCast: false)));
    }

    [Test]
    public void Disarm_BlocksTheBasicAttackButNotSkills()
    {
        Assert.AreEqual(SkillSlotState.Unavailable, rules.Evaluate(Facts(isBasic: true, canAttack: false)));
        Assert.AreEqual(SkillSlotState.Ready, rules.Evaluate(Facts(canAttack: false)));
    }

    [Test]
    public void NoMana_OutranksCooldown()
    {
        Assert.AreEqual(SkillSlotState.NoMana, rules.Evaluate(Facts(manaCost: 30f, mana: 10f, cooldown: 5f)));
    }

    [Test]
    public void ExactlyEnoughMana_IsEnough()
    {
        Assert.AreEqual(SkillSlotState.Ready, rules.Evaluate(Facts(manaCost: 30f, mana: 30f)));
    }

    [Test]
    public void Cooldown_WhenRecharging()
    {
        Assert.AreEqual(SkillSlotState.Cooldown, rules.Evaluate(Facts(cooldown: 0.1f)));
    }

    [Test]
    public void ShowsCooldown_OverNoManaAndUnavailable_ButNotLockedOrEmpty()
    {
        Assert.IsTrue(rules.ShowsCooldown(SkillSlotState.NoMana, 4f));
        Assert.IsTrue(rules.ShowsCooldown(SkillSlotState.Unavailable, 4f));
        Assert.IsTrue(rules.ShowsCooldown(SkillSlotState.Cooldown, 4f));
        Assert.IsFalse(rules.ShowsCooldown(SkillSlotState.Locked, 4f));
        Assert.IsFalse(rules.ShowsCooldown(SkillSlotState.Empty, 4f));
        Assert.IsFalse(rules.ShowsCooldown(SkillSlotState.Ready, 0f));
    }
}
