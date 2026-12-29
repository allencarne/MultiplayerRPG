using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class CrowdControl : NetworkBehaviour
{
    // Found in the parents if left empty. Its StatusEffectController owns Stun, Incapacitate,
    // Silence, Disarm and Immobilize since phase 5.
    [SerializeField] StateMachine stateMachine;

    // Displacement and Interrupt move to status effects in phase 6.
    public CC_KnockBack knockBack;
    public CC_KnockUp knockUp;
    public CC_Pull pull;
    public CC_Interrupt interrupt;

    public bool IsCrowdControlled =>
        !HasStatusControl ||
        knockBack.IsKnockedBack ||
        knockUp.IsKnockedUp ||
        pull.IsPulled;

    bool HasStatusControl
    {
        get
        {
            StatusEffectController statusEffects = stateMachine != null ? stateMachine.StatusEffects : null;
            return statusEffects == null || statusEffects.HasControl;
        }
    }

    [HideInInspector] public UnityEvent OnInterrupted;
    [HideInInspector] public UnityEvent OnStagger;
    [HideInInspector] public UnityEvent OnStaggerEnd;

    void Awake()
    {
        if (stateMachine == null) stateMachine = GetComponentInParent<StateMachine>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (stateMachine == null || stateMachine.StatusEffects == null)
        {
            Debug.LogError($"{name}: CrowdControl can't find its StateMachine or StatusEffectController, so Stun won't stagger this character.");
            return;
        }

        stateMachine.StatusEffects.ControlChanged += HandleControlChanged;
    }

    public override void OnNetworkDespawn()
    {
        if (stateMachine != null && stateMachine.StatusEffects != null)
        {
            stateMachine.StatusEffects.ControlChanged -= HandleControlChanged;
        }

        base.OnNetworkDespawn();
    }

    // Runs on every machine, like the old CC_Stun did, so the cast bar, flash and animations match.
    void HandleControlChanged(StatusControl oldFlags, StatusControl newFlags)
    {
        bool wasStunned = (oldFlags & StatusControl.Stunned) != 0;
        bool isStunned = (newFlags & StatusControl.Stunned) != 0;

        if (!wasStunned && isStunned) stateMachine.Stagger();
        else if (wasStunned && !isStunned && !IsCrowdControlled) OnStaggerEnd?.Invoke();
    }
}
