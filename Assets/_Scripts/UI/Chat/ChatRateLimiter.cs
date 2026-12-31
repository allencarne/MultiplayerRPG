using System;

/// <summary>
/// Limits how fast one player can send chat: a burst of messages at once, then one more each time a
/// refill passes. The server will keep one per player, so a modified client can't flood everyone else.
/// </summary>
/// <remarks>Times are seconds from any steady clock, such as Time.realtimeSinceStartupAsDouble.</remarks>
public class ChatRateLimiter
{
    private readonly int burst;
    private readonly double refillSeconds;
    private double tokens;
    private double lastTime;
    private bool hasStarted;

    /// <param name="burst">How many messages can be sent at once after a quiet spell. At least 1.</param>
    /// <param name="refillSeconds">How long until one more message can be sent. 0 means no limit.</param>
    public ChatRateLimiter(int burst, double refillSeconds)
    {
        this.burst = Math.Max(1, burst);
        this.refillSeconds = Math.Max(0d, refillSeconds);
        tokens = this.burst;
    }

    /// <summary>Uses up one message if the player may send now.</summary>
    public bool TrySend(double now)
    {
        Refill(now);
        if (tokens < 1d) return false;
        tokens -= 1d;
        return true;
    }

    /// <summary>How long until the player may send again; 0 if they may now.</summary>
    public double SecondsUntilNext(double now)
    {
        Refill(now);
        return tokens >= 1d ? 0d : (1d - tokens) * refillSeconds;
    }

    private void Refill(double now)
    {
        if (!hasStarted || refillSeconds <= 0d)
        {
            if (refillSeconds <= 0d) tokens = burst;
            hasStarted = true;
            lastTime = now;
            return;
        }
        // A clock that went backwards refills nothing, rather than taking messages away.
        double elapsed = Math.Max(0d, now - lastTime);
        tokens = Math.Min(burst, tokens + elapsed / refillSeconds);
        lastTime = now;
    }
}
