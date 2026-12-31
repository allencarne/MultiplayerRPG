/// <summary>
/// One action hint before it knows the player's device: "LeftClick, Equip". The tooltip turns the
/// control into a name, such as "Left Click" or a controller's "A".
/// </summary>
public readonly struct TooltipAction
{
    public TooltipControl Control { get; }
    public string Action { get; }

    public TooltipAction(TooltipControl control, string action)
    {
        Control = control;
        Action = action;
    }

    public bool IsEmpty => Control == TooltipControl.None || string.IsNullOrEmpty(Action);
}
