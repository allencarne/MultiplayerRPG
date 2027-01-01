using System;

/// <summary>
/// The countdown on a recharging slot: "1:05" over a minute, "12" in whole seconds, and "4.2" in tenths
/// for the last few seconds, when precision matters for timing the next cast.
/// </summary>
/// <remarks>
/// Rounds up, so it never reads 0 while time is left. Keep one per slot: it hands back the same string
/// until the number on screen changes, so calling it every frame makes no garbage.
/// </remarks>
public class CooldownText
{
    // Float maths puts 4.2 at 4.2000003, which would round up to 4.3.
    private const float RoundingSlack = 0.0001f;
    private const int SecondsPerMinute = 60;

    private readonly float tenthsBelowSeconds;
    private int lastKey = int.MinValue;
    private string lastText = string.Empty;

    /// <param name="tenthsBelowSeconds">Show tenths below this many seconds. 0 shows whole seconds only.</param>
    public CooldownText(float tenthsBelowSeconds = 10f)
    {
        this.tenthsBelowSeconds = tenthsBelowSeconds;
    }

    public string Format(float secondsLeft)
    {
        int key = KeyFor(secondsLeft);
        if (key == lastKey) return lastText;

        lastKey = key;
        lastText = Build(key);
        return lastText;
    }

    // What's on screen as one number: 0 for nothing, negative tenths, positive whole seconds.
    private int KeyFor(float secondsLeft)
    {
        if (secondsLeft <= 0f) return 0;
        int tenths = (int)Math.Ceiling(secondsLeft * 10f - RoundingSlack);
        if (tenths < 1) tenths = 1;
        if (tenths < tenthsBelowSeconds * 10f) return -tenths;
        return Math.Max(1, (int)Math.Ceiling(secondsLeft - RoundingSlack));
    }

    private string Build(int key)
    {
        if (key == 0) return string.Empty;
        if (key < 0)
        {
            int tenths = -key;
            return (tenths / 10) + "." + (tenths % 10);
        }
        if (key < SecondsPerMinute) return key.ToString();
        return (key / SecondsPerMinute) + ":" + (key % SecondsPerMinute).ToString("00");
    }
}
