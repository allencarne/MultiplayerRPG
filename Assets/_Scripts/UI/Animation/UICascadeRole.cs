/// <summary>
/// The kinds of cascade a UIStaggerChildren can play, timed by the UIMotionProfile. Custom uses the
/// component's own values instead.
/// </summary>
public enum UICascadeRole
{
    Custom,
    /// <summary>Small children (slots, tabs, buttons) pop in one after another.</summary>
    Slots,
    /// <summary>Wide children (objective rows, stat rows) fade in one after another, a little slower.</summary>
    Rows
}
