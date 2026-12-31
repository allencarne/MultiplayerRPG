/// <summary>
/// Something that has a tooltip: an inventory slot, a skill, a stat row, a map marker, a menu button.
/// The presenter asks it to fill the tooltip when it shows, and again when it's told to refresh.
/// </summary>
public interface ITooltipSource
{
    /// <summary>Fills the (already cleared) content with what to show.</summary>
    /// <returns>False when there's nothing to show right now, such as an empty slot.</returns>
    bool FillTooltip(TooltipContent content);
}
