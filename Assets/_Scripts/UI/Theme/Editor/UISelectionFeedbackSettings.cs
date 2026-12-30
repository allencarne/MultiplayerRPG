using TMPro;
using UnityEngine;

/// <summary>Editor-only values for setting up a UISelectionFeedback. Defaults suit a kit button.</summary>
public class UISelectionFeedbackSettings
{
    public UIGrowStyle GrowStyle { get; set; } = UIGrowStyle.Auto;
    public Vector2 GrowPixels { get; set; } = new Vector2(4f, 2f);
    public float LiftPixels { get; set; } = 1f;
    public float PressPixels { get; set; } = 2f;
    /// <summary>How far the pulsing outline sits outside the element. Negative = no outline.</summary>
    public float FrameOutset { get; set; } = 1f;
    public RectTransform HopTarget { get; set; }
    /// <summary>Null = every text under the element.</summary>
    public TMP_Text[] HighlightTexts { get; set; }
}
