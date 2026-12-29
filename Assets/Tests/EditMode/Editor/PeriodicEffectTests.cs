using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class PeriodicEffectTests
{
    class FakeStats : IStatTotals
    {
        public float HealthRegen = 2f;
        public float GetTotalValue(StatType stat) => stat == StatType.HealthRegen ? HealthRegen : 0f;
    }

    readonly List<StatusEffectDefinition> createdDefinitions = new List<StatusEffectDefinition>();
    readonly float[] amounts = new float[3];
    StatusEffectCollection collection;

    [SetUp]
    public void SetUp()
    {
        collection = new StatusEffectCollection();
        System.Array.Clear(amounts, 0, amounts.Length);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (StatusEffectDefinition definition in createdDefinitions) Object.DestroyImmediate(definition);
        createdDefinitions.Clear();
    }

    // Sets private serialized fields the same way the Inspector does.
    StatusEffectDefinition CreateRegeneration(float flat, float scaling)
    {
        var definition = ScriptableObject.CreateInstance<StatusEffectDefinition>();
        var serialized = new SerializedObject(definition);
        serialized.FindProperty("stacking").enumValueIndex = (int)StackingRule.Intensity;
        serialized.FindProperty("maxStacks").intValue = 9;
        serialized.FindProperty("maxDuration").floatValue = 30f;

        SerializedProperty periodic = serialized.FindProperty("periodicEffects");
        periodic.arraySize = 1;
        SerializedProperty tick = periodic.GetArrayElementAtIndex(0);
        tick.FindPropertyRelative("resource").enumValueIndex = (int)PeriodicResource.Health;
        tick.FindPropertyRelative("flatPerStack").floatValue = flat;
        tick.FindPropertyRelative("scalingStat").enumValueIndex = (int)StatType.HealthRegen;
        tick.FindPropertyRelative("scalingPerStack").floatValue = scaling;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        createdDefinitions.Add(definition);
        return definition;
    }

    [Test]
    public void Amount_IsStacksTimesFlatPlusScaling()
    {
        var tick = new StatusPeriodicEffect(PeriodicResource.Health, 1f, StatType.HealthRegen, 0.5f);

        Assert.AreEqual(3 * (1f + 0.5f * 4f), tick.GetAmount(3, 4f), 0.0001f);
    }

    [Test]
    public void Collection_SumsEveryStack()
    {
        var regeneration = CreateRegeneration(flat: 0f, scaling: 1f);
        collection.ApplyTimed(regeneration, 3, 10f, 0d, 1);

        collection.AddPeriodicAmounts(new FakeStats { HealthRegen = 2f }, amounts);

        Assert.AreEqual(6f, amounts[(int)PeriodicResource.Health], 0.0001f);
    }

    [Test]
    public void LinkedStacks_TickToo()
    {
        var regeneration = CreateRegeneration(flat: 5f, scaling: 0f);
        collection.SetLinkedStacks(regeneration, 1, 2);

        collection.AddPeriodicAmounts(new FakeStats(), amounts);

        Assert.AreEqual(10f, amounts[(int)PeriodicResource.Health], 0.0001f);
    }

    [Test]
    public void Ticker_KeepsTheRemainder()
    {
        var ticker = new ResourceTicker();

        Assert.AreEqual(0, ticker.Add(0.4f));
        Assert.AreEqual(0, ticker.Add(0.4f));
        Assert.AreEqual(1, ticker.Add(0.4f)); // 1.2 → 1, keeps 0.2
        Assert.AreEqual(1, ticker.Add(0.8f));
    }
}
