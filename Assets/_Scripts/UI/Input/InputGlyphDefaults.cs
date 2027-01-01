using System.Collections.Generic;

/// <summary>
/// The starting glyph table for a new InputGlyphSet, matching the "all input icons" sprite sheet
/// (Art/UI/Input Glyphs). Edit the asset afterwards, not this list.
/// </summary>
public class InputGlyphDefaults
{
    private const string Pad = "Gamepad";
    private const string DualShock = "DualShockGamepad";
    private const string Switch = "SwitchProControllerHID";
    private const string Mouse = "Mouse";
    private const string Keys = "Keyboard";

    public InputGlyph[] Create()
    {
        List<InputGlyph> glyphs = new List<InputGlyph>();
        AddGamepad(glyphs);
        AddMouse(glyphs);
        AddKeyboard(glyphs);
        return glyphs.ToArray();
    }

    private void AddGamepad(List<InputGlyph> glyphs)
    {
        glyphs.Add(new InputGlyph(Pad, "buttonSouth", "xa", "A"));
        glyphs.Add(new InputGlyph(Pad, "buttonEast", "xb", "B"));
        glyphs.Add(new InputGlyph(Pad, "buttonWest", "xx", "X"));
        glyphs.Add(new InputGlyph(Pad, "buttonNorth", "xy", "Y"));
        glyphs.Add(new InputGlyph(Pad, "start", "xmenu", "Start"));
        glyphs.Add(new InputGlyph(Pad, "select", "xwin", "Select"));
        glyphs.Add(new InputGlyph(Pad, "leftShoulder", "lb", "LB"));
        glyphs.Add(new InputGlyph(Pad, "rightShoulder", "rb", "RB"));
        glyphs.Add(new InputGlyph(Pad, "leftTrigger", "lt", "LT"));
        glyphs.Add(new InputGlyph(Pad, "rightTrigger", "rt", "RT"));
        glyphs.Add(new InputGlyph(Pad, "leftTriggerButton", "lt", "LT"));
        glyphs.Add(new InputGlyph(Pad, "rightTriggerButton", "rt", "RT"));
        glyphs.Add(new InputGlyph(Pad, "leftStick", "jl", "Left Stick"));
        glyphs.Add(new InputGlyph(Pad, "rightStick", "jr", "Right Stick"));
        glyphs.Add(new InputGlyph(Pad, "leftStickPress", "jlclick", "L3"));
        glyphs.Add(new InputGlyph(Pad, "rightStickPress", "jrclick", "R3"));
        glyphs.Add(new InputGlyph(Pad, "dpad", "dpad", "D-Pad"));
        glyphs.Add(new InputGlyph(Pad, "dpad/up", "du", "D-Pad Up"));
        glyphs.Add(new InputGlyph(Pad, "dpad/down", "dd", "D-Pad Down"));
        glyphs.Add(new InputGlyph(Pad, "dpad/left", "dl", "D-Pad Left"));
        glyphs.Add(new InputGlyph(Pad, "dpad/right", "dr", "D-Pad Right"));

        glyphs.Add(new InputGlyph(DualShock, "buttonSouth", "px", "Cross"));
        glyphs.Add(new InputGlyph(DualShock, "buttonEast", "po", "Circle"));
        glyphs.Add(new InputGlyph(DualShock, "buttonWest", "ps", "Square"));
        glyphs.Add(new InputGlyph(DualShock, "buttonNorth", "pt", "Triangle"));
        glyphs.Add(new InputGlyph(DualShock, "start", "pmenu", "Options"));
        glyphs.Add(new InputGlyph(DualShock, "select", "pshare", "Share"));

        glyphs.Add(new InputGlyph(Switch, "buttonSouth", "nb", "B"));
        glyphs.Add(new InputGlyph(Switch, "buttonEast", "na", "A"));
        glyphs.Add(new InputGlyph(Switch, "buttonWest", "ny", "Y"));
        glyphs.Add(new InputGlyph(Switch, "buttonNorth", "nx", "X"));
        glyphs.Add(new InputGlyph(Switch, "start", "n+", "Plus"));
        glyphs.Add(new InputGlyph(Switch, "select", "n-", "Minus"));
    }

    private void AddMouse(List<InputGlyph> glyphs)
    {
        glyphs.Add(new InputGlyph(Mouse, "leftButton", "ml", "Left Click"));
        glyphs.Add(new InputGlyph(Mouse, "rightButton", "mr", "Right Click"));
        glyphs.Add(new InputGlyph(Mouse, "middleButton", "mm", "Middle Click"));
        glyphs.Add(new InputGlyph(Mouse, "forwardButton", "", "M5"));
        glyphs.Add(new InputGlyph(Mouse, "backButton", "", "M4"));
        glyphs.Add(new InputGlyph(Mouse, "scroll", "mouse", "Scroll"));
    }

    private void AddKeyboard(List<InputGlyph> glyphs)
    {
        AddNamedKeys(glyphs);
        AddModifierKeys(glyphs);
        for (int i = 1; i <= 12; i++) glyphs.Add(new InputGlyph(Keys, "f" + i, "f" + i));
        for (char letter = 'a'; letter <= 'z'; letter++) glyphs.Add(new InputGlyph(Keys, letter.ToString(), letter.ToString()));
        for (char digit = '0'; digit <= '9'; digit++) glyphs.Add(new InputGlyph(Keys, digit.ToString(), digit.ToString()));
        AddPunctuation(glyphs);
    }

    private void AddNamedKeys(List<InputGlyph> glyphs)
    {
        glyphs.Add(new InputGlyph(Keys, "escape", "esc", "Esc"));
        glyphs.Add(new InputGlyph(Keys, "enter", "enter", "Enter"));
        glyphs.Add(new InputGlyph(Keys, "numpadEnter", "enter", "Enter"));
        glyphs.Add(new InputGlyph(Keys, "space", "space", "Space"));
        glyphs.Add(new InputGlyph(Keys, "tab", "tab", "Tab"));
        glyphs.Add(new InputGlyph(Keys, "backspace", "backspace", "Backspace"));
        glyphs.Add(new InputGlyph(Keys, "delete", "del", "Del"));
        glyphs.Add(new InputGlyph(Keys, "insert", "ins", "Ins"));
        glyphs.Add(new InputGlyph(Keys, "home", "home", "Home"));
        glyphs.Add(new InputGlyph(Keys, "end", "end", "End"));
        glyphs.Add(new InputGlyph(Keys, "pageUp", "pageup", "PgUp"));
        glyphs.Add(new InputGlyph(Keys, "pageDown", "pagedown", "PgDn"));
        glyphs.Add(new InputGlyph(Keys, "printScreen", "prtscrn", "PrtSc"));
        glyphs.Add(new InputGlyph(Keys, "numLock", "numlock", "Num Lock"));
        glyphs.Add(new InputGlyph(Keys, "capsLock", "capslock", "Caps"));
        glyphs.Add(new InputGlyph(Keys, "upArrow", "ku", "Up"));
        glyphs.Add(new InputGlyph(Keys, "downArrow", "kd", "Down"));
        glyphs.Add(new InputGlyph(Keys, "leftArrow", "kl", "Left"));
        glyphs.Add(new InputGlyph(Keys, "rightArrow", "kr", "Right"));
    }

    private void AddModifierKeys(List<InputGlyph> glyphs)
    {
        glyphs.Add(new InputGlyph(Keys, "shift", "shift", "Shift"));
        glyphs.Add(new InputGlyph(Keys, "leftShift", "shift", "Shift"));
        glyphs.Add(new InputGlyph(Keys, "rightShift", "shift", "Shift"));
        glyphs.Add(new InputGlyph(Keys, "ctrl", "ctrl", "Ctrl"));
        glyphs.Add(new InputGlyph(Keys, "leftCtrl", "ctrl", "Ctrl"));
        glyphs.Add(new InputGlyph(Keys, "rightCtrl", "ctrl", "Ctrl"));
        glyphs.Add(new InputGlyph(Keys, "alt", "alt", "Alt"));
        glyphs.Add(new InputGlyph(Keys, "leftAlt", "alt", "Alt"));
        glyphs.Add(new InputGlyph(Keys, "rightAlt", "alt", "Alt"));
        glyphs.Add(new InputGlyph(Keys, "leftMeta", "win", "Win"));
        glyphs.Add(new InputGlyph(Keys, "rightMeta", "win", "Win"));
    }

    private void AddPunctuation(List<InputGlyph> glyphs)
    {
        glyphs.Add(new InputGlyph(Keys, "backquote", "~", "`"));
        glyphs.Add(new InputGlyph(Keys, "minus", "-", "-"));
        glyphs.Add(new InputGlyph(Keys, "equals", "+", "="));
        glyphs.Add(new InputGlyph(Keys, "leftBracket", "[", "["));
        glyphs.Add(new InputGlyph(Keys, "rightBracket", "]", "]"));
        glyphs.Add(new InputGlyph(Keys, "semicolon", ";", ";"));
        glyphs.Add(new InputGlyph(Keys, "quote", "quote", "'"));
        glyphs.Add(new InputGlyph(Keys, "backslash", "slash", "\\"));
        glyphs.Add(new InputGlyph(Keys, "slash", "", "/"));
        glyphs.Add(new InputGlyph(Keys, "comma", "", ","));
        glyphs.Add(new InputGlyph(Keys, "period", "", "."));
    }
}
