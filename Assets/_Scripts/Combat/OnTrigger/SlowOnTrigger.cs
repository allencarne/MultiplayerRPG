using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class SlowOnTrigger : NetworkBehaviour
{
    [SerializeField] StatusEffectDefinition statusEffect;
    public int Stacks;
    public float Duration;
    public NetworkObject attacker;

    public bool IgnorePlayer;
    public bool IgnoreEnemy;
    public bool IgnoreNPC;

    public bool IsRepeatable;

    private HashSet<NetworkObject> slowedObjects = new HashSet<NetworkObject>();

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer) return;

        if (collision.CompareTag("Player") && IgnorePlayer) return;
        if (collision.CompareTag("Enemy") && IgnoreEnemy) return;
        if (collision.CompareTag("NPC") && IgnoreNPC) return;

        NetworkObject objectThatWasHit = collision.GetComponent<NetworkObject>();
        if (objectThatWasHit == null || objectThatWasHit == attacker) return;

        if (!IsRepeatable && slowedObjects.Contains(objectThatWasHit)) return;
        slowedObjects.Add(objectThatWasHit);

        ApplyStatusEffect(objectThatWasHit);
    }

    // Applied on the server, so it reaches every player, not just the host.
    void ApplyStatusEffect(NetworkObject target)
    {
        if (statusEffect == null)
        {
            Debug.LogWarning($"{name}: SlowOnTrigger has no Status Effect assigned.");
            return;
        }

        if (target.TryGetComponent(out StatusEffectController status))
            status.ApplyTimed(statusEffect, Stacks, Duration, attacker);
    }
}
