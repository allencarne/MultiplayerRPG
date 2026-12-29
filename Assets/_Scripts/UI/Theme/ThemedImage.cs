using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ThemedImage : ThemedElement
{
    [SerializeField] private UIImageRole role = UIImageRole.Panel;

    private Image image;

    private void Awake() => image = GetComponent<Image>();

    protected override void ApplyTheme(UITheme theme)
    {
        UITheme.ImageStyle style = theme.GetImageStyle(role);
        if (style.Sprite != null) image.sprite = style.Sprite;
        image.color = style.Color;
    }
}
