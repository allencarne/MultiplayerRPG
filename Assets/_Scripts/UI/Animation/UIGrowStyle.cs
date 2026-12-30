/// <summary>How a selected UI element grows.</summary>
public enum UIGrowStyle
{
    /// <summary>Size, unless a layout group controls this element's size; then Scale.</summary>
    Auto,
    /// <summary>Grows the rect by whole pixels. 9-slice borders and text stay pixel-sharp.</summary>
    Size,
    /// <summary>Scales the transform. Works inside layout groups, but pixel art is resampled while grown.</summary>
    Scale
}
