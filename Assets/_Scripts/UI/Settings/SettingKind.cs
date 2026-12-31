/// <summary>Which control a setting shows as, and what kind of value it saves.</summary>
public enum SettingKind
{
    Slider,
    Toggle,
    Choice,
    KeyBinding,

    /// <summary>A button that does something once, such as resetting a window's size. Saves nothing.</summary>
    Action,
}
