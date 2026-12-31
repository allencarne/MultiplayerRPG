using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// An image tinted with one of the theme's text colours, for small coloured shapes that aren't panels:
/// a slider's fill, a toggle's check.
/// </summary>
[RequireComponent(typeof(Image))]
public class ThemedColorImage : ThemedElement
{
    [SerializeField] private UITextColorRole colorRole = UITextColorRole.Accent;
    [Range(0f, 1f)]
    [SerializeField] private float alpha = 1f;

    private Image image;

    private void Awake() => image = GetComponent<Image>();

    protected override void ApplyTheme(UITheme theme)
    {
        if (image == null) image = GetComponent<Image>();
        Color color = theme.GetTextColor(colorRole);
        color.a *= alpha;
        image.color = color;
    }
}
