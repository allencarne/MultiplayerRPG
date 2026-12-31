/// <summary>
/// One action shown in small grey text at the bottom of a tooltip, such as "Right Click  Options".
/// </summary>
public readonly struct TooltipHint
{
    /// <summary>The button or gesture, such as "Right Click" or a gamepad button's name.</summary>
    public readonly string Control;
    /// <summary>What it does, such as "Use" or "Sell".</summary>
    public readonly string Action;

    public TooltipHint(string control, string action)
    {
        Control = control;
        Action = action;
    }
}
