/// <summary>
/// Turns a hint's control into the name the player should press: mouse words on keyboard and mouse,
/// and the UI's Submit or Cancel button on a controller.
/// </summary>
public class TooltipControlNames
{
    public const string LeftClick = "Left Click";
    public const string RightClick = "Right Click";
    public const string Drag = "Drag";
    // Shown when a controller binding has no display name, so the hint still makes sense.
    public const string SubmitFallback = "Confirm";
    public const string CancelFallback = "Back";

    /// <param name="submitName">The controller's Submit button, such as "A". Ignored for the mouse.</param>
    /// <param name="cancelName">The controller's Cancel button, such as "B". Ignored for the mouse.</param>
    /// <returns>The name, or null when this device can't do it (a controller can't drag).</returns>
    public string GetName(TooltipControl control, bool isGamepad, string submitName, string cancelName)
    {
        switch (control)
        {
            case TooltipControl.LeftClick: return isGamepad ? OrFallback(submitName, SubmitFallback) : LeftClick;
            case TooltipControl.RightClick: return isGamepad ? OrFallback(cancelName, CancelFallback) : RightClick;
            case TooltipControl.Drag: return isGamepad ? null : Drag;
            default: return null;
        }
    }

    private string OrFallback(string name, string fallback) => string.IsNullOrEmpty(name) ? fallback : name;
}
