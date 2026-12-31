using System;

/// <summary>
/// Stops one player flooding chat: a few messages may go at once, then one more each time a
/// message's worth of time has passed. The server keeps one per player.
/// </summary>
public class ChatRateLimiter
{
    private readonly int burstSize;
    private readonly double secondsPerMessage;
    private double allowance;
    private double lastTime = double.NaN;

    /// <param name="burstSize">How many messages can go back to back.</param>
    /// <param name="secondsPerMessage">How long until one more is allowed. 0 means no limit.</param>
    public ChatRateLimiter(int burstSize, double secondsPerMessage)
    {
        this.burstSize = Math.Max(1, burstSize);
        this.secondsPerMessage = Math.Max(0d, secondsPerMessage);
        allowance = this.burstSize;
    }

    /// <param name="now">The time in seconds, from a clock that normally only goes forward.</param>
    /// <returns>True if a message may go now; it's counted.</returns>
    public bool TrySend(double now)
    {
        if (secondsPerMessage <= 0d) return true;
        allowance = AllowanceAt(now);
        lastTime = now;
        if (allowance < 1d) return false;
        allowance -= 1d;
        return true;
    }

    /// <summary>How long until the next message may go. 0 if one may go now.</summary>
    public double SecondsUntilNext(double now)
    {
        if (secondsPerMessage <= 0d) return 0d;
        double available = AllowanceAt(now);
        return available >= 1d ? 0d : (1d - available) * secondsPerMessage;
    }

    // A clock going backwards gives nothing back, so it can't be used to earn extra messages.
    private double AllowanceAt(double now)
    {
        if (double.IsNaN(lastTime) || now <= lastTime) return allowance;
        return Math.Min(burstSize, allowance + (now - lastTime) / secondsPerMessage);
    }
}
