using System;
using UnityEngine;

/// <summary>
/// One control's picture in an InputGlyphSet, keyed by what the Input System reports for a binding:
/// the device layout ("Gamepad", "Keyboard") and the control path ("buttonSouth", "q").
/// </summary>
[Serializable]
public class InputGlyph
{
    [Tooltip("The device layout: Gamepad, Keyboard or Mouse. A more specific layout (DualShockGamepad) is " +
             "matched by its base, so Gamepad covers every pad until one gets art of its own, which then wins.")]
    [SerializeField] private string deviceLayout = "Gamepad";

    [Tooltip("The control as the Input System paths it: buttonSouth, leftShoulder, q, leftButton. A path also " +
             "covers the controls under it, so 'dpad' covers dpad/up.")]
    [SerializeField] private string controlPath = "buttonSouth";

    [Tooltip("The sprite's name in the set's sprite asset, e.g. xa. Several names separated by spaces draw " +
             "side by side. Empty falls back to the label.")]
    [SerializeField] private string spriteName = string.Empty;

    [Tooltip("Shown when there's no sprite. Empty falls back to the Input System's own name for the control.")]
    [SerializeField] private string label = string.Empty;

    public string DeviceLayout => deviceLayout;
    public string ControlPath => controlPath;
    public string SpriteName => spriteName;
    public string Label => label;

    public InputGlyph(string deviceLayout, string controlPath, string spriteName, string label = "")
    {
        this.deviceLayout = deviceLayout;
        this.controlPath = controlPath;
        this.spriteName = spriteName;
        this.label = label;
    }
}
