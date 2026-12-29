using Unity.Netcode;
using UnityEngine;

// Moves a character for Knockback and Pull. The server decides the push. The machine that
// moves this character runs it: the player's own machine (ClientNetworkTransform), or the
// server for enemies and NPCs. Losing control during the push comes from the status effect.
public class Displacement : NetworkBehaviour
{
    [SerializeField] Rigidbody2D body;

    readonly ulong[] ownerClientIds = new ulong[1];
    Vector2 startVelocity;
    float pushDuration;
    float elapsed;
    bool isPushing;

    void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (body == null) Debug.LogError($"{name}: Displacement needs a Rigidbody2D.");
    }

    // Server only. Covers the distance in the given time, fastest at the start. Walls still stop it.
    public void Push(Vector2 direction, float distance, float seconds)
    {
        if (!IsServer)
        {
            Debug.LogError($"{name}: Displacement.Push must run on the server.");
            return;
        }

        if (distance <= 0f || seconds <= 0f || direction.sqrMagnitude < 0.0001f) return;

        // Slowing evenly to a stop covers half of (start speed × time).
        Vector2 velocity = direction.normalized * (2f * distance / seconds);

        if (IsOwner) StartPush(velocity, seconds);
        else PushClientRpc(velocity, seconds, ToOwner());
    }

    // Only the server can send a ClientRpc, so a client can't push anyone.
    [ClientRpc]
    void PushClientRpc(Vector2 velocity, float seconds, ClientRpcParams rpcParams = default)
    {
        StartPush(velocity, seconds);
    }

    ClientRpcParams ToOwner()
    {
        ownerClientIds[0] = OwnerClientId;
        return new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = ownerClientIds } };
    }

    void StartPush(Vector2 velocity, float seconds)
    {
        startVelocity = velocity;
        pushDuration = seconds;
        elapsed = 0f;
        isPushing = true;
    }

    // Set every physics step, so a cancelled skill zeroing the velocity can't end the push early.
    void FixedUpdate()
    {
        if (!isPushing || body == null) return;

        elapsed += Time.fixedDeltaTime;
        if (elapsed >= pushDuration)
        {
            body.linearVelocity = Vector2.zero;
            isPushing = false;
            return;
        }

        body.linearVelocity = Vector2.Lerp(startVelocity, Vector2.zero, elapsed / pushDuration);
    }

    public override void OnNetworkDespawn()
    {
        isPushing = false;
        base.OnNetworkDespawn();
    }
}
