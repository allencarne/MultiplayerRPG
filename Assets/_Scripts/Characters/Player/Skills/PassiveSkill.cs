using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PassiveSkill
{
    public PassiveSkillData passiveData;
    int passiveIndex;
    bool onCooldown;
    Action unsubscribe;
    readonly List<StatusGrantWatcher> grantWatchers = new List<StatusGrantWatcher>();

    public PassiveSkill(PassiveSkillData data, int index)
    {
        passiveData = data;
        passiveIndex = index;
    }

    public virtual void StartPassive(StateMachine owner)
    {
        if (!owner.IsServer) return;

        if (passiveData.Trigger != null)
        {
            unsubscribe = passiveData.Trigger.Subscribe(owner, () => TryActivate(owner));
        }

        StartStatusGrants(owner);
    }

    public virtual void UpdatePassive(StateMachine owner)
    {

    }
    public virtual void FixedUpdatePassive(StateMachine owner)
    {

    }

    public virtual void EndPassive(StateMachine owner)
    {
        unsubscribe?.Invoke();
        unsubscribe = null;

        foreach (StatusGrantWatcher watcher in grantWatchers) watcher.End();
        grantWatchers.Clear();
    }

    void StartStatusGrants(StateMachine owner)
    {
        IReadOnlyList<StatusEffectGrant> grants = passiveData.StatusGrants;
        if (grants == null || grants.Count == 0) return;

        if (!owner.TryGetComponent(out StatusEffectController status))
        {
            Debug.LogWarning($"{owner.name}: passive {passiveData.name} grants status effects but has no StatusEffectController.");
            return;
        }

        for (int i = 0; i < grants.Count; i++)
        {
            var watcher = new StatusGrantWatcher(owner, status, grants[i]);
            grantWatchers.Add(watcher);
            watcher.Begin();
        }
    }

    protected void TryActivate(StateMachine owner)
    {
        if (!owner.IsServer) return;
        if (onCooldown) return;

        if (passiveData.OnActivateEffects != null)
        {
            SkillContext ctx = BuildContext(owner);
            foreach (SkillEffect effect in passiveData.OnActivateEffects)
            {
                effect.Execute(owner, ctx);
            }
        }

        if (passiveData.CoolDown > 0)
        {
            owner.StartCoroutine(CooldownRoutine(owner));
        }
    }

    IEnumerator CooldownRoutine(StateMachine owner)
    {
        onCooldown = true;
        yield return new WaitForSeconds(passiveData.CoolDown);
        onCooldown = false;
    }

    SkillContext BuildContext(StateMachine owner) => new SkillContext
    {
        Attacker = owner.NetworkObject,
        AttackerDamage = owner.Stats.TotalDamage,
    };
}
