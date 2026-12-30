using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pulses a graphic in a theme colour while enabled, to draw the eye to something the player should
/// do, such as spending attribute points. Turn the component or its object off to stop it.
/// </summary>
/// <remarks>
/// Every pulse follows the same clock, so several glowing buttons beat together instead of flickering
/// out of step.
/// </remarks>
public class UIPulse : ThemedElement
{
    [SerializeField] private Graphic target;
    [SerializeField] private UITextColorRole colorRole = UITextColorRole.Accent;
    [Tooltip("Higher is faster.")]
    [SerializeField] private float speed = 6f;
    [SerializeField, Range(0f, 1f)] private float minAlpha;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.6f;

    private Color color = Color.white;

    private void Awake()
    {
        if (target == null) Debug.LogWarning($"{name}: UIPulse has no target graphic.", this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (target == null) return;
        // Left at full strength, so a pulsing text stays readable once it stops.
        Color rest = color;
        rest.a = maxAlpha;
        target.color = rest;
    }

    protected override void ApplyTheme(UITheme theme) => color = theme.GetTextColor(colorRole);

    private void Update()
    {
        if (target == null) return;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
        Color current = color;
        current.a = Mathf.Lerp(minAlpha, maxAlpha, pulse);
        target.color = current;
    }
}
