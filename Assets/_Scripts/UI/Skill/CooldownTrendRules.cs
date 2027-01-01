using System;

/// <summary>
/// Compares the live recharge rate with the rate from gear alone. Faster means alacrity is winning,
/// slower means impede is, and equal (one stack of each) means they cancel and the number stays plain.
/// </summary>
public class CooldownTrendRules
{
    // Alacrity and impede add and subtract in floats, so "equal" allows a hair of difference.
    private const float RelativeTolerance = 0.001f;
    private const float MinimumTolerance = 0.00001f;

    public CooldownTrend Compare(float currentRate, float rateWithoutEffects)
    {
        float tolerance = Math.Max(Math.Abs(rateWithoutEffects) * RelativeTolerance, MinimumTolerance);
        float difference = currentRate - rateWithoutEffects;
        if (difference > tolerance) return CooldownTrend.Boosted;
        if (difference < -tolerance) return CooldownTrend.Slowed;
        return CooldownTrend.Normal;
    }
}
