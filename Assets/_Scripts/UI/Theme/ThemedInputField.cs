using TMPro;
using UnityEngine;

/// <summary>
/// The theme's look on a text box: button colours for hover and selection, an accent caret, and the
/// highlight colour behind selected text. The box's sprite and its texts are themed by their own
/// ThemedImage and ThemedText.
/// </summary>
[RequireComponent(typeof(TMP_InputField))]
public class ThemedInputField : ThemedElement
{
    [Tooltip("How strongly selected text is highlighted, so the text stays readable over it.")]
    [Range(0f, 1f)]
    [SerializeField] private float selectionAlpha = 0.35f;

    private TMP_InputField field;

    private void Awake() => field = GetComponent<TMP_InputField>();

    protected override void ApplyTheme(UITheme theme)
    {
        if (field == null) field = GetComponent<TMP_InputField>();
        field.colors = theme.ButtonColors;
        field.customCaretColor = true;
        field.caretColor = theme.GetTextColor(UITextColorRole.Accent);
        field.selectionColor = SelectionColor(theme);
    }

    /// <summary>The colour behind selected text for this theme. The kit builder uses it too, so the prefab matches.</summary>
    public Color SelectionColor(UITheme theme)
    {
        Color color = theme.ButtonColors.highlightedColor;
        color.a = selectionAlpha;
        return color;
    }
}
