using System;
using UnityEngine;

// Keeps one grant's linked stacks in step with its condition while it runs. Server only.
public class StatusGrantWatcher
{
    readonly StateMachine owner;
    readonly StatusEffectController status;
    readonly StatusEffectGrant grant;
    readonly int linkKey;
    Action unsubscribe;

    public StatusGrantWatcher(StateMachine owner, StatusEffectController status, StatusEffectGrant grant)
    {
        this.owner = owner;
        this.status = status;
        this.grant = grant;
        linkKey = status.CreateLinkKey();
    }

    public void Begin()
    {
        if (grant.Definition == null)
        {
            Debug.LogWarning($"{owner.name}: a status grant has no effect assigned.");
            return;
        }

        if (grant.Condition != null) unsubscribe = grant.Condition.Subscribe(owner, Refresh);
        Refresh();
    }

    public void End()
    {
        unsubscribe?.Invoke();
        unsubscribe = null;
        if (grant.Definition != null) status.SetLinkedStacks(grant.Definition, linkKey, 0);
    }

    // Health changes often; setting the same stack count again is a cheap no-op.
    void Refresh()
    {
        bool isMet = grant.Condition == null || grant.Condition.IsMet(owner);
        status.SetLinkedStacks(grant.Definition, linkKey, isMet ? Math.Max(1, grant.Stacks) : 0);
    }
}
