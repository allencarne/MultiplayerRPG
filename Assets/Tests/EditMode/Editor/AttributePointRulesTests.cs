using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class AttributePointRulesTests
{
    readonly List<StatDefinition> createdDefinitions = new List<StatDefinition>();
    readonly AttributePointRules rules = new AttributePointRules();

    [TearDown]
    public void TearDown()
    {
        foreach (StatDefinition definition in createdDefinitions) Object.DestroyImmediate(definition);
        createdDefinitions.Clear();
    }

    // Sets private serialized fields the same way the Inspector does.
    StatDefinition CreateDefinition(bool canSpendPoints, float amountPerPoint)
    {
        var definition = ScriptableObject.CreateInstance<StatDefinition>();
        var serialized = new SerializedObject(definition);
        serialized.FindProperty("stat").enumValueIndex = (int)StatType.Dexterity;
        serialized.FindProperty("canSpendPoints").boolValue = canSpendPoints;
        serialized.FindProperty("amountPerPoint").floatValue = amountPerPoint;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        createdDefinitions.Add(definition);
        return definition;
    }

    [Test]
    public void CanSpend_AllowsPointsTheCharacterHas()
    {
        StatDefinition dexterity = CreateDefinition(true, 0.01f);

        Assert.IsTrue(rules.CanSpend(dexterity, 3, 3, out string reason));
        Assert.IsNull(reason);
        Assert.AreEqual(0.03f, rules.GetIncrease(dexterity, 3), 0.0001f);
    }

    [TestCase(0, 3)]
    [TestCase(-2, 3)]
    [TestCase(4, 3)]
    public void CanSpend_RefusesBadAmounts(int points, int available)
    {
        StatDefinition dexterity = CreateDefinition(true, 0.01f);

        Assert.IsFalse(rules.CanSpend(dexterity, points, available, out string reason));
        Assert.IsNotNull(reason);
    }

    [Test]
    public void CanSpend_RefusesStatsThatCantTakePoints()
    {
        Assert.IsFalse(rules.CanSpend(CreateDefinition(false, 1f), 1, 3, out _));
        Assert.IsFalse(rules.CanSpend(null, 1, 3, out _));
    }
}
