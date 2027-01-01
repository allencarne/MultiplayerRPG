using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's notifications: what's waiting on each channel. Systems that know a count (attribute
/// points, gear upgrades, later mail and friend requests) report it here; badges and callouts listen.
/// </summary>
/// <remarks>
/// One per player UI, referenced explicitly, never global. It's local display state only: every count
/// comes from data the game already has on this client, so it sends nothing over the network.
/// </remarks>
public class NotificationCenter : MonoBehaviour
{
    private readonly Dictionary<NotificationChannel, NotificationState> states = new Dictionary<NotificationChannel, NotificationState>();

    /// <summary>A channel's count or badge changed.</summary>
    public event Action<NotificationChannel> Changed;

    /// <summary>Something new arrived on a channel that the player hasn't seen.</summary>
    public event Action<NotificationChannel> Announced;

    /// <summary>The player opened a channel's panel, so its callout has done its job.</summary>
    public event Action<NotificationChannel> Viewed;

    public int GetCount(NotificationChannel channel) => channel != null && states.TryGetValue(channel, out NotificationState state) ? state.Count : 0;

    public bool IsShown(NotificationChannel channel) => channel != null && states.TryGetValue(channel, out NotificationState state) && state.IsShown;

    /// <summary>Reports how many things are waiting on a channel.</summary>
    /// <param name="isViewing">True while the player has this channel's panel open.</param>
    public void SetCount(NotificationChannel channel, int count, bool isViewing = false)
    {
        if (channel == null)
        {
            Debug.LogWarning($"{name}: a notification was reported without a channel.", this);
            return;
        }
        NotificationState state = GetState(channel);
        int countBefore = state.Count;
        bool wasShown = state.IsShown;
        bool isNews = state.SetCount(count, isViewing);
        if (isViewing) Viewed?.Invoke(channel);
        if (state.Count != countBefore || state.IsShown != wasShown) Changed?.Invoke(channel);
        if (isNews && channel.Announces) Announced?.Invoke(channel);
    }

    /// <summary>Adds to a channel's count, for one-off events such as a friend request arriving.</summary>
    public void Add(NotificationChannel channel, int amount = 1)
    {
        SetCount(channel, GetCount(channel) + amount);
    }

    /// <summary>The player opened the channel's panel and saw what's waiting.</summary>
    public void MarkViewed(NotificationChannel channel)
    {
        if (channel == null) return;
        NotificationState state = GetState(channel);
        bool wasShown = state.IsShown;
        state.MarkViewed();
        Viewed?.Invoke(channel);
        if (state.IsShown != wasShown) Changed?.Invoke(channel);
    }

    private NotificationState GetState(NotificationChannel channel)
    {
        if (states.TryGetValue(channel, out NotificationState state)) return state;
        state = new NotificationState(channel.ClearsWhenViewed);
        states.Add(channel, state);
        return state;
    }
}
