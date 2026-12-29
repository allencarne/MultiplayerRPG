using Unity.Netcode;
using UnityEngine;
using UnityEngine.Serialization;

// Applies any status effect. Replaces BuffEffect, DebuffEffect and the per-effect skill effects.
[CreateAssetMenu(menuName = "Scriptable Objects/Skill/Skill Effects/Status Effect/Apply Status Effect")]
public class ApplyStatusEffect : ApplyEffect
{
    [SerializeField] StatusEffectDefinition definition;
    [Tooltip("Intensity effects only. Duration and Refresh effects always count as one stack.")]
    [SerializeField, Min(1), FormerlySerializedAs("Stacks")] int stacks = 1;
    [Tooltip("Seconds. Capped by the definition's Max Duration.")]
    [SerializeField, Min(0.1f), FormerlySerializedAs("Duration")] float duration = 5f;

    protected override void ApplyTo(NetworkObject target, StateMachine owner, SkillContext ctx)
    {
        if (definition == null)
        {
            Debug.LogWarning($"{name}: no Status Effect Definition is assigned.");
            return;
        }

        if (!target.TryGetComponent(out StatusEffectController status))
        {
            Debug.LogWarning($"{name}: {target.name} has no StatusEffectController.");
            return;
        }

        // Impact effects already run on the server. Player Cast/Action/Recovery effects run on
        // the owner's machine and must ask the server instead.
        if (status.IsServer) status.ApplyTimed(definition, stacks, duration, owner.NetworkObject);
        else status.RequestApplyFromOwner(definition, stacks, duration);
    }
}
