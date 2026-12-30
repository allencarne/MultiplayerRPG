/// <summary>
/// Which side a UIAppear slides in from when it uses a motion role. The profile sets how far; this
/// sets which way, since the same role can come from different edges (the PC and mobile trackers).
/// </summary>
public enum UISlideFrom
{
    None,
    Below,
    Above,
    Left,
    Right
}
