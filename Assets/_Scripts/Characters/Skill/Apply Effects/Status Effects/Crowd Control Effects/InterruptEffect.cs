using Unity.Netcode;
using UnityEngine;

// Cancels a skill that is still casting. No icon and no duration: it happens once.
[CreateAssetMenu(menuName = "Scriptable Objects/Skill/Skill Effects/Status Effect/Crowd Control/Interrupt")]
public class InterruptEffect : ApplyEffect
{
    [Tooltip("Immoveable (rolls, Crushing Leap) also protects against interrupts.")]
    [SerializeField] bool blockedByImmoveable = true;

    protected override void ApplyTo(NetworkObject target, StateMachine owner, SkillContext ctx)
    {
        if (!target.TryGetComponent(out StateMachine stateMachine)) return;

        if (!stateMachine.IsServer)
        {
            Debug.LogWarning($"{name}: interrupts only work from the server. Put it in the skill's Impact phase.");
            return;
        }

        StatusEffectController statusEffects = stateMachine.StatusEffects;
        if (blockedByImmoveable && statusEffects != null && statusEffects.Has(StatusControl.Immoveable)) return;

        stateMachine.RequestInterrupt();
    }
}
