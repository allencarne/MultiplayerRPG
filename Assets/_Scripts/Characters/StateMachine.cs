using Unity.Netcode;
using UnityEngine;

public abstract class StateMachine : NetworkBehaviour
{
    public Collider2D Collider2D;
    public Rigidbody2D RigidBody2D;

    public CharacterStats Stats;
    public CharacterAnimator Animator;
    public CharacterCombat Combat;
    public Pathfinding Pathfinding;
    public CastBar CastBar;

    public CrowdControl CrowdControl;
    public Mobility Mobility;

    // Same GameObject. Found the first time it's read if left empty.
    [SerializeField] StatusEffectController statusEffects;
    public StatusEffectController StatusEffects
    {
        get
        {
            if (statusEffects == null) statusEffects = GetComponent<StatusEffectController>();
            return statusEffects;
        }
    }

    public virtual Vector2 CurrentMoveInput => Vector2.zero;
    protected abstract ActiveSkillData GetSkillData(ActiveSkillData.SkillType type, int index);

    // Losing control (Stun, Incapacitate) cancels the current skill and enters the Stagger state.
    public abstract void Stagger();

    // Cancels a skill that is still in its Cast phase. Unlike Stagger, control isn't lost.
    public abstract void Interrupt();

    // Server only. The current skill lives on the machine that owns this character (the
    // player's own machine, or the server for enemies and NPCs), so the interrupt goes there.
    public void RequestInterrupt()
    {
        if (!IsServer)
        {
            Debug.LogError($"{name}: RequestInterrupt must run on the server.");
            return;
        }

        if (IsOwner)
        {
            Interrupt();
            return;
        }

        InterruptClientRpc(new ClientRpcParams
        {
            Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } }
        });
    }

    // Only the server can send a ClientRpc, so a client can't interrupt other players.
    [ClientRpc]
    void InterruptClientRpc(ClientRpcParams rpcParams = default) => Interrupt();

    public void RequestSpawn(SkillContext context, NetworkedSpawnEffect effect)
    {
        if (IsServer)
        {
            context = ResolveServerContext(context);
            effect.SpawnServer(this, context);
        }
        else
        {
            RequestSpawnServerRpc(context);
        }
    }

    public void SpawnSingle(NetworkedSpawnEffect effect, SkillContext context)
    {
        if (!IsServer) return;

        GameObject instance = Instantiate(effect.Prefab, context.SpawnPosition + context.AimOffset, context.AimRotation);
        instance.transform.localScale *= transform.lossyScale.x;
        NetworkObject networkObject = instance.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError($"SpawnEffect prefab '{effect.Prefab.name}' " + "does not have a NetworkObject.");
            Destroy(instance);
            return;
        }

        effect.Configure(instance, this, context);
        networkObject.Spawn();
    }

    [ServerRpc]
    void RequestSpawnServerRpc(SkillContext context)
    {
        context = ResolveServerContext(context);
        ActiveSkillData data = GetSkillData(context.SkillType, context.SkillIndex);
        SkillEffect effect = data.GetEffects(context.Phase)[context.EffectIndex];

        if (effect is not NetworkedSpawnEffect spawnEffect)
        {
            Debug.LogError($"Effect {context.EffectIndex} is not a NetworkedSpawnEffect.");

            return;
        }

        spawnEffect.SpawnServer(this, context);
    }

    public SkillContext ResolveServerContext(SkillContext context)
    {
        context.Attacker = NetworkObject;
        context.IsBasic = context.SkillType == ActiveSkillData.SkillType.Basic;
        //context.AttackerDamage = Stats.TotalDamage;
        ActiveSkillData data = GetSkillData(context.SkillType, context.SkillIndex);

        context.AimRotation = Quaternion.Euler(0, 0, Mathf.Atan2(context.AimDirection.y, context.AimDirection.x) * Mathf.Rad2Deg);
        context.AimOffset = data.TargetingMode == ActiveSkillData.Targeting.Ground
            ? Vector2.zero
            : context.AimDirection.normalized * data.SkillRange;

        return context;
    }

    public float GetSkillRange(SkillContext context)
    {
        ActiveSkillData data = GetSkillData(context.SkillType, context.SkillIndex);
        return data != null ? data.SkillRange : 0f;
    }

    public bool IsGroundTargeted(SkillContext context)
    {
        ActiveSkillData data = GetSkillData(context.SkillType, context.SkillIndex);
        return data != null && data.TargetingMode == ActiveSkillData.Targeting.Ground;
    }
}
