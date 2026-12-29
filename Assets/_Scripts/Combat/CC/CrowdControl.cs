using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

// Turns status effect control changes into the stagger and interrupt events that skills,
// telegraphs and the hit flash listen to. All crowd control itself is a status effect now.
public class CrowdControl : NetworkBehaviour
{
    // Found in the parents if left empty.
    [SerializeField] StateMachine stateMachine;

    // True while any effect takes control away: Stun, Incapacitate, Knockback, Pull, Knock Up.
    public bool IsCrowdControlled
    {
        get
        {
            StatusEffectController statusEffects = stateMachine != null ? stateMachine.StatusEffects : null;
            return statusEffects != null && !statusEffects.HasControl;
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
            Debug.LogError($"{name}: CrowdControl can't find its StateMachine or StatusEffectController, so crowd control won't stagger this character.");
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

    // Runs on every machine, so the cast bar, flash and animations match.
    void HandleControlChanged(StatusControl oldFlags, StatusControl newFlags)
    {
        bool wasStunned = (oldFlags & StatusControl.Stunned) != 0;
        bool isStunned = (newFlags & StatusControl.Stunned) != 0;

        if (!wasStunned && isStunned) stateMachine.Stagger();
        else if (wasStunned && !isStunned) OnStaggerEnd?.Invoke();
    }
}
