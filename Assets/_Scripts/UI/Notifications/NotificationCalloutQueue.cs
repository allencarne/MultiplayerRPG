using System.Collections.Generic;

/// <summary>
/// Decides which notification callout shows, one at a time: each shows for a few seconds, shorter
/// while others wait (a level-up can bring three at once), with a short gap between them so each
/// can slide away before the next arrives.
/// </summary>
/// <remarks>
/// - Something already waiting isn't queued twice; if it's showing, it stays up for longer instead.
/// - Something dealt with (viewed, or nothing left waiting) leaves the queue, and ends if showing.
/// Plain C#: the callout calls Advance each frame and shows whatever Current is.
/// </remarks>
public class NotificationCalloutQueue<T> where T : class
{
    private readonly float showSeconds;
    private readonly float hurriedSeconds;
    private readonly float gapSeconds;
    private readonly List<T> waiting = new List<T>();
    private float timeLeft;
    private float gapLeft;
    private bool hasUnreportedChange;

    /// <param name="showSeconds">How long each callout shows when nothing else waits.</param>
    /// <param name="hurriedSeconds">How long each shows while others wait.</param>
    /// <param name="gapSeconds">The pause between one callout and the next.</param>
    public NotificationCalloutQueue(float showSeconds = 4f, float hurriedSeconds = 2.2f, float gapSeconds = 0.35f)
    {
        this.showSeconds = showSeconds;
        this.hurriedSeconds = hurriedSeconds < showSeconds ? hurriedSeconds : showSeconds;
        this.gapSeconds = gapSeconds;
    }

    /// <summary>The callout showing now, or null.</summary>
    public T Current { get; private set; }

    public int WaitingCount => waiting.Count;

    /// <summary>Something new to announce.</summary>
    public void Add(T item)
    {
        if (item == null) return;
        if (item == Current)
        {
            timeLeft = showSeconds;
            return;
        }
        if (!waiting.Contains(item)) waiting.Add(item);
    }

    /// <summary>Something no longer worth announcing.</summary>
    public void Remove(T item)
    {
        if (item == null) return;
        waiting.Remove(item);
        if (item != Current) return;
        EndCurrent();
        hasUnreportedChange = true;
    }

    /// <summary>Drops everything, such as when the HUD is hidden.</summary>
    public void Clear()
    {
        waiting.Clear();
        if (Current != null) hasUnreportedChange = true;
        Current = null;
        gapLeft = 0f;
    }

    /// <summary>Moves time on.</summary>
    /// <returns>True when Current changed since the last call, so the callout should update.</returns>
    public bool Advance(float deltaTime)
    {
        bool hasChanged = hasUnreportedChange;
        hasUnreportedChange = false;
        if (Current != null)
        {
            // Hurry along while others wait, but never add time to one already showing.
            float limit = waiting.Count > 0 ? hurriedSeconds : showSeconds;
            if (timeLeft > limit) timeLeft = limit;
            timeLeft -= deltaTime;
            if (timeLeft > 0f) return hasChanged;
            EndCurrent();
            return true;
        }
        if (gapLeft > 0f)
        {
            gapLeft -= deltaTime;
            if (gapLeft > 0f) return hasChanged;
        }
        if (waiting.Count == 0) return hasChanged;
        Current = waiting[0];
        waiting.RemoveAt(0);
        timeLeft = showSeconds;
        return true;
    }

    private void EndCurrent()
    {
        Current = null;
        gapLeft = gapSeconds;
    }
}
