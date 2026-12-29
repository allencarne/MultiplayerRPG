using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class LinkedStackTests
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
    StatusEffectDefinition CreateDefinition(int maxStacks = 9)
    {
        var definition = ScriptableObject.CreateInstance<StatusEffectDefinition>();
        var serialized = new SerializedObject(definition);
        serialized.FindProperty("stacking").enumValueIndex = (int)StackingRule.Intensity;
        serialized.FindProperty("maxStacks").intValue = maxStacks;
        serialized.FindProperty("maxDuration").floatValue = 30f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        createdDefinitions.Add(definition);
        return definition;
    }

    [Test]
    public void LinkedStacks_CountAndNeverExpire()
    {
        var might = CreateDefinition();
        collection.SetLinkedStacks(might, 1, 3);

        collection.RemoveExpired(1000d);

        Assert.AreEqual(3, collection.GetStacks(might));
    }

    [Test]
    public void SettingZero_RemovesTheEffectWhenNothingIsLeft()
    {
        var might = CreateDefinition();
        collection.SetLinkedStacks(might, 1, 3);

        collection.SetLinkedStacks(might, 1, 0);

        Assert.IsNull(collection.Find(might));
    }

    [Test]
    public void TwoSources_AddUp_AndEndIndependently()
    {
        var might = CreateDefinition();
        collection.SetLinkedStacks(might, 1, 2);
        collection.SetLinkedStacks(might, 2, 3);
        Assert.AreEqual(5, collection.GetStacks(might));

        collection.SetLinkedStacks(might, 1, 0);

        Assert.AreEqual(3, collection.GetStacks(might));
    }

    [Test]
    public void TimedStacks_NeverPushOutLinkedStacks()
    {
        var might = CreateDefinition(maxStacks: 3);
        collection.SetLinkedStacks(might, 1, 3);

        collection.ApplyTimed(might, 2, 10f, 0d, 1);
        collection.SetLinkedStacks(might, 1, 0);

        Assert.AreEqual(0, collection.GetStacks(might));
    }

    [Test]
    public void LinkedAndTimed_ShareTheCap()
    {
        var might = CreateDefinition(maxStacks: 5);
        collection.ApplyTimed(might, 5, 10f, 0d, 1);

        collection.SetLinkedStacks(might, 1, 2);
        Assert.AreEqual(5, collection.GetStacks(might));

        collection.RemoveExpired(11d);
        Assert.AreEqual(2, collection.GetStacks(might));
    }

    [Test]
    public void RemoveAllTimed_KeepsLinkedStacks()
    {
        var might = CreateDefinition();
        collection.ApplyTimed(might, 2, 10f, 0d, 1);
        collection.SetLinkedStacks(might, 1, 1);

        collection.RemoveAllTimed();

        Assert.AreEqual(1, collection.GetStacks(might));
    }

    [Test]
    public void SettingTheSameValue_RaisesNoEvent()
    {
        var might = CreateDefinition();
        collection.SetLinkedStacks(might, 1, 2);
        int changes = 0;
        collection.EffectChanged += _ => changes++;

        collection.SetLinkedStacks(might, 1, 2);

        Assert.AreEqual(0, changes);
    }

    [Test]
    public void OnlyLinkedStacks_HaveNoTimer()
    {
        var might = CreateDefinition();

        collection.SetLinkedStacks(might, 1, 1);

        Assert.AreEqual(0d, collection.Find(might).EndTime);
        Assert.AreEqual(double.MaxValue, collection.NextExpiryTime);
    }
}
