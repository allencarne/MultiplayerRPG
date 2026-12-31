/// <summary>
/// The local player as a tooltip needs them: their level and class for item requirements, and their
/// damage for a skill's numbers. Plain values, so tooltip text can be tested without a network.
/// </summary>
/// <remarks>
/// Display only. These come from values the server already synced; nothing here is sent back.
/// <c>default</c> means no stats yet: requirements show as met and skills show no computed damage.
/// </remarks>
public readonly struct TooltipViewer
{
    public readonly bool HasStats;
    public readonly int Level;
    public readonly string ClassName;
    public readonly float TotalDamage;

    public TooltipViewer(int level, string className, float totalDamage)
    {
        HasStats = true;
        Level = level;
        ClassName = className;
        TotalDamage = totalDamage;
    }
}
