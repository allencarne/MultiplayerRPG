using System;
using System.Collections.Generic;

/// <summary>
/// Picks the glyph that pictures a control: the most exact control path first, then the most specific
/// device layout, so a DualShock entry beats the Gamepad one it would otherwise fall back to.
/// </summary>
/// <remarks>
/// Plain C# so the rules can be tested without devices. Whether one layout is based on another comes
/// from the Input System in the game, and from a stand-in in tests.
/// </remarks>
public class InputGlyphMatcher
{
    private readonly Func<string, string, bool> isLayoutBasedOn;

    /// <param name="isLayoutBasedOn">True when the first layout is the second or derives from it.</param>
    public InputGlyphMatcher(Func<string, string, bool> isLayoutBasedOn)
    {
        this.isLayoutBasedOn = isLayoutBasedOn;
    }

    /// <returns>The best glyph for this control, or null when none fits.</returns>
    public InputGlyph Find(IReadOnlyList<InputGlyph> glyphs, string deviceLayout, string controlPath)
    {
        if (glyphs == null || string.IsNullOrEmpty(deviceLayout) || string.IsNullOrEmpty(controlPath)) return null;

        InputGlyph best = null;
        for (int i = 0; i < glyphs.Count; i++)
        {
            InputGlyph glyph = glyphs[i];
            if (!Fits(glyph, deviceLayout, controlPath)) continue;
            if (best == null || Beats(glyph, best)) best = glyph;
        }
        return best;
    }

    private bool Fits(InputGlyph glyph, string deviceLayout, string controlPath)
    {
        if (glyph == null || string.IsNullOrEmpty(glyph.ControlPath) || string.IsNullOrEmpty(glyph.DeviceLayout)) return false;
        return IsBasedOn(deviceLayout, glyph.DeviceLayout) && PathCovers(glyph.ControlPath, controlPath);
    }

    private bool Beats(InputGlyph candidate, InputGlyph best)
    {
        if (candidate.ControlPath.Length != best.ControlPath.Length)
            return candidate.ControlPath.Length > best.ControlPath.Length;
        if (string.Equals(candidate.DeviceLayout, best.DeviceLayout, StringComparison.OrdinalIgnoreCase)) return false;
        return IsBasedOn(candidate.DeviceLayout, best.DeviceLayout);
    }

    // Only at a separator: "dpad" covers "dpad/up", but "button" must not stand in for "buttonSouth".
    private bool PathCovers(string glyphPath, string controlPath)
    {
        if (string.Equals(glyphPath, controlPath, StringComparison.OrdinalIgnoreCase)) return true;
        return controlPath.Length > glyphPath.Length
               && controlPath.StartsWith(glyphPath, StringComparison.OrdinalIgnoreCase)
               && controlPath[glyphPath.Length] == '/';
    }

    private bool IsBasedOn(string layout, string baseLayout)
    {
        if (string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase)) return true;
        return isLayoutBasedOn != null && isLayoutBasedOn(layout, baseLayout);
    }
}
