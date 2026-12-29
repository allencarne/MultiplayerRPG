using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class HasteOnTrigger : NetworkBehaviour
{
    private struct CooldownData
    {
        public float NextAvailableTime;
        public bool HasBeenTriggered;
    }

    private Dictionary<NetworkObject, CooldownData> cooldownTracker = new Dictionary<NetworkObject, CooldownData>();

    [Header("Buff Settings")]
    [SerializeField] StatusEffectDefinition statusEffect;
    public int Stacks;
    public float Duration;
    public float CooldownDuration;
    public NetworkObject attacker;

    [Header("Filter")]
    public bool IgnorePlayer;
    public bool IgnoreEnemy;
    public bool IgnoreNPC;

    [Header("Events")]
    public UnityEvent<float> OnCoolDownStarted;
    public UnityEvent OnTriggered;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer) return;
        TryApplyHaste(collision);
    }

    private void TryApplyHaste(Collider2D collision)
    {
        if (collision.CompareTag("Player") && IgnorePlayer) return;
        if (collision.CompareTag("Enemy") && IgnoreEnemy) return;
        if (collision.CompareTag("NPC") && IgnoreNPC) return;

        NetworkObject objectThatWasHit = collision.GetComponent<NetworkObject>();
        if (objectThatWasHit == null || objectThatWasHit == attacker || !objectThatWasHit.IsSpawned) return;

        // Check cooldown with single dictionary lookup
        if (!CanApplyHaste(objectThatWasHit, out bool isFirstTime)) return;

        // Update cooldown state
        UpdateCooldown(objectThatWasHit);

        // Only send cooldown RPC to players when there's an actual cooldown
        if (CooldownDuration > 0 && collision.CompareTag("Player"))
        {
            SendCooldownToClient(objectThatWasHit.OwnerClientId);
        }

        // Send effect RPCs
        SpawnParticleClientRpc();
        ApplyStatusEffect(objectThatWasHit);
    }

    // Applied on the server, so it reaches every player, not just the host.
    private void ApplyStatusEffect(NetworkObject target)
    {
        if (statusEffect == null)
        {
            Debug.LogWarning($"{name}: HasteOnTrigger has no Status Effect assigned.");
            return;
        }

        if (target.TryGetComponent(out StatusEffectController status))
            status.ApplyTimed(statusEffect, Stacks, Duration, attacker);
    }

    [ClientRpc]
    private void ShowCooldownClientRpc(float duration, ClientRpcParams clientRpcParams = default)
    {
        OnCoolDownStarted?.Invoke(duration);
    }

    [ClientRpc]
    private void SpawnParticleClientRpc()
    {
        OnTriggered?.Invoke();
    }

    private void OnDisable()
    {
        cooldownTracker.Clear();
    }

    private bool CanApplyHaste(NetworkObject target, out bool isFirstTime)
    {
        isFirstTime = false;

        if (!cooldownTracker.TryGetValue(target, out CooldownData data))
        {
            // First time encountering this object
            isFirstTime = true;
            return true;
        }

        // If cooldown is 0, allow spam (removed IsRepeatable)
        if (CooldownDuration <= 0)
        {
            return true;
        }

        // Check if cooldown has expired
        return Time.time >= data.NextAvailableTime;
    }

    private void UpdateCooldown(NetworkObject target)
    {
        cooldownTracker[target] = new CooldownData
        {
            NextAvailableTime = Time.time + CooldownDuration,
            HasBeenTriggered = true
        };
    }

    private void SendCooldownToClient(ulong clientId)
    {
        ClientRpcParams clientRpcParams = new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new ulong[] { clientId }
            }
        };
        ShowCooldownClientRpc(CooldownDuration, clientRpcParams);
    }
}
