using System;

/// <summary>
/// The player's skill cooldowns, counted down live at the current Recharge rate. Gaining alacrity
/// halfway through a 40 second cooldown speeds up the rest of it; impede slows it. Both the skill
/// ready checks and the skill bar read this, so they can't disagree.
/// </summary>
/// <remarks>
/// Time is kept in "base seconds": a 40 s skill starts at 40 and loses (seconds passed × rate) each
/// tick. At a rate of 1 that's plain seconds; at 1.2 (two alacrity stacks) it empties 20% faster.
/// Plain C# so it can be tested without a player. Runs on the owning client, like the old coroutine.
/// </remarks>
public class SkillCooldowns
{
    // Enough impede could push the rate to zero or below and freeze a cooldown forever.
    public const float MinimumRate = 0.05f;

    private readonly float[] remaining;
    private readonly float[] duration;

    /// <summary>Raised when a cooldown starts.</summary>
    public event Action<ActiveSkillData.SkillType> Started;
    /// <summary>Raised the tick a cooldown runs out, for the skill bar's "ready" flash.</summary>
    public event Action<ActiveSkillData.SkillType> Finished;

    public SkillCooldowns()
    {
        int count = Enum.GetValues(typeof(ActiveSkillData.SkillType)).Length;
        remaining = new float[count];
        duration = new float[count];
    }

    public void Start(ActiveSkillData.SkillType type, float baseSeconds)
    {
        int i = (int)type;
        float seconds = Math.Max(0f, baseSeconds);
        remaining[i] = seconds;
        duration[i] = seconds;
        if (seconds > 0f) Started?.Invoke(type);
    }

    public void Tick(float deltaTime, float rechargeRate)
    {
        if (deltaTime <= 0f) return;
        float progress = deltaTime * Math.Max(rechargeRate, MinimumRate);
        for (int i = 0; i < remaining.Length; i++)
        {
            if (remaining[i] <= 0f) continue;
            remaining[i] -= progress;
            if (remaining[i] > 0f) continue;
            remaining[i] = 0f;
            Finished?.Invoke((ActiveSkillData.SkillType)i);
        }
    }

    public bool IsReady(ActiveSkillData.SkillType type) => remaining[(int)type] <= 0f;

    /// <summary>Real seconds left if the rate stays as it is now. What the skill bar shows.</summary>
    public float SecondsLeft(ActiveSkillData.SkillType type, float rechargeRate)
    {
        return remaining[(int)type] / Math.Max(rechargeRate, MinimumRate);
    }

    /// <summary>The cooldown's full length in base seconds, as it was started.</summary>
    public float DurationOf(ActiveSkillData.SkillType type) => duration[(int)type];

    /// <summary>How much is left, from 1 (just started) to 0 (ready). Drives the cooldown sweep.</summary>
    public float FractionLeft(ActiveSkillData.SkillType type)
    {
        int i = (int)type;
        return duration[i] > 0f ? remaining[i] / duration[i] : 0f;
    }

    /// <summary>Makes every skill ready at once, such as on respawn. Raises nothing.</summary>
    public void Clear()
    {
        Array.Clear(remaining, 0, remaining.Length);
        Array.Clear(duration, 0, duration.Length);
    }
}
