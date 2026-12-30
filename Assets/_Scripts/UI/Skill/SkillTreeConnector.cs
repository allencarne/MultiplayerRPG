using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A line joining two nodes on the talent line, drawn as three straight pieces (across, up or down,
/// across) so it stays crisp in pixel art. Lit lines mark the player's chosen path.
/// </summary>
public class SkillTreeConnector : ThemedElement
{
    [Tooltip("The across, up-or-down and across pieces, in that order. Each is a plain Image.")]
    [SerializeField] private Image[] segments = new Image[3];
    [SerializeField, Min(1)] private int litThickness = 2;
    [SerializeField, Min(1)] private int unlitThickness = 1;

    private Color litColor = new Color(1f, 0.93f, 0.74f);
    private Color unlitColor = new Color(0.35f, 0.35f, 0.35f);
    private bool isLit;

    private void Awake()
    {
        if (segments == null || segments.Length < 3) Debug.LogError($"{name}: SkillTreeConnector needs three segment images.", this);
    }

    protected override void ApplyTheme(UITheme theme)
    {
        litColor = theme.GetTextColor(UITextColorRole.Accent);
        unlitColor = theme.GetTextColor(UITextColorRole.Disabled);
        ApplyColor();
    }

    /// <summary>Points are in the parent's space, measured from its top-left (y goes down, so negative).</summary>
    public void SetPoints(Vector2 from, Vector2 to, bool lit)
    {
        if (segments == null || segments.Length < 3) return;
        isLit = lit;
        int thickness = lit ? litThickness : unlitThickness;
        float middleX = Mathf.Round((from.x + to.x) * 0.5f);

        PlaceHorizontal(segments[0], from.x, middleX, from.y, thickness);
        PlaceVertical(segments[1], middleX, from.y, to.y, thickness);
        PlaceHorizontal(segments[2], middleX, to.x, to.y, thickness);
        ApplyColor();
    }

    private void PlaceHorizontal(Image segment, float x1, float x2, float y, int thickness)
    {
        float left = Mathf.Round(Mathf.Min(x1, x2));
        float width = Mathf.Round(Mathf.Abs(x2 - x1));
        Place(segment, new Vector2(left, Mathf.Round(y + thickness * 0.5f)), new Vector2(width, thickness));
    }

    private void PlaceVertical(Image segment, float x, float y1, float y2, int thickness)
    {
        float top = Mathf.Round(Mathf.Max(y1, y2) + thickness * 0.5f);
        float height = Mathf.Round(Mathf.Abs(y2 - y1)) + thickness;
        Place(segment, new Vector2(Mathf.Round(x - thickness * 0.5f), top), new Vector2(thickness, height));
    }

    private void Place(Image segment, Vector2 topLeft, Vector2 size)
    {
        RectTransform rect = segment.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeft;
        rect.sizeDelta = size;
        segment.enabled = size.x > 0f && size.y > 0f;
    }

    private void ApplyColor()
    {
        if (segments == null) return;
        foreach (Image segment in segments)
        {
            if (segment != null) segment.color = isLit ? litColor : unlitColor;
        }
    }
}
