using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class StatusEffectCollectionTests
{
    readonly List<StatusEffectDefinition> createdDefinitions = new List<StatusEffectDefinition>();
    StatusEffectCollection collection;

    [SetUp]
    public void SetUp() => collection = new StatusEffectCollection();

    [TearDown]
    public void TearDown()
    {
        foreach (StatusEffectDefinition definition in createdDefinitions) Object.DestroyImmediate(definition);
        createdDefinitions.Clear();
    }

    // Sets private serialized fields the same way the Inspector does.
    StatusEffectDefinition CreateDefinition(StackingRule stacking, int maxStacks = 9, float maxDuration = 30f)
    {
        var definition = ScriptableObject.CreateInstance<StatusEffectDefinition>();
        var serialized = new SerializedObject(definition);
        serialized.FindProperty("stacking").enumValueIndex = (int)stacking;
        serialized.FindProperty("maxStacks").intValue = maxStacks;
        serialized.FindProperty("maxDuration").floatValue = maxDuration;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        createdDefinitions.Add(definition);
        return definition;
    }

    [Test]
    public void Intensity_AddsStacksUpToTheCap()
    {
        var might = CreateDefinition(StackingRule.Intensity, maxStacks: 3);

        collection.ApplyTimed(might, 5, 10f, 0d, 1);

        Assert.AreEqual(3, collection.GetStacks(might));
    }

    [Test]
    public void Intensity_WhenFull_ReplacesTheStackWithTheLeastTimeLeft()
    {
        var might = CreateDefinition(StackingRule.Intensity, maxStacks: 2);
        collection.ApplyTimed(might, 1, 5f, 0d, 1);
        collection.ApplyTimed(might, 1, 10f, 0d, 1);

        collection.ApplyTimed(might, 1, 20f, 0d, 1); // replaces the 5s stack

        collection.RemoveExpired(6d);
        Assert.AreEqual(2, collection.GetStacks(might));
        collection.RemoveExpired(11d);
        Assert.AreEqual(1, collection.GetStacks(might));
    }

    [Test]
    public void Intensity_WhenFull_IgnoresAShorterApplication()
    {
        var might = CreateDefinition(StackingRule.Intensity, maxStacks: 1);
        collection.ApplyTimed(might, 1, 10f, 0d, 1);

        collection.ApplyTimed(might, 1, 3f, 0d, 1);

        Assert.AreEqual(10d, collection.Find(might).EndTime);
    }

    [Test]
    public void Intensity_StacksExpireOneAtATime()
    {
        var might = CreateDefinition(StackingRule.Intensity);
        collection.ApplyTimed(might, 1, 5f, 0d, 1);
        collection.ApplyTimed(might, 1, 10f, 0d, 1);

        collection.RemoveExpired(6d);
        Assert.AreEqual(1, collection.GetStacks(might));

        collection.RemoveExpired(11d);
        Assert.IsNull(collection.Find(might));
    }

    [Test]
    public void Duration_AddsTimeUpToMaxDuration()
    {
        var swiftness = CreateDefinition(StackingRule.Duration, maxDuration: 12f);

        collection.ApplyTimed(swiftness, 1, 5f, 0d, 1);
        collection.ApplyTimed(swiftness, 1, 5f, 0d, 1);
        Assert.AreEqual(10d, collection.Find(swiftness).EndTime, 0.001d);

        collection.ApplyTimed(swiftness, 1, 5f, 0d, 1);
        Assert.AreEqual(12d, collection.Find(swiftness).EndTime, 0.001d);
        Assert.AreEqual(1, collection.GetStacks(swiftness));
    }

    [Test]
    public void Refresh_KeepsTheLongerTimerWithoutAddingTime()
    {
        var stun = CreateDefinition(StackingRule.Refresh);
        collection.ApplyTimed(stun, 1, 4f, 0d, 1);

        collection.ApplyTimed(stun, 1, 2f, 1d, 1);
        Assert.AreEqual(4d, collection.Find(stun).EndTime, 0.001d);

        collection.ApplyTimed(stun, 1, 5f, 1d, 1);
        Assert.AreEqual(6d, collection.Find(stun).EndTime, 0.001d);
    }

    [Test]
    public void Apply_CapsDurationAtMaxDuration()
    {
        var might = CreateDefinition(StackingRule.Intensity, maxDuration: 10f);

        collection.ApplyTimed(might, 1, 60f, 0d, 1);

        Assert.AreEqual(10d, collection.Find(might).EndTime, 0.001d);
    }

    [Test]
    public void EffectChanged_IsRaisedWhenAStackExpires()
    {
        var might = CreateDefinition(StackingRule.Intensity);
        collection.ApplyTimed(might, 1, 5f, 0d, 1);
        int changes = 0;
        collection.EffectChanged += definition => changes++;

        collection.RemoveExpired(4d);
        collection.RemoveExpired(6d);

        Assert.AreEqual(1, changes);
    }

    [Test]
    public void Remove_ClearsAllStacks()
    {
        var might = CreateDefinition(StackingRule.Intensity);
        collection.ApplyTimed(might, 3, 5f, 0d, 1);

        Assert.IsTrue(collection.Remove(might));
        Assert.AreEqual(0, collection.GetStacks(might));
        Assert.AreEqual(double.MaxValue, collection.NextExpiryTime);
    }

    [Test]
    public void NextExpiryTime_IsTheEarliestStackEnd()
    {
        var might = CreateDefinition(StackingRule.Intensity);
        var stun = CreateDefinition(StackingRule.Refresh);

        collection.ApplyTimed(might, 1, 8f, 0d, 1);
        collection.ApplyTimed(stun, 1, 3f, 0d, 1);

        Assert.AreEqual(3d, collection.NextExpiryTime, 0.001d);
    }
}
