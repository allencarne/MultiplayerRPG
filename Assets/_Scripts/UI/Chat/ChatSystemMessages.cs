using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Turns things the game reports into chat lines for the local player: bag problems from the
/// inventory as errors, and events starting at totems the player is standing near.
/// </summary>
/// <remarks>
/// Local only. Event starts come from the totem's synced NetEventGoal, which every client already
/// receives, so nothing new is sent over the network.
/// </remarks>
public class ChatSystemMessages : MonoBehaviour
{
    private const string FallbackEventName = "An event";

    [SerializeField] private ChatFeed feed;
    [SerializeField] private Inventory inventory;
    [Tooltip("The local player's NearbyEvents, for event starts nearby.")]
    [SerializeField] private NearbyEvents nearbyEvents;
    [Tooltip("The same problem again within this many seconds isn't repeated, such as holding pickup with full bags.")]
    [SerializeField, Min(0f)] private float repeatQuietSeconds = 1.5f;

    private readonly Dictionary<Totem, NetworkVariable<int>.OnValueChangedDelegate> watchedTotems =
        new Dictionary<Totem, NetworkVariable<int>.OnValueChangedDelegate>();
    private readonly List<Totem> stillNearby = new List<Totem>();
    private string lastProblem;
    private float lastProblemAt = float.NegativeInfinity;

    private void OnEnable()
    {
        if (feed == null)
        {
            Debug.LogError($"{name}: ChatSystemMessages has no ChatFeed, so game messages don't show in chat.", this);
            return;
        }
        if (inventory != null) inventory.ProblemReported += ShowProblem;
        else Debug.LogWarning($"{name}: ChatSystemMessages has no Inventory, so full-bag messages don't show in chat.", this);
        if (nearbyEvents != null)
        {
            nearbyEvents.Changed += WatchNearbyTotems;
            WatchNearbyTotems();
        }
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.ProblemReported -= ShowProblem;
        if (nearbyEvents != null) nearbyEvents.Changed -= WatchNearbyTotems;
        foreach (KeyValuePair<Totem, NetworkVariable<int>.OnValueChangedDelegate> watched in watchedTotems)
        {
            if (watched.Key != null) watched.Key.NetEventGoal.OnValueChanged -= watched.Value;
        }
        watchedTotems.Clear();
    }

    private void ShowProblem(string message)
    {
        if (message == lastProblem && Time.unscaledTime - lastProblemAt < repeatQuietSeconds) return;
        lastProblem = message;
        lastProblemAt = Time.unscaledTime;
        feed.Post(ChatCategory.Error, message);
    }

    // Follows the totems the player is near now: stops on those left behind, starts on new ones.
    private void WatchNearbyTotems()
    {
        stillNearby.Clear();
        foreach (Totem totem in nearbyEvents.Totems)
        {
            if (totem != null) stillNearby.Add(totem);
        }
        StopWatchingOthers();
        foreach (Totem totem in stillNearby)
        {
            if (watchedTotems.ContainsKey(totem)) continue;
            NetworkVariable<int>.OnValueChangedDelegate handler = (previous, current) => HandleGoalChanged(totem, previous, current);
            totem.NetEventGoal.OnValueChanged += handler;
            watchedTotems.Add(totem, handler);
            if (totem.IsEventRunning) feed.Post(ChatCategory.Event, $"{EventName(totem)} is underway nearby.");
        }
    }

    private void StopWatchingOthers()
    {
        List<Totem> gone = null;
        foreach (Totem watched in watchedTotems.Keys)
        {
            if (watched != null && stillNearby.Contains(watched)) continue;
            gone ??= new List<Totem>();
            gone.Add(watched);
        }
        if (gone == null) return;
        foreach (Totem totem in gone)
        {
            if (totem != null) totem.NetEventGoal.OnValueChanged -= watchedTotems[totem];
            watchedTotems.Remove(totem);
        }
    }

    // A goal is only set when an event starts, so going from none to some is the start.
    private void HandleGoalChanged(Totem totem, int previous, int current)
    {
        if (previous <= 0 && current > 0) feed.Post(ChatCategory.Event, $"{EventName(totem)} has begun nearby!");
    }

    private string EventName(Totem totem)
    {
        string eventName = totem != null ? totem.NetEventName.Value.ToString() : string.Empty;
        return string.IsNullOrWhiteSpace(eventName) ? FallbackEventName : eventName;
    }
}
