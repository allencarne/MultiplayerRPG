using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The totems a TotemManager has out, and how their events are going, for every player's map.
/// Totems themselves are only sent to players within their visibility range, so a far-away player
/// couldn't see them; this list lives on the always-visible spawner instead, so everyone can.
/// </summary>
/// <remarks>
/// Server authority: only the server writes the list, copying what the totems already report.
/// Clients only read it. Sent when something changes, never per frame.
/// </remarks>
[RequireComponent(typeof(TotemManager))]
public class MapEventBoard : NetworkBehaviour
{
    private readonly NetworkList<MapEventSummary> events = new NetworkList<MapEventSummary>();
    private readonly List<Totem> tracked = new List<Totem>();
    private readonly Dictionary<ulong, double> endTimes = new Dictionary<ulong, double>();
    private TotemManager manager;

    /// <summary>Raised on every peer when a totem appears, changes or goes.</summary>
    public event Action Changed;

    public int Count => events.Count;
    public MapEventSummary Get(int index) => events[index];

    public override void OnNetworkSpawn()
    {
        events.OnListChanged += HandleListChanged;
        if (IsServer)
        {
            manager = GetComponent<TotemManager>();
            if (manager != null) manager.TotemSpawned += Track;
        }
        Changed?.Invoke(); // A player joining late gets the list with the spawn.
    }

    public override void OnNetworkDespawn()
    {
        events.OnListChanged -= HandleListChanged;
        if (manager != null) manager.TotemSpawned -= Track;
        // Only unhook: the list is going away with this object, so it isn't edited while despawning.
        foreach (Totem totem in tracked) Unwatch(totem);
        tracked.Clear();
        endTimes.Clear();
    }

    private void HandleListChanged(NetworkListEvent<MapEventSummary> change) => Changed?.Invoke();

    private void Track(Totem totem)
    {
        if (totem == null || tracked.Contains(totem)) return;
        tracked.Add(totem);
        totem.Despawned += Untrack;
        totem.NetEventName.OnValueChanged += HandleTextChanged;
        totem.NetEventProgress.OnValueChanged += HandleNumberChanged;
        totem.NetEventGoal.OnValueChanged += HandleNumberChanged;
        totem.NetEventTime.OnValueChanged += HandleTimeChanged;
        events.Add(Summarize(totem));
    }

    private void Untrack(Totem totem)
    {
        if (!tracked.Remove(totem)) return;
        Unwatch(totem);
        ulong id = totem.NetworkObjectId;
        endTimes.Remove(id);
        if (!IsServer || !IsSpawned) return;
        for (int i = 0; i < events.Count; i++)
        {
            if (events[i].Id != id) continue;
            events.RemoveAt(i);
            return;
        }
    }

    private void Unwatch(Totem totem)
    {
        if (totem == null) return;
        totem.Despawned -= Untrack;
        totem.NetEventName.OnValueChanged -= HandleTextChanged;
        totem.NetEventProgress.OnValueChanged -= HandleNumberChanged;
        totem.NetEventGoal.OnValueChanged -= HandleNumberChanged;
        totem.NetEventTime.OnValueChanged -= HandleTimeChanged;
    }

    private void HandleTextChanged(FixedString64Bytes previous, FixedString64Bytes current) => RefreshAll();

    private void HandleNumberChanged(int previous, int current) => RefreshAll();

    // The totem counts down every second; only the first count matters, to fix when the event ends.
    private void HandleTimeChanged(float previous, float current) => RefreshAll();

    // A handful of totems at most, and only when one changes: cheaper than tracking which one did.
    private void RefreshAll()
    {
        if (!IsServer) return;
        foreach (Totem totem in tracked)
        {
            MapEventSummary summary = Summarize(totem);
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Id != summary.Id) continue;
                if (!events[i].Equals(summary)) events[i] = summary; // Unchanged entries aren't sent again.
                break;
            }
        }
    }

    private MapEventSummary Summarize(Totem totem)
    {
        ulong id = totem.NetworkObjectId;
        if (!endTimes.ContainsKey(id) && totem.NetEventTime.Value > 0f)
        {
            endTimes[id] = NetworkManager.ServerTime.Time + totem.NetEventTime.Value;
        }
        return new MapEventSummary
        {
            Id = id,
            Position = totem.transform.position,
            Name = totem.NetEventName.Value,
            Progress = totem.NetEventProgress.Value,
            Goal = totem.NetEventGoal.Value,
            EndsAt = endTimes.TryGetValue(id, out double endsAt) ? endsAt : 0d,
        };
    }
}
