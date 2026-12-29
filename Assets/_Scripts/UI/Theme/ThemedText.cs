using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class ThemedText : ThemedElement
{
    [SerializeField] private UITextStyleRole styleRole = UITextStyleRole.Body;
    [SerializeField] private bool applyFont = true;
    [Tooltip("Turn off where the size is set by layout or auto-size.")]
    [SerializeField] private bool applySize = true;
    [Tooltip("Turn off for text whose color is set by code, e.g. item rarity.")]
    [SerializeField] private bool applyColor = true;
    [SerializeField] private UITextColorRole colorRole = UITextColorRole.Primary;

    private TMP_Text text;

    private void Awake() => text = GetComponent<TMP_Text>();

    protected override void ApplyTheme(UITheme theme)
    {
        UITheme.TextStyle style = theme.GetTextStyle(styleRole);
        if (applyFont) ApplyFont(style);
        if (applySize && style.Size > 0f) text.fontSize = style.Size;
        if (applyColor) text.color = theme.GetTextColor(colorRole);
    }

    private void ApplyFont(UITheme.TextStyle style)
    {
        if (style.Font == null) return;
        text.font = style.Font;
        // Setting the font resets the material, so re-apply the preset afterwards.
        if (style.Material != null) text.fontSharedMaterial = style.Material;
    }
}
