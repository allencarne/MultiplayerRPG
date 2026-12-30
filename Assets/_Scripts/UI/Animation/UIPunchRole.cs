/// <summary>
/// How big a UIPunch is, set by the UIMotionProfile. Custom uses the component's own values instead.
/// </summary>
public enum UIPunchRole
{
    Custom,
    /// <summary>A small change worth a glance: a count ticking up, a button pressed.</summary>
    Nudge,
    /// <summary>A moment worth celebrating: a quest ready to turn in, an event won.</summary>
    Celebrate
}
