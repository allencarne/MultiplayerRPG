using System;
using UnityEngine;

/// <summary>The value rules for settings, apart from UI and saving so they can be tested.</summary>
public class SettingsRules
{
    /// <summary>Keeps a slider value in range and on its step (counted from min). Step 0 means no snapping.</summary>
    public float SnapSlider(float value, float min, float max, float step)
    {
        if (max < min) (min, max) = (max, min);
        float clamped = Mathf.Clamp(value, min, max);
        if (step <= 0f) return clamped;
        float snapped = min + Mathf.Round((clamped - min) / step) * step;
        // Rounding can land a hair past max when the range isn't a whole number of steps.
        return Mathf.Clamp(snapped, min, max);
    }

    /// <summary>A saved choice index that's still valid for the options there are now.</summary>
    public int ClampChoice(int index, int optionCount)
    {
        if (optionCount <= 0) return 0;
        return Mathf.Clamp(index, 0, optionCount - 1);
    }

    /// <summary>A slider value as the setting shows it, such as "80%". Falls back to plain text if the format is bad.</summary>
    public string FormatValue(float value, string format)
    {
        if (string.IsNullOrEmpty(format)) return value.ToString("0.##");
        try
        {
            return string.Format(format, value);
        }
        catch (FormatException)
        {
            return value.ToString("0.##");
        }
    }
}
