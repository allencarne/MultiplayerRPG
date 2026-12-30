using UnityEngine;

/// <summary>Editor-only values for setting up a UIAppear entrance.</summary>
public class UIAppearSettings
{
    public float Delay { get; set; }
    public float Duration { get; set; } = 0.3f;
    public float HideDuration { get; set; } = 0.15f;
    /// <summary>Adds a CanvasGroup and fades from transparent.</summary>
    public bool Fade { get; set; } = true;
    public Vector2 FromOffset { get; set; }
    public float FromScale { get; set; } = 1f;
}
