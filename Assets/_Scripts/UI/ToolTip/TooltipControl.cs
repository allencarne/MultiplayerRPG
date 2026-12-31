/// <summary>
/// Which input an action hint is about, named for the mouse. The tooltip shows the matching name for
/// whatever the player is using, so a controller sees its own Submit and Cancel buttons.
/// </summary>
public enum TooltipControl
{
    None,
    /// <summary>A left click, or Submit on a controller: what a uGUI Button does when pressed.</summary>
    LeftClick,
    /// <summary>A right click, or Cancel on a controller: opens an inventory item's menu.</summary>
    RightClick,
    /// <summary>A mouse drag. Controllers can't drag, so they get no hint for it.</summary>
    Drag,
}
