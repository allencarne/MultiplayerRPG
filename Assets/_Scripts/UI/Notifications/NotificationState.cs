using System;

/// <summary>
/// One notification channel's state: how many things are waiting (attribute points, talents, gear
/// upgrades, mail, friend requests), whether its badge shows, and whether a change is news worth
/// announcing.
/// </summary>
/// <remarks>
/// Two kinds of channel:
/// - Stays until done (attribute points, talents): the badge shows while anything is waiting, because
///   the player still has something to do.
/// - Clears when viewed (gear upgrades, mail): opening the panel acknowledges what's there, and the
///   badge comes back only when more arrives.
/// Plain C#, so it's tested without Unity.
/// </remarks>
public class NotificationState
{
    private readonly bool clearsWhenViewed;
    private int seenCount;

    public NotificationState(bool clearsWhenViewed)
    {
        this.clearsWhenViewed = clearsWhenViewed;
    }

    /// <summary>How many things are waiting.</summary>
    public int Count { get; private set; }

    /// <summary>Whether the badge shows.</summary>
    public bool IsShown => clearsWhenViewed ? Count > seenCount : Count > 0;

    /// <summary>Sets how many things are waiting.</summary>
    /// <param name="isViewing">True while the player has this channel's panel open: they see the change happen, so it isn't news.</param>
    /// <returns>True when more arrived that the player hasn't seen, worth announcing.</returns>
    public bool SetCount(int count, bool isViewing)
    {
        count = Math.Max(0, count);
        int before = Count;
        Count = count;
        if (isViewing || count < seenCount) seenCount = count;
        return !isViewing && count > before && count > seenCount;
    }

    /// <summary>The player opened the panel and saw what's waiting.</summary>
    public void MarkViewed()
    {
        seenCount = Count;
    }
}
