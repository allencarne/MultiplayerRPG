/// <summary>
/// The kinds of entrance a UIAppear can play. Each role's timing lives in the UIMotionProfile, so one
/// asset tunes every panel. Custom uses the component's own values instead.
/// </summary>
public enum UIEntranceRole
{
    Custom,
    /// <summary>A whole window opening: a short rise and a slight grow.</summary>
    Window,
    /// <summary>A tab page or a details area: rises and fades in.</summary>
    Page,
    /// <summary>A list row or tracker entry: slides in and fades, cascading down its list.</summary>
    Row,
    /// <summary>A small mark or icon: grows from nothing with a little overshoot.</summary>
    Pop,
    /// <summary>Just fades in.</summary>
    Fade,
    /// <summary>A line in a feed such as the loot log: slides in at once, fades out slowly when it expires.</summary>
    Feed
}
