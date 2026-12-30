using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The event totems whose area this player is standing in, told by each totem's EventTrigger.
/// The HUD tracker listens to it, so totems never reach into the player's UI. A totem stays listed
/// while the player is in its area, whether or not its event has started, so an event that starts
/// while the player is already there still shows up. Local only: nothing here is sent over the network.
/// </summary>
public class NearbyEvents : MonoBehaviour
{
    private readonly List<Totem> totems = new List<Totem>();

    public IReadOnlyList<Totem> Totems => totems;

    /// <summary>Raised when a totem is added or removed.</summary>
    public event Action Changed;

    public void Enter(Totem totem)
    {
        if (totem == null || totems.Contains(totem)) return;
        totems.Add(totem);
        totem.Despawned += Leave;
        Changed?.Invoke();
    }

    public void Leave(Totem totem)
    {
        if (totem == null || !totems.Remove(totem)) return;
        totem.Despawned -= Leave;
        Changed?.Invoke();
    }

    private void OnDestroy()
    {
        foreach (Totem totem in totems)
        {
            if (totem != null) totem.Despawned -= Leave;
        }
        totems.Clear();
    }
}
