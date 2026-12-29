using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class StatusControlTests
{
    readonly List<StatusEffectDefinition> createdDefinitions = new List<StatusEffectDefinition>();

    [TearDown]
    public void TearDown()
    {
        foreach (StatusEffectDefinition definition in createdDefinitions) Object.DestroyImmediate(definition);
        createdDefinitions.Clear();
    }

    // Sets private serialized fields the same way the Inspector does.
    StatusEffectDefinition CreateDefinition(StatusControl control, StatusControl blockedBy = StatusControl.None, bool breaksOnDamage = false)
    {
        var definition = ScriptableObject.CreateInstance<StatusEffectDefinition>();
        var serialized = new SerializedObject(definition);
        serialized.FindProperty("stacking").enumValueIndex = (int)StackingRule.Refresh;
        serialized.FindProperty("maxStacks").intValue = 1;
        serialized.FindProperty("maxDuration").floatValue = 30f;
        serialized.FindProperty("control").intValue = (int)control;
        serialized.FindProperty("blockedBy").intValue = (int)blockedBy;
        serialized.FindProperty("breaksOnDamage").boolValue = breaksOnDamage;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        createdDefinitions.Add(definition);
        return definition;
    }

    StatusControlState StateWith(StatusControl flags)
    {
        var state = new StatusControlState();
        state.Set(flags);
        return state;
    }

    [Test]
    public void Stunned_BlocksMovingCastingAndAttacking()
    {
        StatusControlState state = StateWith(StatusControl.Stunned);

        Assert.IsFalse(state.HasControl);
        Assert.IsFalse(state.CanMove);
        Assert.IsFalse(state.CanCast);
        Assert.IsFalse(state.CanAttack);
    }

    [Test]
    public void SoftControl_BlocksOnlyItsOwnAction()
    {
        StatusControlState immobilized = StateWith(StatusControl.Immobilized);
        Assert.IsTrue(immobilized.HasControl);
        Assert.IsFalse(immobilized.CanMove);
        Assert.IsTrue(immobilized.CanCast);
        Assert.IsTrue(immobilized.CanAttack);

        StatusControlState silenced = StateWith(StatusControl.Silenced);
        Assert.IsTrue(silenced.CanMove);
        Assert.IsFalse(silenced.CanCast);
        Assert.IsTrue(silenced.CanAttack);

        StatusControlState disarmed = StateWith(StatusControl.Disarmed);
        Assert.IsTrue(disarmed.CanMove);
        Assert.IsTrue(disarmed.CanCast);
        Assert.IsFalse(disarmed.CanAttack);
    }

    [Test]
    public void Protections_DoNotTakeControlAway()
    {
        StatusControlState state = StateWith(StatusControl.Immune | StatusControl.Immoveable | StatusControl.Phasing);

        Assert.IsTrue(state.HasControl);
        Assert.IsTrue(state.CanMove);
        Assert.IsTrue(state.Has(StatusControl.Immune));
    }

    [Test]
    public void Stun_IsBlockedWhileImmoveable()
    {
        StatusEffectDefinition stun = CreateDefinition(StatusControl.Stunned, blockedBy: StatusControl.Immoveable);

        Assert.IsTrue(StateWith(StatusControl.Immoveable).IsBlocked(stun));
        Assert.IsFalse(StateWith(StatusControl.Immune).IsBlocked(stun));
        Assert.IsFalse(StateWith(StatusControl.None).IsBlocked(stun));
    }

    [Test]
    public void Set_ReportsOnlyRealChanges()
    {
        var state = new StatusControlState();

        Assert.IsTrue(state.Set(StatusControl.Stunned));
        Assert.IsFalse(state.Set(StatusControl.Stunned));
        Assert.IsTrue(state.Set(StatusControl.None));
    }

    [Test]
    public void Damage_EndsIncapacitate_ButNotStun()
    {
        var collection = new StatusEffectCollection();
        StatusEffectDefinition stun = CreateDefinition(StatusControl.Stunned);
        StatusEffectDefinition incapacitate = CreateDefinition(StatusControl.Stunned, breaksOnDamage: true);
        collection.ApplyTimed(stun, 1, 5f, 0d, 1);
        collection.ApplyTimed(incapacitate, 1, 5f, 0d, 1);

        bool removed = collection.RemoveTimedBrokenByDamage();

        Assert.IsTrue(removed);
        Assert.IsNull(collection.Find(incapacitate));
        Assert.AreEqual(1, collection.GetStacks(stun));
    }

    [Test]
    public void Damage_WithNothingBreakable_ChangesNothing()
    {
        var collection = new StatusEffectCollection();
        StatusEffectDefinition stun = CreateDefinition(StatusControl.Stunned);
        collection.ApplyTimed(stun, 1, 5f, 0d, 1);
        int changes = 0;
        collection.EffectChanged += _ => changes++;

        Assert.IsFalse(collection.RemoveTimedBrokenByDamage());
        Assert.AreEqual(0, changes);
    }

    [Test]
    public void KnockUp_TakesControl_AndIsAirborne()
    {
        StatusControlState state = StateWith(StatusControl.Stunned | StatusControl.Airborne);

        Assert.IsFalse(state.HasControl);
        Assert.IsFalse(state.CanMove);
        Assert.IsTrue(state.Has(StatusControl.Airborne));
    }

    [Test]
    public void BleedDamage_IsFlatPerStack()
    {
        var bleed = new StatusPeriodicEffect(PeriodicResource.Damage, 1f, StatType.Health, 0f);

        Assert.AreEqual(3f, bleed.GetAmount(3, 500f));
    }
}
