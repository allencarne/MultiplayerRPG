using Unity.Netcode;
using UnityEngine;

// Knockback, Pull and Knock Up in one skill effect. The status effect takes control away and
// shows the icon; this adds the movement.
[CreateAssetMenu(menuName = "Scriptable Objects/Skill/Skill Effects/Status Effect/Crowd Control/Displace")]
public class DisplaceEffect : ApplyEffect
{
    enum PushDirection { AwayFromCaster, TowardCaster, None }

    const float PullStopDistance = 0.5f; // a pull stops short of the caster instead of passing through

    [Tooltip("Knockback, Pull or Knock Up. Its Control and Blocked By settings apply.")]
    [SerializeField] StatusEffectDefinition status;
    [Tooltip("None for Knock Up: the target loses control but doesn't move.")]
    [SerializeField] PushDirection direction = PushDirection.AwayFromCaster;
    [Tooltip("Units travelled. Walls still stop the target.")]
    [SerializeField, Min(0f)] float distance = 2f;
    [Tooltip("Seconds of movement and lost control.")]
    [SerializeField, Min(0.1f)] float duration = 0.4f;

    protected override void ApplyTo(NetworkObject target, StateMachine owner, SkillContext ctx)
    {
        if (status == null)
        {
            Debug.LogWarning($"{name}: no Status Effect Definition is assigned.");
            return;
        }

        if (!target.TryGetComponent(out StatusEffectController statusEffects)) return;

        // Moving someone else is the server's decision: use this in a skill's Impact phase.
        if (!statusEffects.IsServer)
        {
            Debug.LogWarning($"{name}: displacement only works from the server. Put it in the skill's Impact phase.");
            return;
        }

        // Immoveable always blocks displacement, whatever the definition's Blocked By says.
        if (statusEffects.Has(StatusControl.Immoveable)) return;
        if (!statusEffects.ApplyTimed(status, 1, duration, owner.NetworkObject)) return;
        if (direction == PushDirection.None || distance <= 0f) return;

        if (!target.TryGetComponent(out Displacement displacement))
        {
            Debug.LogWarning($"{target.name} has no Displacement component, so {name} can't move it.");
            return;
        }

        Vector2 fromCaster = (Vector2)target.transform.position - (Vector2)owner.transform.position;
        if (fromCaster.sqrMagnitude < 0.0001f) fromCaster = ctx.AimDirection; // standing on the caster

        if (direction == PushDirection.AwayFromCaster)
        {
            displacement.Push(fromCaster, distance, duration);
        }
        else
        {
            float pullDistance = Mathf.Min(distance, fromCaster.magnitude - PullStopDistance);
            displacement.Push(-fromCaster, pullDistance, duration);
        }
    }
}
