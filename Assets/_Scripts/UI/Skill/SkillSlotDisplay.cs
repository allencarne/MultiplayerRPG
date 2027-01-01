using UnityEngine;

/// <summary>What one skill slot should show this frame, worked out by SkillBarUI.</summary>
public readonly struct SkillSlotDisplay
{
    public SkillSlotState State { get; }
    public Sprite Icon { get; }
    public bool ShowsCooldown { get; }
    public float SecondsLeft { get; }
    public float FractionLeft { get; }
    public CooldownTrend Trend { get; }
    public int UnlockLevel { get; }

    public SkillSlotDisplay(SkillSlotState state, Sprite icon, bool showsCooldown, float secondsLeft, float fractionLeft,
        CooldownTrend trend, int unlockLevel)
    {
        State = state;
        Icon = icon;
        ShowsCooldown = showsCooldown;
        SecondsLeft = secondsLeft;
        FractionLeft = fractionLeft;
        Trend = trend;
        UnlockLevel = unlockLevel;
    }
}
