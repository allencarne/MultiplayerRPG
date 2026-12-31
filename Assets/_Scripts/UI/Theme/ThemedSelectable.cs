using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The theme's button colours (and optionally its button sprite) on any Selectable that isn't a Button:
/// sliders, toggles, option steppers. Buttons use ThemedButton.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class ThemedSelectable : ThemedElement
{
    [Tooltip("Turn off for selectables that keep their own sprite, such as a toggle's box.")]
    [SerializeField] private bool applySprite = true;

    private Selectable selectable;

    private void Awake() => selectable = GetComponent<Selectable>();

    protected override void ApplyTheme(UITheme theme)
    {
        if (selectable == null) selectable = GetComponent<Selectable>();
        selectable.colors = theme.ButtonColors;
        if (applySprite && theme.ButtonSprite != null && selectable.image != null) selectable.image.sprite = theme.ButtonSprite;
    }
}
