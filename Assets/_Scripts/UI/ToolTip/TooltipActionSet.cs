/// <summary>
/// Up to three action hints for one tooltip, in the order they're shown. A struct, so hovering never
/// allocates a list. <c>default</c> means no hints.
/// </summary>
public readonly struct TooltipActionSet
{
    public const int MaxCount = 3;

    private readonly TooltipAction first;
    private readonly TooltipAction second;
    private readonly TooltipAction third;

    public TooltipActionSet(TooltipAction first, TooltipAction second = default, TooltipAction third = default)
    {
        this.first = first;
        this.second = second;
        this.third = third;
    }

    /// <summary>The hint at this place, or an empty one; empty hints are skipped when shown.</summary>
    public TooltipAction Get(int index)
    {
        switch (index)
        {
            case 0: return first;
            case 1: return second;
            case 2: return third;
            default: return default;
        }
    }
}
