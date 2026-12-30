using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ThemedButton : ThemedElement
{
    [Tooltip("Turn off for buttons that keep their own sprite, such as a panel that is clickable.")]
    [SerializeField] private bool applySprite = true;

    private Button button;

    private void Awake() => button = GetComponent<Button>();

    protected override void ApplyTheme(UITheme theme)
    {
        button.colors = theme.ButtonColors;
        if (applySprite && theme.ButtonSprite != null && button.image != null) button.image.sprite = theme.ButtonSprite;
    }
}
