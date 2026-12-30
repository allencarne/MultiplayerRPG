using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The area around an event totem. Tells a player's NearbyEvents when they walk in or out, so their
/// HUD tracker can show the event. Runs on every peer for every player, which is harmless: only the
/// local player's tracker is on screen.
/// </summary>
public class EventTrigger : NetworkBehaviour
{
    [SerializeField] Totem totem;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        NearbyEvents nearby = FindNearbyEvents(collision);
        if (nearby != null) nearby.Enter(totem);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        NearbyEvents nearby = FindNearbyEvents(collision);
        if (nearby != null) nearby.Leave(totem);
    }

    private NearbyEvents FindNearbyEvents(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return null;
        return collision.GetComponentInParent<NearbyEvents>();
    }
}
