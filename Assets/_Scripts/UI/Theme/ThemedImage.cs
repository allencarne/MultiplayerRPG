using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ThemedImage : ThemedElement
{
    [SerializeField] private UIImageRole role = UIImageRole.Panel;
    [Tooltip("Multiplies the theme colour's alpha, for see-through panels such as chat. 1 = as the theme sets it.")]
    [SerializeField, Range(0f, 1f)] private float alpha = 1f;

    private Image image;

    private void Awake() => image = GetComponent<Image>();

    protected override void ApplyTheme(UITheme theme)
    {
        if (image == null) image = GetComponent<Image>();
        UITheme.ImageStyle style = theme.GetImageStyle(role);
        if (style.Sprite != null) image.sprite = style.Sprite;
        Color color = style.Color;
        color.a *= alpha;
        image.color = color;
    }
}
