using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class SkillTooltipBuilderTests
{
    private SkillTooltipBuilder builder;
    private TooltipContent content;
    private readonly List<Object> created = new List<Object>();

    [SetUp]
    public void SetUp()
    {
        builder = new SkillTooltipBuilder(Create<RichTextTheme>());
        content = new TooltipContent();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object asset in created) Object.DestroyImmediate(asset);
        created.Clear();
    }

    [Test]
    public void Fill_UsesTheAssetNameWhenTheSkillHasNoName()
    {
        ActiveSkillData skill = Skill();
        skill.name = "Slash";

        builder.Fill(content, skill, default);

        Assert.AreEqual("Slash", content.Title);
    }

    [Test]
    public void Fill_WorksOutDamageForThePlayer()
    {
        ActiveSkillData skill = Skill();
        skill.OnImpactEffects = new SkillEffect[] { Damage(DamageType.Flat, 50f, 1f, 2f) };

        builder.Fill(content, skill, new TooltipViewer(10, "Warrior", 100f));

        StringAssert.Contains("<b>170</b>", content.Body, "50 base + 100% of 100 damage + 2 per level at 10.");
        StringAssert.Contains("(50 + 100% ", content.Body);
    }

    [Test]
    public void FormatDamageLine_WithoutStatsShowsOnlyTheFormula()
    {
        string line = builder.FormatDamageLine(Damage(DamageType.Flat, 50f, 1f, 0f), default);

        StringAssert.DoesNotContain("<b>", line);
        StringAssert.Contains("Damage", line);
    }

    [Test]
    public void FormatDamageLine_NamesTruePercentDamage()
    {
        string line = builder.FormatDamageLine(Damage(DamageType.PercentMaxHealthTrue, 8f, 0f, 0f), new TooltipViewer(1, "Rogue", 0f));

        StringAssert.Contains("True Max Health Damage", line);
        StringAssert.Contains("<b>8%</b>", line);
    }

    [Test]
    public void Fill_LeavesOutZeroCooldownAndManaCost()
    {
        ActiveSkillData skill = Skill();
        skill.CoolDown = 0f;
        skill.ManaCost = 0f;

        builder.Fill(content, skill, default);

        StringAssert.DoesNotContain("Cooldown", content.Body);
        StringAssert.DoesNotContain("Mana Cost", content.Body);
    }

    [Test]
    public void Fill_ShowsCooldownManaAndCastTime()
    {
        ActiveSkillData skill = Skill();
        skill.CoolDown = 3f;
        skill.ManaCost = 15f;
        skill.CastTime = 0.5f;

        builder.Fill(content, skill, default);

        StringAssert.Contains("Cooldown: 3s", content.Body);
        StringAssert.Contains("Mana Cost: 15", content.Body);
        StringAssert.Contains("Cast Time: 0.5s", content.Body);
    }

    private ActiveSkillData Skill() => Create<ActiveSkillData>();

    private DamageEffect Damage(DamageType type, float baseDamage, float ratio, float perLevel)
    {
        DamageEffect damage = Create<DamageEffect>();
        damage.DamageType = type;
        damage.BaseDamage = baseDamage;
        damage.DamageRatio = ratio;
        damage.PerLevelBonus = perLevel;
        return damage;
    }

    private T Create<T>() where T : ScriptableObject
    {
        T asset = ScriptableObject.CreateInstance<T>();
        created.Add(asset);
        return asset;
    }
}
