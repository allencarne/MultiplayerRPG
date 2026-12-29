using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ThemedButton : ThemedElement
{
    private Button button;

    private void Awake() => button = GetComponent<Button>();

    protected override void ApplyTheme(UITheme theme)
    {
        button.colors = theme.ButtonColors;
        if (theme.ButtonSprite != null && button.image != null) button.image.sprite = theme.ButtonSprite;
    }
}
