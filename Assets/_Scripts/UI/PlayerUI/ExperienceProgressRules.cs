using System;

/// <summary>
/// Turns a player's level and experience into what the experience bar shows: one continuous progress
/// number, and the amount text for its tooltip.
/// </summary>
/// <remarks>
/// Progress is measured in levels: 4.25 means level 4, a quarter of the way to 5. Every level is the
/// same length on the bar whatever it costs, so the bar can animate straight across level-ups.
/// Plain C#, so it's tested without a network.
/// </remarks>
public class ExperienceProgressRules
{
    /// <summary>Where the bar stands, in levels.</summary>
    /// <remarks>
    /// Experience at or past the requirement counts as a full bar, not more: the server levels the
    /// player up in the same update, and the new level carries the leftover.
    /// </remarks>
    public float ToProgress(int level, float current, float required)
    {
        if (required <= 0f) return level; // Not worked out yet: show an empty bar, not a divide by zero.
        float fraction = Math.Max(0f, Math.Min(1f, current / required));
        return level + fraction;
    }

    /// <summary>The tooltip's amount line, such as "340 / 1,000 EXP (34%)".</summary>
    /// <param name="format">The culture for the numbers' separators; the game passes the player's own.</param>
    public string FormatAmount(float current, float required, IFormatProvider format)
    {
        float shownCurrent = Math.Max(0f, current);
        if (required <= 0f) return string.Format(format, "{0:N0} EXP", shownCurrent);
        int percent = (int)Math.Floor(Math.Min(1f, shownCurrent / required) * 100f);
        return string.Format(format, "{0:N0} / {1:N0} EXP ({2}%)", shownCurrent, required, percent);
    }
}
