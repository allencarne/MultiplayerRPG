using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Status Effects/Conditions/Combat State")]
public class CombatStateCondition : StatusCondition
{
    [Tooltip("Ticked: true while in combat. Unticked: true while out of combat.")]
    [SerializeField] bool inCombat;

    public override bool IsMet(StateMachine owner) =>
        owner.Combat != null && owner.Combat.InCombat.Value == inCombat;

    public override Action Subscribe(StateMachine owner, Action onChanged)
    {
        if (owner.Combat == null) return null;

        void Handler(bool state) => onChanged();
        owner.Combat.OnCombatStateChanged.AddListener(Handler);
        return () => owner.Combat.OnCombatStateChanged.RemoveListener(Handler);
    }
}
